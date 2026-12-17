using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace Notifier.Licence.Tray;

/// <summary>
/// Generise tray ikonicu sa brojem licenci (ili "!" kada je greska).
/// </summary>
internal static class TrayIconFactory
{
    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool DestroyIcon(IntPtr hIcon);

    public static Icon Create(int? count, bool isError = false)
    {
        using var bitmap = new Bitmap(32, 32, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(bitmap))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            g.Clear(Color.Transparent);

            var background = isError ? Color.FromArgb(107, 114, 128) : Color.FromArgb(37, 99, 235);
            using var brush = new SolidBrush(background);
            g.FillEllipse(brush, 1, 1, 30, 30);

            var text = isError
                ? "!"
                : count is null
                    ? "\u2022"
                    : count.Value > 99
                        ? "99+"
                        : count.Value.ToString();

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
