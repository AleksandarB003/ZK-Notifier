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
/// Tray ikonica za Licence Notifier: teal zaobljena pločica sa belim ključem,
/// plus mali badge sa brojem (0 = zeleno, 1-9 = plavo, 10+ = crveno).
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
                DrawCenteredGlyph(g, "!", 18f);
            }
            else if (mode == TrayIconMode.Paused)
            {
                DrawBase(g, Color.FromArgb(107, 114, 128));
                using var brush = new SolidBrush(Color.White);
                g.FillRectangle(brush, 10, 9, 4, 14);
                g.FillRectangle(brush, 18, 9, 4, 14);
            }
            else
            {
                DrawBase(g, Color.FromArgb(15, 118, 110));
                DrawKey(g);

                if (count is int value)
                    DrawBadge(g, value);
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

    private static void DrawKey(Graphics g)
    {
        using var pen = new Pen(Color.White, 2.4f)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round,
            LineJoin = LineJoin.Round
        };

        // Glava ključa (prsten)
        g.DrawEllipse(pen, 6.4f, 6.4f, 9.2f, 9.2f);
        // Vrat ključa
        g.DrawLine(pen, 15.4f, 11f, 26f, 11f);
        // Zupci
        g.DrawLine(pen, 21.2f, 11f, 21.2f, 16.2f);
        g.DrawLine(pen, 25.4f, 11f, 25.4f, 15.4f);
    }

    private static void DrawBadge(Graphics g, int count)
    {
        var background = count switch
        {
            0 => Color.FromArgb(22, 163, 74),
            >= HighCountThreshold => Color.FromArgb(220, 38, 38),
            _ => Color.FromArgb(37, 99, 235)
        };

        const float centerX = 23f;
        const float centerY = 23f;
        const float radius = 6.4f;
        var rect = new RectangleF(centerX - radius, centerY - radius, radius * 2, radius * 2);

        using (var brush = new SolidBrush(background))
            g.FillEllipse(brush, rect);
        using (var pen = new Pen(Color.White, 1f))
            g.DrawEllipse(pen, rect);

        var text = count > 99 ? "99+" : count.ToString();
        var fontSize = text.Length switch
        {
            <= 1 => 10.5f,
            2 => 8.8f,
            _ => 6.6f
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
            new RectangleF(rect.X, rect.Y - 0.6f, rect.Width, rect.Height),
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
