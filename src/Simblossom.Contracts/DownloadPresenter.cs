namespace Simblossom.Contracts;

/// <summary>Where Google Play has got to with the asset pack. The App translates Play's own codes into these.</summary>
public enum PackState
{
    Unknown,
    NotInstalled,
    Pending,
    Downloading,
    Transferring,
    Completed,
    Failed,
    Canceled,
    WaitingForWifi,
    RequiresConfirmation,
}

/// <summary>What the one button of the download screen does.</summary>
public enum DownloadButton
{
    None,
    TryAgain,
    AskPlay,
}

/// <summary>Everything the download screen draws, and whether it should ask Play for the pack by itself.</summary>
public sealed record DownloadView(
    string Title,
    string Message,
    double Progress,
    string ProgressText,
    string? ButtonText,
    DownloadButton Button,
    bool Ready,
    bool ShouldFetch);

/// <summary>The words of the one-time download of the art and music (SPEC 3.9, delivery). No clocks, no countdowns.</summary>
public static class DownloadPresenter
{
    private const string Title = "Fetching the art and music";
    private const double Mb = 1024 * 1024;

    public static DownloadView Present(PackState state, long downloadedBytes, long totalBytes)
    {
        double progress = totalBytes > 0 ? Math.Clamp((double)downloadedBytes / totalBytes, 0, 1) : 0;
        string words = totalBytes > 0 ? Words(progress, totalBytes) : "";

        DownloadView View(string message, string? buttonText = null, DownloadButton button = DownloadButton.None, bool fetch = false) =>
            new(Title, message, progress, words, buttonText, button, Ready: false, fetch);

        return state switch
        {
            PackState.Completed => new(Title, "Everything is here.", 1, "", null, DownloadButton.None, Ready: true, ShouldFetch: false),
            PackState.Downloading => View("This happens once. After that the game works without the internet."),
            PackState.Transferring => View("Putting everything in its place.") with { Progress = 1, ProgressText = "" },
            PackState.Pending => View("Waiting for Google Play to begin."),
            PackState.WaitingForWifi => View("Waiting for Wi-Fi. You can also download over mobile data.", "Download now", DownloadButton.AskPlay),
            PackState.RequiresConfirmation => View("Google Play needs your go-ahead.", "Continue", DownloadButton.AskPlay),
            PackState.Failed => View("The download did not finish. Check your connection, then try again.", "Try again", DownloadButton.TryAgain),
            PackState.Canceled => View("The download was stopped.", "Try again", DownloadButton.TryAgain),
            _ => View("Asking Google Play for the rest of the farm.", fetch: true),
        };
    }

    /// <summary>
    /// Play's answer to a request can arrive after the first progress report: news from an earlier stage of the same
    /// download is dropped, so the bar never moves backwards.
    /// </summary>
    public static bool IsStale(PackState shown, PackState heard) =>
        Stage(heard) > 0 && Stage(shown) > Stage(heard);

    private static int Stage(PackState state) => state switch
    {
        PackState.Pending => 1,
        PackState.Downloading => 2,
        PackState.Transferring => 3,
        _ => 0,
    };

    private static string Words(double progress, long totalBytes)
    {
        int total = (int)Math.Round(totalBytes / Mb);
        int done = (int)Math.Round(progress * totalBytes / Mb);
        return $"{done} of {total} MB ({(int)Math.Floor(progress * 100)}%)";
    }
}
