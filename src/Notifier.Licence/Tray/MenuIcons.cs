using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;

namespace Notifier.Licence.Tray;

/// <summary>
/// Crta male ikonice za stavke tray menija koristeći Segoe MDL2 Assets glyphe.
/// </summary>
internal static class MenuIcons
{
    private const string IconFont = "Segoe MDL2 Assets";
    private static readonly Color DefaultColor = Color.FromArgb(31, 41, 55);
    private static readonly Dictionary<(string Glyph, Color Color), Bitmap> Cache = new();

    /// <summary>
    /// Vraća deljeni bitmap iz keša. Pozivaoci ga ne smeju dispose-ovati.
    /// </summary>
    public static Bitmap Glyph(string glyph, Color? color = null)
    {
        var key = (glyph, color ?? DefaultColor);
        if (Cache.TryGetValue(key, out var cached))
            return cached;

        var bitmap = new Bitmap(16, 16, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(bitmap))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            g.Clear(Color.Transparent);

            using var font = new Font(IconFont, 12f, FontStyle.Regular, GraphicsUnit.Pixel);
            using var brush = new SolidBrush(key.Item2);
            using var format = new StringFormat
            {
                Alignment = StringAlignment.Center,
                LineAlignment = StringAlignment.Center
            };
            g.DrawString(glyph, font, brush, new RectangleF(0, 0, 16, 16), format);
        }

        Cache[key] = bitmap;
        return bitmap;
    }
}
