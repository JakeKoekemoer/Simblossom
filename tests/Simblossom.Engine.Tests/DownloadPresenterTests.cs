using Simblossom.Contracts;

namespace Simblossom.Engine.Tests;

/// <summary>The words and buttons of the one-time download of the art and music (SPEC 3.9, delivery).</summary>
public class DownloadPresenterTests
{
    private const long Mb = 1024 * 1024;

    [Theory]
    [InlineData(PackState.NotInstalled)]
    [InlineData(PackState.Unknown)]
    public void APackNobodyAskedFor_IsAskedForAtOnce(PackState state)
    {
        var view = DownloadPresenter.Present(state, 0, 0);

        Assert.True(view.ShouldFetch);
        Assert.False(view.Ready);
        Assert.Equal(DownloadButton.None, view.Button);
        Assert.Null(view.ButtonText);
    }

    [Theory]
    [InlineData(PackState.Pending)]
    [InlineData(PackState.Downloading)]
    [InlineData(PackState.Transferring)]
    public void ADownloadUnderWay_JustWaits(PackState state)
    {
        var view = DownloadPresenter.Present(state, 5 * Mb, 40 * Mb);

        Assert.False(view.ShouldFetch);
        Assert.False(view.Ready);
        Assert.Equal(DownloadButton.None, view.Button);
    }

    [Fact]
    public void Downloading_SaysHowFarItIsInWordsAndAsABar()
    {
        var view = DownloadPresenter.Present(PackState.Downloading, 10 * Mb, 40 * Mb);

        Assert.Equal(0.25, view.Progress, 3);
        Assert.Equal("10 of 40 MB (25%)", view.ProgressText);
        Assert.Contains("once", view.Message);
    }

    [Theory]
    [InlineData(0, 0, 0.0)]
    [InlineData(50, 40, 1.0)]
    [InlineData(-5, 40, 0.0)]
    public void Progress_StaysBetweenNothingAndEverything(int downloadedMb, int totalMb, double expected)
    {
        var view = DownloadPresenter.Present(PackState.Downloading, downloadedMb * Mb, totalMb * Mb);

        Assert.Equal(expected, view.Progress, 3);
    }

    [Fact]
    public void BeforeTheSizeIsKnown_NoNumbersAreShown()
    {
        Assert.Equal("", DownloadPresenter.Present(PackState.Pending, 0, 0).ProgressText);
    }

    [Fact]
    public void Transferring_ShowsAFullBar()
    {
        Assert.Equal(1.0, DownloadPresenter.Present(PackState.Transferring, 0, 0).Progress, 3);
    }

    [Theory]
    [InlineData(PackState.Failed)]
    [InlineData(PackState.Canceled)]
    public void AStoppedDownload_OffersToTryAgain(PackState state)
    {
        var view = DownloadPresenter.Present(state, 0, 40 * Mb);

        Assert.Equal(DownloadButton.TryAgain, view.Button);
        Assert.Equal("Try again", view.ButtonText);
        Assert.False(view.ShouldFetch);
        Assert.False(view.Ready);
    }

    [Theory]
    [InlineData(PackState.WaitingForWifi, "Download now")]
    [InlineData(PackState.RequiresConfirmation, "Continue")]
    public void WhenPlayWantsAYes_TheButtonOpensPlaysOwnQuestion(PackState state, string button)
    {
        var view = DownloadPresenter.Present(state, 0, 40 * Mb);

        Assert.Equal(DownloadButton.AskPlay, view.Button);
        Assert.Equal(button, view.ButtonText);
    }

    [Fact]
    public void Completed_IsReady()
    {
        var view = DownloadPresenter.Present(PackState.Completed, 40 * Mb, 40 * Mb);

        Assert.True(view.Ready);
        Assert.Equal(DownloadButton.None, view.Button);
        Assert.Equal(1.0, view.Progress, 3);
    }

    [Theory]
    [InlineData(PackState.Downloading, PackState.Pending, true)]
    [InlineData(PackState.Transferring, PackState.Pending, true)]
    [InlineData(PackState.Transferring, PackState.Downloading, true)]
    [InlineData(PackState.Unknown, PackState.Pending, false)]
    [InlineData(PackState.Pending, PackState.Downloading, false)]
    [InlineData(PackState.Downloading, PackState.Failed, false)]
    [InlineData(PackState.Downloading, PackState.WaitingForWifi, false)]
    [InlineData(PackState.Failed, PackState.Pending, false)]
    public void LateNews_NeverMovesTheBarBackwards(PackState shown, PackState heard, bool stale)
    {
        Assert.Equal(stale, DownloadPresenter.IsStale(shown, heard));
    }

    [Fact]
    public void EveryState_HasATitleAndAMessage_AndNoClock()
    {
        foreach (var state in Enum.GetValues<PackState>())
        {
            var view = DownloadPresenter.Present(state, Mb, 40 * Mb);

            Assert.False(string.IsNullOrWhiteSpace(view.Title), state.ToString());
            Assert.False(string.IsNullOrWhiteSpace(view.Message), state.ToString());
            foreach (var word in new[] { "second", "minute", "remaining" })
                Assert.DoesNotContain(word, view.Message + view.ProgressText, StringComparison.OrdinalIgnoreCase);
        }
    }
}
