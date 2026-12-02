using Microsoft.AspNetCore.Mvc;
using Microsoft.Net.Http.Headers;

namespace WMS.WebAPI.Helpers;

// The one way a controller returns a PDF: a Dari file name (filename*) with an
// ASCII name for clients that cannot read it.
public static class PdfFileExtensions
{
    private const string PdfContentType = "application/pdf";

    // Download managers take PDF responses away from the page that asked for
    // them. A client that accepts this type gets the same file inside JSON.
    private const string WrappedContentType = "application/vnd.wms.file+json";

    public static IActionResult PdfFile(
        this ControllerBase controller,
        byte[] content,
        string dariTitle,
        string asciiTitle,
        string number)
    {
        var safeNumber = new string(number
            .Where(character => char.IsAsciiLetterOrDigit(character) ||
                                character is '-' or '_')
            .ToArray());

        var dariFileName = $"{dariTitle.Replace(' ', '-')}-{safeNumber}.pdf";

        controller.Response.Headers.Append(HeaderNames.Vary, HeaderNames.Accept);

        var wrapped = controller.Request.GetTypedHeaders().Accept?.Any(
            accept => accept.MediaType.Equals(
                WrappedContentType, StringComparison.OrdinalIgnoreCase)) == true;

        if (wrapped)
        {
            return new JsonResult(new
            {
                fileName = dariFileName,
                contentType = PdfContentType,
                content
            })
            {
                ContentType = WrappedContentType
            };
        }

        var disposition = new ContentDispositionHeaderValue("attachment")
        {
            FileName = $"{asciiTitle}-{safeNumber}.pdf",
            FileNameStar = dariFileName
        };

        controller.Response.Headers.ContentDisposition = disposition.ToString();

        // No download name here: it would replace the header above.
        return controller.File(content, PdfContentType);
    }
}
