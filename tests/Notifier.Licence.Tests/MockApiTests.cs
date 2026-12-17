using System.IO;
using Notifier.MockApi;

namespace Notifier.Licence.Tests;

public class MockApiTests
{
    [Fact]
    public void LicenceState_AddNextItem_Increments()
    {
        var state = new LicenceState();

        Assert.Equal(new long[] { 301 }, state.Get().ItemIds);

        Assert.Equal(302, state.AddNextItem());
        Assert.Equal(303, state.AddNextItem());
        Assert.Equal(new long[] { 301, 302, 303 }, state.Get().ItemIds);
    }

    [Fact]
    public void LicenceState_Replace_ValidatesItems()
    {
        var state = new LicenceState();

        Assert.Equal(ReplaceResult.Ok, state.Replace(301, 302));
        Assert.Equal(new long[] { 302 }, state.Get().ItemIds);
        Assert.Equal(ReplaceResult.ItemNotFound, state.Replace(301, 303));

        state.Set(new long[] { 302, 303 }, null);
        Assert.Equal(ReplaceResult.ItemAlreadyExists, state.Replace(303, 302));
        Assert.Equal(ReplaceResult.InvalidArguments, state.Replace(302, 302));
    }

    [Fact]
    public void LicencePage_ContainsCountAndIds_AndNoLongDashes()
    {
        var snapshot = new LicenceSnapshot(true, new long[] { 301, 302 }, "http://localhost:5170/licence");

        var html = LicencePage.Build(snapshot, 60);

        Assert.Contains("class=\"count\">2<", html);
        Assert.Contains("#301", html);
        Assert.Contains("#302", html);
        Assert.Contains("http-equiv=\"refresh\" content=\"60\"", html);
        Assert.DoesNotContain('\u2014', html);
        Assert.DoesNotContain('\u2013', html);
    }

    [Fact]
    public void LicencePage_EmptyState_ShowsMessage()
    {
        var snapshot = new LicenceSnapshot(true, Array.Empty<long>(), "http://localhost:5170/licence");

        var html = LicencePage.Build(snapshot, 30);

        Assert.Contains("Trenutno nema licenci", html);
        Assert.Contains("class=\"count\">0<", html);
        Assert.Contains("content=\"30\"", html);
    }
}
