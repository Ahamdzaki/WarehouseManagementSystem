using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Net.Http.Headers;
using WMS.Infrastructure.Pdf;

namespace WMS.WebAPI.Helpers;

// The one way a controller returns a file: a Dari file name (filename*) with
// an ASCII name for clients that cannot read it.
public static class PdfFileExtensions
{
    private const string PdfContentType = "application/pdf";
    private const string ExcelContentType =
        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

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

        return Attachment(controller, content, PdfContentType,
            dariFileName, $"{asciiTitle}-{safeNumber}.pdf");
    }

    // Excel files are named after the report and today's date in Kabul:
    // the Shamsi date in the Dari name, the Gregorian one in the ASCII name.
    public static IActionResult ExcelFile(
        this ControllerBase controller,
        byte[] content,
        string dariTitle,
        string asciiTitle)
    {
        var today = PersianFormat.KabulNow();
        var shamsi = PersianFormat.ShamsiDate(today).Replace('/', '-');
        var gregorian = today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        return Attachment(controller, content, ExcelContentType,
            $"{dariTitle.Replace(' ', '-')}-{shamsi}.xlsx",
            $"{asciiTitle}-{gregorian}.xlsx");
    }

    private static FileContentResult Attachment(
        ControllerBase controller,
        byte[] content,
        string contentType,
        string dariFileName,
        string asciiFileName)
    {
        var disposition = new ContentDispositionHeaderValue("attachment")
        {
            FileName = asciiFileName,
            FileNameStar = dariFileName
        };

        controller.Response.Headers.ContentDisposition = disposition.ToString();

        // No download name here: it would replace the header above.
        return controller.File(content, contentType);
    }
}
