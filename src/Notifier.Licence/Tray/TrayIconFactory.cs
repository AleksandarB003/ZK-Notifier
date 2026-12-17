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
/// Generise tray ikonicu:
/// 0 licenci = zelena, 1-9 = plava, 10 i više = crvena,
/// greska = siva sa "!", pauzirano = siva sa "II".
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

            Color background;
            string text;

            if (mode == TrayIconMode.Error)
            {
                background = Color.FromArgb(107, 114, 128);
                text = "!";
            }
            else if (mode == TrayIconMode.Paused)
            {
                background = Color.FromArgb(107, 114, 128);
                text = "II";
            }
            else
            {
                background = count switch
                {
                    null => Color.FromArgb(37, 99, 235),
                    0 => Color.FromArgb(22, 163, 74),
                    >= HighCountThreshold => Color.FromArgb(220, 38, 38),
                    _ => Color.FromArgb(37, 99, 235)
                };
                text = count is null ? "\u2022" : count.Value > 99 ? "99+" : count.Value.ToString();
            }

            using var brush = new SolidBrush(background);
            g.FillEllipse(brush, 1, 1, 30, 30);

            var fontSize = text.Length switch
            {
                <= 1 => 16f,
                2 => 13f,
                _ => 10f
            };

            using var font = new Font("Segoe UI", fontSize, FontStyle.Bold, GraphicsUnit.Pixel);
            using var format = new StringFormat
            {
                Alignment = StringAlignment.Center,
                LineAlignment = StringAlignment.Center
            };
            g.DrawString(text, font, Brushes.White, new RectangleF(0, 1, 32, 31), format);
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
}
