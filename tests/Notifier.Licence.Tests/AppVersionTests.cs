using Notifier.Licence.Logic;

namespace Notifier.Licence.Tests;

public class AppVersionTests
{
    [Fact]
    public void Display_IsNonEmpty_AndHasNoBuildMetadataSuffix()
    {
        Assert.False(string.IsNullOrWhiteSpace(AppVersion.Display));
        Assert.DoesNotContain("+", AppVersion.Display);
        Assert.Equal(AppVersion.GetDisplayVersion(), AppVersion.Display);
    }
}
