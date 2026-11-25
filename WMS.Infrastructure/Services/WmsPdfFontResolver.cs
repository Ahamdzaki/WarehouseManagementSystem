using PdfSharp.Fonts;

namespace WMS.Infrastructure.Services;

internal sealed class WmsPdfFontResolver : IFontResolver
{
    public FontResolverInfo? ResolveTypeface(
        string familyName,
        bool bold,
        bool italic)
    {
        if (!familyName.Equals("Arial", StringComparison.OrdinalIgnoreCase))
            return null;

        return new FontResolverInfo(bold ? "WmsArialBold" : "WmsArialRegular");
    }

    public byte[]? GetFont(string faceName)
    {
        var bold = faceName switch
        {
            "WmsArialRegular" => false,
            "WmsArialBold" => true,
            _ => throw new ArgumentException($"Unknown PDF font face '{faceName}'.", nameof(faceName))
        };

        var path = FindFontFile(bold);
        if (path == null)
        {
            throw new InvalidOperationException(
                "PDF invoice generation requires Arial, Liberation Sans, or DejaVu Sans fonts installed on the server.");
        }

        return File.ReadAllBytes(path);
    }

    private static string? FindFontFile(bool bold)
    {
        var windowsFonts = Environment.GetFolderPath(Environment.SpecialFolder.Fonts);
        var fileNames = bold
            ? new[] { "arialbd.ttf", "LiberationSans-Bold.ttf", "DejaVuSans-Bold.ttf" }
            : new[] { "arial.ttf", "LiberationSans-Regular.ttf", "DejaVuSans.ttf" };
        var directories = new[]
        {
            windowsFonts,
            "/usr/share/fonts/truetype/msttcorefonts",
            "/usr/share/fonts/truetype/msttcorefonts/",
            "/usr/share/fonts/truetype/liberation2",
            "/usr/share/fonts/truetype/liberation",
            "/usr/share/fonts/truetype/dejavu"
        };

        foreach (var directory in directories.Where(value => !string.IsNullOrWhiteSpace(value)))
        {
            foreach (var fileName in fileNames)
            {
                var path = Path.Combine(directory, fileName);
                if (File.Exists(path))
                    return path;
            }
        }

        return null;
    }
}
