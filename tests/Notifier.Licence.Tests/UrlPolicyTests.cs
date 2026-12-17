using Notifier.Licence.Logic;

namespace Notifier.Licence.Tests;

public class UrlPolicyTests
{
    [Theory]
    [InlineData("http://localhost:5170")]
    [InlineData("http://localhost:5170/")]
    [InlineData("https://example.com/api")]
    [InlineData("https://example.com/api/base")]
    public void TryValidateServiceUrl_AcceptsHttpAndHttps(string url)
    {
        Assert.True(UrlPolicy.TryValidateServiceUrl(url, out var uri, out var error));
        Assert.Null(error);
        Assert.NotNull(uri);
    }

    [Theory]
    [InlineData("")]
    [InlineData("nije-url")]
    [InlineData("ftp://example.com")]
    [InlineData("http://user:pass@example.com")]
    [InlineData("https://example.com/api?token=abc")]
    [InlineData("https://example.com/api#fragment")]
    public void TryValidateServiceUrl_RejectsUnsafeOrUnsupportedUrls(string url)
    {
        Assert.False(UrlPolicy.TryValidateServiceUrl(url, out _, out var error));
        Assert.False(string.IsNullOrWhiteSpace(error));
    }

    [Theory]
    [InlineData("http://localhost:5170/licence", true)]
    [InlineData("https://example.com/page?id=1#top", true)]
    [InlineData("", false)]
    [InlineData("file:///C:/Windows/System32/cmd.exe", false)]
    [InlineData("javascript:alert(1)", false)]
    [InlineData("ms-settings:notifications", false)]
    public void TryCreateSafeBrowserUri_AllowsOnlyHttpAndHttps(string url, bool expected)
    {
        Assert.Equal(expected, UrlPolicy.TryCreateSafeBrowserUri(url, out _));
    }
}
