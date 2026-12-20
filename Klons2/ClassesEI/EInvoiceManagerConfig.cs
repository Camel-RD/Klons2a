using KlonsLIB.Misc;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace KlonsM.Classes;

/// <summary>
/// E-invoice manager settings: e-mail templates (name, subject, body) for sending invoices, and the EDS e-invoice API
/// keys, one entry per company tax reg. nr.
/// </summary>
public class EInvoiceManagerConfig
{
    public List<EInvoiceManagerConfig_EMailTemplate> Templates { get; set; } = new();

    public List<EInvoiceManagerConfig_EdsKey> EdsKeys { get; set; } = new();

    /// <summary>Loads the config file; an empty config (with non-null lists) if it is missing or cannot be read.</summary>
    public static EInvoiceManagerConfig Load(string filename)
    {
        var cfg = Utils.LoadDataFromXML<EInvoiceManagerConfig>(filename) ?? new();
        cfg.Templates ??= new();
        cfg.EdsKeys ??= new();
        return cfg;
    }

    public bool Save(string filename)
    {
        return Utils.SaveDataToXML(this, filename);
    }

    /// <summary>Tax reg. nr. as used for the key lookup: trimmed, upper case, spaces removed.</summary>
    public static string NormalizeRegNr(string regnr)
    {
        if (regnr == null) return "";
        return regnr.Replace(" ", "").Trim().ToUpperInvariant();
    }

    /// <summary>The stored EDS key of the company with this tax reg. nr.; null if there is none.</summary>
    public EInvoiceManagerConfig_EdsKey GetEdsKey(string regnr)
    {
        var nr = NormalizeRegNr(regnr);
        if (nr == "" || EdsKeys == null) return null;
        return EdsKeys.FirstOrDefault(x => NormalizeRegNr(x.RegNr) == nr);
    }

    /// <summary>Adds the key, replacing any earlier entries for the same tax reg. nr.</summary>
    public void SetEdsKey(EInvoiceManagerConfig_EdsKey key)
    {
        EdsKeys ??= new();
        var nr = NormalizeRegNr(key.RegNr);
        key.RegNr = nr;
        EdsKeys.RemoveAll(x => NormalizeRegNr(x.RegNr) == nr);
        EdsKeys.Add(key);
    }
}

public class EInvoiceManagerConfig_EMailTemplate
{
    public string Name { get; set; }
    public string Subject { get; set; }
    public string Body { get; set; }
}

/// <summary>
/// EDS e-invoice API key of one company: the API certificate id and its PKCS#8 private key, the key encrypted with a
/// user password (PasswordCrypt: Argon2 + AES-GCM, over the key's base64 DER).
/// </summary>
public class EInvoiceManagerConfig_EdsKey
{
    /// <summary>Company tax reg. nr. (normalized, see EInvoiceManagerConfig.NormalizeRegNr).</summary>
    public string RegNr { get; set; }
    /// <summary>EDS API certificate id, sent in the Authorization header.</summary>
    public string KeyId { get; set; }
    /// <summary>PasswordCrypt output for the base64 of the PKCS#8 DER private key.</summary>
    public string EncryptedKey { get; set; }
    public DateTime SavedAt { get; set; }

    /// <summary>Encrypts the private key (PKCS#8 DER bytes) with the password into EncryptedKey.</summary>
    public void SetPrivateKey(byte[] pkcs8, string password)
    {
        EncryptedKey = PasswordCrypt.EncryptStrongPassword(password, Convert.ToBase64String(pkcs8));
    }

    /// <summary>Decrypts the private key; throws (CryptographicException) on a wrong password.</summary>
    public byte[] GetPrivateKey(string password)
    {
        var b64 = PasswordCrypt.DecryptStrongPassword(password, EncryptedKey);
        return Convert.FromBase64String(b64);
    }
}

/// <summary>Helpers for the EDS API private key file.</summary>
public static class EdsKeyTools
{
    /// <summary>
    /// Reads a PKCS#8 private key: plain base64, PEM (-----BEGIN PRIVATE KEY-----) or binary DER.
    /// </summary>
    public static byte[] ReadPrivateKey(string path)
    {
        var raw = File.ReadAllBytes(path);
        var text = Encoding.ASCII.GetString(raw);
        var b64 = string.Concat(text.Split('\n')
            .Select(l => l.Trim())
            .Where(l => l.Length > 0 && !l.StartsWith("-----")));
        try
        {
            return Convert.FromBase64String(b64);
        }
        catch (FormatException)
        {
            return raw; // assume DER
        }
    }

    /// <summary>True if the bytes import as a PKCS#8 RSA private key.</summary>
    public static bool IsValidRsaPkcs8(byte[] pkcs8)
    {
        try
        {
            using var rsa = RSA.Create();
            rsa.ImportPkcs8PrivateKey(pkcs8, out _);
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }
}
