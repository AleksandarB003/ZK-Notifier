using Notifier.Licence.Settings;
using Notifier.Licence.Tray;

namespace Notifier.Licence.Tests;

public class DialogSmokeTests
{
    [Fact]
    public void Dialogs_CanBeConstructed()
    {
        Exception? error = null;
        var thread = new Thread(() =>
        {
            try
            {
                _ = new SettingsWindow(new AppSettings());
                _ = new MuteDialog();
                _ = new ScheduleLicenceDialog();
                _ = new TestNotificationDialog();
                _ = new AboutWindow();
            }
            catch (Exception ex)
            {
                error = ex;
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();

        Assert.True(thread.Join(TimeSpan.FromSeconds(10)));
        Assert.Null(error);
    }
}
