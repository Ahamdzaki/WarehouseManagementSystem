using QuestPDF;
using QuestPDF.Drawing;
using QuestPDF.Infrastructure;

namespace WMS.Infrastructure.Pdf;

// Registers the bundled Persian font once, when the application starts.
public static class PersianPdfFonts
{
    public const string Family = "Vazirmatn";

    private static readonly string[] Files =
        ["Vazirmatn-Regular.ttf", "Vazirmatn-Bold.ttf"];

    private static readonly Lock Gate = new();
    private static bool _registered;

    public static void Register()
    {
        lock (Gate)
        {
            if (_registered)
                return;

            Settings.License = LicenseType.Community;

            // Documents must look the same on every machine, and an unusual
            // character in a name must never make a download fail.
            Settings.UseSystemFonts = false;
            Settings.ThrowOnMissingTextGlyphs = false;

            foreach (var file in Files)
            {
                var path = Path.Combine(
                    AppContext.BaseDirectory, "Pdf", "Fonts", file);

                using var stream = File.OpenRead(path);
                FontManager.RegisterFontFromStream(stream);
            }

            _registered = true;
        }
    }
}
