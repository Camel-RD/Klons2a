using KlonsF.Classes;
using KlonsLIB;
using KlonsLIB.Forms;
using KlonsLIB.Misc;
using KlonsM.Classes.EdsEInvoiceAPI;
using Refit;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace KlonsM.Classes;

/// <summary>A failed EDS API call; Message is ready to show to the user.</summary>
public class EdsApiException : Exception
{
    public EdsApiException(string message) : base(message) { }
}

/// <summary>
/// EDS e-invoice API client for the current company. Init creates the Refit client with the company's stored key
/// (EInvoiceManagerConfig.EdsKeys), decrypted with a password asked in Form_InputBox. The password is asked once and kept
/// in this object (each form keeps its own client; a form can hand its client to another, see
/// Form_EdsEinvoiceList.ShowUploaded); it is asked again only if it no longer decrypts the key. The token is signed for
/// today's date, so the client is recreated on a new day, and also when the company changes.
/// The call methods throw EdsApiException on an API error; a 401 also drops the client, so the next Init signs a new token.
/// </summary>
public class EdsApiClient
{
    public const string BaseUrl = "https://eds.vid.gov.lv";
    public const int PageSize = 100;
    public const int MaxPages = 1000;

    // InvoiceStatus values: 0 processing, 100 processed, 200-299 processing error
    public const int StatusProcessing = 0;
    public const int StatusOk = 100;
    public static bool IsStatusError(int status) => status >= 200 && status < 300;

    static KlonsData MyData => KlonsData.St;
    static MyMainFormBase MyMainForm => MyFormBase.MyMainForm;

    IEInvoiceAPIV2 Api;
    DateTime ApiDate;
    string ApiRegNr;
    string KeyPassword;

    /// <summary>True when the client is created (Init succeeded and no 401 since).</summary>
    public bool IsReady => Api != null;

    /// <summary>Drops the API client (a new token is signed on the next Init); the password is kept.</summary>
    public void Reset() => Api = null;

    static string Sign(string nmr, DateTime date, byte[] privateKeyBytes)
    {
        using var signer = RSA.Create();
        signer.ImportPkcs8PrivateKey(privateKeyBytes, out _);
        var message = $"{nmr}:{date.ToString("yyyy.MM.dd", CultureInfo.InvariantCulture)}";
        var signature = signer.SignData(Encoding.UTF8.GetBytes(message), HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        return Convert.ToBase64String(signature);
    }

    static IEInvoiceAPIV2 CreateApi(string apiCertId, string token)
    {
        var http = new HttpClient() { BaseAddress = new Uri(BaseUrl) };
        // Authorization: Bearer [API cert id]:[API token]
        http.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", $"{apiCertId}:{token}");
        return RestService.For<IEInvoiceAPIV2>(http);
    }

    /// <summary>
    /// Makes the client ready for the current company; false (with a warning shown) if there is no stored key, the
    /// password dialog is cancelled or the password is wrong.
    /// </summary>
    public bool Init(IWin32Window owner)
    {
        var taxPayerRegNr = MyData.Params.CompRegNr;
        var regnr = EInvoiceManagerConfig.NormalizeRegNr(taxPayerRegNr);
        if (regnr != ApiRegNr)
        {
            // other company: other key, other password
            Api = null;
            KeyPassword = null;
            ApiRegNr = regnr;
        }
        if (Api != null && ApiDate == DateTime.Today) return true;
        Api = null;
        var cfg = EInvoiceManagerConfig.Load(MyData.EInvoiceManagerConfigFileName);
        var key = cfg.GetEdsKey(taxPayerRegNr);
        if (key == null || key.EncryptedKey.IsNOE())
        {
            MyMainForm.ShowWarning($"Uzņēmumam {taxPayerRegNr} nav saglabāta EDS API atslēga.");
            return false;
        }
        byte[] privKeyBytes = null;
        if (!KeyPassword.IsNOE())
        {
            try
            {
                privKeyBytes = key.GetPrivateKey(KeyPassword);
            }
            catch (Exception)
            {
                KeyPassword = null; // kept password no longer fits (key replaced), ask again
            }
        }
        if (privKeyBytes == null)
        {
            var fpsw = new Form_InputBox("EDS API atslēga", $"Atslēgas parole ({taxPayerRegNr}):", "");
            if (fpsw.ShowDialog(owner) != DialogResult.OK) return false;
            var password = fpsw.SelectedValue;
            if (password.IsNOE())
            {
                MyMainForm.ShowWarning("Jānorāda atslēgas parole.");
                return false;
            }
            try
            {
                privKeyBytes = key.GetPrivateKey(password);
            }
            catch (Exception)
            {
                MyMainForm.ShowWarning("Atslēgas dešifrēšana neizdevās, iespējams nav norādīta pareiza parole.");
                return false;
            }
            KeyPassword = password;
        }
        var token = Sign(taxPayerRegNr, DateTime.Today, privKeyBytes);
        Array.Clear(privKeyBytes);
        Api = CreateApi(key.KeyId, token);
        ApiDate = DateTime.Today;
        return true;
    }

    /// <summary>Error text of a failed API call: status code and the ErrorResponse message, or the raw content.</summary>
    public static string ErrorText(IApiResponse resp)
    {
        var s = $"{(int)resp.StatusCode} {resp.ReasonPhrase}";
        // Error is ApiExceptionBase in newer Refit: the response body is in ApiException.Content
        var content = (resp.Error as ApiException)?.Content ?? resp.Error?.Message;
        if (content.IsNOE()) return s;
        try
        {
            var er = JsonSerializer.Deserialize<ErrorResponse>(content,
                new JsonSerializerOptions() { PropertyNameCaseInsensitive = true });
            if (er != null && !er.Message.IsNOE())
                return $"{s}\n{er.Code} {er.Message}";
        }
        catch (Exception) { }
        return $"{s}\n{content}";
    }

    /// <summary>Throws EdsApiException for a failed call (what: the message's first line); a 401 drops the client.</summary>
    void Check(IApiResponse resp, string what)
    {
        if (resp.IsSuccessStatusCode) return;
        if (resp.StatusCode == HttpStatusCode.Unauthorized)
            Reset(); // sign a new token next time
        throw new EdsApiException(what + "\n" + ErrorText(resp));
    }

    IEInvoiceAPIV2 CheckApi()
    {
        if (Api == null) throw new EdsApiException("EDS API savienojums nav izveidots.");
        return Api;
    }

    static string QDate(DateTime dt) =>
        "{ \"$date\": \"" + dt.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + "T00:00:00.000Z\" }";

    /// <summary>
    /// All e-invoices with issue date from dt1 to dt2 inclusive, ordered by issue date, metadataId; reads all pages
    /// (at most MaxPages, truncated is then true).
    /// </summary>
    public async Task<(List<InvoiceItemResponse> rows, bool truncated)> GetInvoiceList(DateTime dt1, DateTime dt2)
    {
        var api = CheckApi();
        var q = "{ \"$and\": [ " +
            $"{{ \"issueDate\": {{ \"$gte\": {QDate(dt1.Date)} }} }}, " +
            $"{{ \"issueDate\": {{ \"$lt\": {QDate(dt2.Date.AddDays(1))} }} }} ], " +
            "\"$orderby\": { \"issueDate\": 1, \"metadataId\": 1 } }";
        var rows = new List<InvoiceItemResponse>();
        for (int page = 0; page < MaxPages; page++)
        {
            var resp = await api.GetInvoices(null, page, PageSize, q);
            Check(resp, "Neizdevās saņemt e-rēķinu sarakstu.");
            var result = resp.Content;
            if (result?.Items != null)
                rows.AddRange(result.Items);
            if (result == null || !result.HasNextPage)
                return (rows, false);
        }
        return (rows, true);
    }

    /// <summary>One list row by metadataId; null if the API does not return it.</summary>
    public async Task<InvoiceItemResponse> GetInvoiceItem(long metadataId)
    {
        var api = CheckApi();
        var q = $"{{ \"metadataId\": {metadataId} }}";
        var resp = await api.GetInvoices(null, 0, 1, q);
        Check(resp, "Neizdevās saņemt e-rēķina datus.");
        return resp.Content?.Items?.FirstOrDefault(x => x.MetadataId == metadataId);
    }

    public async Task MarkSuitable(long metadataId)
    {
        var resp = await CheckApi().MarkSuitable(metadataId);
        Check(resp, "Neizdevās marķēt dokumentu.");
    }

    public async Task MarkUnsuitable(long metadataId, string comment)
    {
        var resp = await CheckApi().MarkUnsuitable(metadataId, new MarkUnsuitableBody() { Comment = comment });
        Check(resp, "Neizdevās marķēt dokumentu.");
    }

    /// <summary>Downloads the e-invoice XML of a document and saves it to the file, as received (bytes unchanged).</summary>
    public async Task DownloadXml(long metadataId, string fullFileName)
    {
        var resp = await CheckApi().GetInvoiceXml(metadataId);
        Check(resp, "Neizdevās lejuplādēt e-rēķina XML.");
        if (resp.Content == null)
            throw new EdsApiException("Neizdevās lejuplādēt e-rēķina XML.\nEDS neatgrieza failu.");
        await using (var src = resp.Content)
        await using (var fs = File.Create(fullFileName))
        {
            await src.CopyToAsync(fs);
        }
    }

    /// <summary>Uploads an e-invoice XML file; the result has the new metadataId and the processing status.</summary>
    public async Task<MetadataStatusResponse> UploadXml(string fullFileName)
    {
        var api = CheckApi();
        await using var fs = File.OpenRead(fullFileName);
        var resp = await api.CreateInvoiceXml(Path.GetFileName(fullFileName), fs);
        Check(resp, "Neizdevās nosūtīt e-rēķinu.");
        if (resp.Content == null)
            throw new EdsApiException("Neizdevās nosūtīt e-rēķinu.\nEDS neatgrieza dokumenta id.");
        return resp.Content;
    }

    /// <summary>Processing status of an uploaded e-invoice, with validation messages.</summary>
    public async Task<MetadataStatusWithMessagesResponse> GetStatus(long metadataId)
    {
        var resp = await CheckApi().GetInvoiceStatus(metadataId);
        Check(resp, "Neizdevās saņemt e-rēķina statusu.");
        return resp.Content;
    }
}
