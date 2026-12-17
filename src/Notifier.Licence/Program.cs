using Notifier.Licence.Logging;
using Notifier.Licence.Tray;

namespace Notifier.Licence;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        System.Windows.Forms.Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        System.Windows.Forms.Application.ThreadException += (_, e) =>
            AppLog.Write($"Neobradjena UI greska: {e.Exception}");
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
            AppLog.Write($"Neobradjena greska: {e.ExceptionObject}");

        using var mutex = new Mutex(true, "Local\\LicenceNotifier", out var createdNew);
        if (!createdNew)
        {
            MessageBox.Show(
                "Licence Notifier je već pokrenut.",
                "Licence Notifier",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
            return;
        }

        System.Windows.Forms.Application.EnableVisualStyles();
        System.Windows.Forms.Application.SetCompatibleTextRenderingDefault(false);
        System.Windows.Forms.Application.Run(new TrayApplicationContext());
    }
}
