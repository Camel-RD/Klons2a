// Hand-written addition to the Refitter-generated IEInvoiceAPIV2 (kept in its own file so a regeneration does not drop it).

using Refit;
using System.IO;
using System.Threading.Tasks;

namespace KlonsM.Classes.EdsEInvoiceAPI
{
    public partial interface IEInvoiceAPIV2
    {
        /// <summary>
        /// Uploads an e-invoice XML (POST /api/v2/einvoices). Used instead of the generated CreateInvoice, whose
        /// [Body] StreamPart is not sent as raw XML by Refit (only Stream, string and HttpContent bodies are sent as is).
        /// </summary>
        [Headers("Accept: application/json", "Content-Type: application/xml")]
        [Post("/api/v2/einvoices")]
        Task<IApiResponse<MetadataStatusResponse>> CreateInvoiceXml([Query] string fileName, [Body] Stream body);
    }
}
