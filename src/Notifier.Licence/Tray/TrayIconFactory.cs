using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace Notifier.Licence.Tray;

internal enum TrayIconMode
{
    Normal,
    Error,
    Paused
}

/// <summary>
/// Tray ikonica za Licence Notifier: zaobljena pločica u boji sa belim ključem
/// preko gornjeg dela i velikim belim brojem ispod (0 = zelena, 1-9 = narandžasta,
/// 10+ = crvena).
/// Greška = siva pločica sa "!", pauza = siva pločica sa "II".
/// </summary>
internal static class TrayIconFactory
{
    private const int HighCountThreshold = 10;

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool DestroyIcon(IntPtr hIcon);

    public static Icon Create(int? count, TrayIconMode mode)
    {
        using var bitmap = new Bitmap(32, 32, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(bitmap))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            g.Clear(Color.Transparent);

            if (mode == TrayIconMode.Error)
            {
                DrawBase(g, Color.FromArgb(107, 114, 128));
                DrawCenteredGlyph(g, "!", 19f);
            }
            else if (mode == TrayIconMode.Paused)
            {
                DrawBase(g, Color.FromArgb(107, 114, 128));
                using var brush = new SolidBrush(Color.White);
                g.FillRectangle(brush, 10, 8, 4, 16);
                g.FillRectangle(brush, 18, 8, 4, 16);
            }
            else
            {
                var background = count switch
                {
                    null => Color.FromArgb(15, 118, 110),
                    0 => Color.FromArgb(22, 163, 74),
                    >= HighCountThreshold => Color.FromArgb(220, 38, 38),
                    _ => Color.FromArgb(224, 122, 31)
                };

                DrawBase(g, background);
                DrawKey(g);

                if (count is int value)
                    DrawNumber(g, value);
            }
        }

        var handle = bitmap.GetHicon();
        try
        {
            using var temporary = Icon.FromHandle(handle);
            return (Icon)temporary.Clone();
        }
        finally
        {
            DestroyIcon(handle);
        }
    }

    private static void DrawBase(Graphics g, Color color)
    {
        using var path = RoundedRect(new RectangleF(1, 1, 30, 30), 7f);
        using var brush = new SolidBrush(color);
        g.FillPath(brush, path);
    }

    private static GraphicsPath RoundedRect(RectangleF rect, float radius)
    {
        var path = new GraphicsPath();
        var diameter = radius * 2;
        path.AddArc(rect.X, rect.Y, diameter, diameter, 180, 90);
        path.AddArc(rect.Right - diameter, rect.Y, diameter, diameter, 270, 90);
        path.AddArc(rect.Right - diameter, rect.Bottom - diameter, diameter, diameter, 0, 90);
        path.AddArc(rect.X, rect.Bottom - diameter, diameter, diameter, 90, 90);
        path.CloseFigure();
        return path;
    }

    /// <summary>
    /// Beli ključ preko gornjeg dela pločice, da se ikonica jasno razlikuje
    /// od drugih aplikacija koje samo prikazuju broj.
    /// </summary>
    private static void DrawKey(Graphics g)
    {
        using var pen = new Pen(Color.White, 2.1f)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round,
            LineJoin = LineJoin.Round
        };

        // Glava ključa (prsten)
        g.DrawEllipse(pen, 4.6f, 4.2f, 7.4f, 7.4f);
        // Vrat ključa
        g.DrawLine(pen, 11.8f, 7.9f, 25.5f, 7.9f);
        // Zupci
        g.DrawLine(pen, 18.8f, 7.9f, 18.8f, 11.8f);
        g.DrawLine(pen, 23.2f, 7.9f, 23.2f, 11.2f);
    }

    private static void DrawNumber(Graphics g, int count)
    {
        var text = count > 99 ? "99+" : count.ToString();
        var fontSize = text.Length switch
        {
            <= 1 => 17f,
            2 => 13.5f,
            _ => 9f
        };

        using var font = new Font("Segoe UI", fontSize, FontStyle.Bold, GraphicsUnit.Pixel);
        using var format = new StringFormat
        {
            Alignment = StringAlignment.Center,
            LineAlignment = StringAlignment.Center
        };
        g.DrawString(
            text,
            font,
            Brushes.White,
            new RectangleF(2, 12, 28, 18),
            format);
    }

    private static void DrawCenteredGlyph(Graphics g, string text, float fontSize)
    {
        using var font = new Font("Segoe UI", fontSize, FontStyle.Bold, GraphicsUnit.Pixel);
        using var format = new StringFormat
        {
            Alignment = StringAlignment.Center,
            LineAlignment = StringAlignment.Center
        };
        g.DrawString(text, font, Brushes.White, new RectangleF(0, 1, 32, 31), format);
    }
}
