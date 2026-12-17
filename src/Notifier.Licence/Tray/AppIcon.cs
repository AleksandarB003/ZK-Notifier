using System.Drawing;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media.Imaging;

namespace Notifier.Licence.Tray;

/// <summary>
/// Učitava ikonicu aplikacije (iz ApplicationIcon u .exe-u) za WPF prozore.
/// </summary>
internal static class AppIcon
{
    private static System.Windows.Media.ImageSource? _cached;

    public static System.Windows.Media.ImageSource Load()
    {
        if (_cached is not null)
            return _cached;

        try
        {
            var processPath = Environment.ProcessPath;
            if (!string.IsNullOrWhiteSpace(processPath))
            {
                using var icon = Icon.ExtractAssociatedIcon(processPath);
                if (icon is not null)
                {
                    var source = Imaging.CreateBitmapSourceFromHIcon(
                        icon.Handle,
                        Int32Rect.Empty,
                        BitmapSizeOptions.FromEmptyOptions());
                    source.Freeze();
                    _cached = source;
                    return _cached;
                }
            }
        }
        catch
        {
            // ako iz nekog razloga ne uspe, koristi se prazna sličica
        }

        var empty = BitmapSource.Create(
            1, 1, 96, 96,
            System.Windows.Media.PixelFormats.Bgra32,
            null,
            new byte[4],
            4);
        empty.Freeze();
        _cached = empty;
        return _cached;
    }
}
