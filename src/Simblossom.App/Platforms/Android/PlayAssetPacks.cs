using Android.Gms.Extensions;
using Simblossom.Contracts;
using Xamarin.Google.Android.Play.Core.AssetPacks;
using Xamarin.Google.Android.Play.Core.AssetPacks.Model;

namespace Simblossom.App;

/// <summary>
/// The art and the SoundFont of a Play bundle: where they are, and asking Google Play for them when they are not there yet.
/// The Play Store does the downloading; the game has no network code. An APK carries the files inside and needs none of this.
/// </summary>
public sealed class PlayAssetPacks
{
    /// <summary>The pack's name in the bundle (Simblossom.App.csproj).</summary>
    private const string Pack = "gameassets";

    private const string Marker = "assets/asset-manifest.json";

    private IAssetPackManager? _manager;
    private AssetPackStateUpdateListenerWrapper? _listener;

    /// <summary>Play's news about the pack: state, bytes downloaded, bytes in all.</summary>
    public event Action<PackState, long, long>? Changed;

    private IAssetPackManager Manager => _manager ??= AssetPackManagerFactory.GetInstance(Android.App.Application.Context);

    /// <summary>
    /// Points <paramref name="source"/> at the art if it is on the phone. Asked at every launch: Play may move or replace the
    /// folder when the game updates, so the path is never remembered.
    /// </summary>
    public bool TryUse(PackageAssetSource source)
    {
        if (InThePackage()) return true;
        try
        {
            var folder = Manager.GetPackLocation(Pack)?.AssetsPath();
            if (folder is null || !File.Exists(Path.Combine(folder, Marker))) return false;
            source.PackFolder = folder;
            return true;
        }
        catch (Exception e)
        {
            Diagnostics.Error("PlayAssetPacks.TryUse", e);
            return false;
        }
    }

    private static bool InThePackage()
    {
        try
        {
            using var stream = Android.App.Application.Context.Assets!.Open(Marker);
            return true;
        }
        catch (Java.IO.IOException)
        {
            return false;
        }
    }

    public void Watch()
    {
        if (_listener is not null) return;
        try
        {
            _listener = new AssetPackStateUpdateListenerWrapper();
            _listener.StateUpdate += OnState;
            Manager.RegisterListener(_listener.Listener!);
        }
        catch (Exception e)
        {
            Diagnostics.Error("PlayAssetPacks.Watch", e);
        }
    }

    public void StopWatching()
    {
        if (_listener is null) return;
        try
        {
            _listener.StateUpdate -= OnState;
            Manager.UnregisterListener(_listener.Listener!);
        }
        catch (Exception e)
        {
            Diagnostics.Error("PlayAssetPacks.StopWatching", e);
        }
        _listener = null;
    }

    /// <summary>Asks Play where it has got to.</summary>
    public async Task Check() => await Tell(() => Manager.GetPackStates([Pack])!);

    /// <summary>Asks Play to download the pack (again, after a failure).</summary>
    public async Task Fetch() => await Tell(() => Manager.Fetch([Pack])!);

    /// <summary>Play's own question: "download over mobile data?" or "go ahead?".</summary>
    public void AskPlay()
    {
        try
        {
            var activity = Platform.CurrentActivity;
            if (activity is not null) Manager.ShowConfirmationDialog(activity);
        }
        catch (Exception e)
        {
            Diagnostics.Error("PlayAssetPacks.AskPlay", e);
        }
    }

    private async Task Tell(Func<Android.Gms.Tasks.Task> ask)
    {
        try
        {
            var states = await ask().AsAsync<AssetPackStates>();
            if (states.PackStates()?.TryGetValue(Pack, out var state) == true) Report(state);
            else Changed?.Invoke(PackState.Failed, 0, 0);
        }
        catch (Exception e)
        {
            // Offline, or a bundle that did not come from Play.
            Diagnostics.Error("PlayAssetPacks", e);
            Changed?.Invoke(PackState.Failed, 0, 0);
        }
    }

    private void OnState(object? sender, AssetPackStateUpdateListenerWrapper.AssetPackStateEventArgs e)
    {
        if (e.State is { } state && state.Name() == Pack) Report(state);
    }

    private void Report(AssetPackState state) =>
        Changed?.Invoke(Translate(state.Status()), state.BytesDownloaded(), state.TotalBytesToDownload());

    private static PackState Translate(int status) => status switch
    {
        AssetPackStatus.Pending => PackState.Pending,
        AssetPackStatus.Downloading => PackState.Downloading,
        AssetPackStatus.Transferring => PackState.Transferring,
        AssetPackStatus.Completed => PackState.Completed,
        AssetPackStatus.Failed => PackState.Failed,
        AssetPackStatus.Canceled => PackState.Canceled,
        AssetPackStatus.WaitingForWifi => PackState.WaitingForWifi,
        AssetPackStatus.NotInstalled => PackState.NotInstalled,
        AssetPackStatus.RequiresUserConfirmation => PackState.RequiresConfirmation,
        _ => PackState.Unknown,
    };
}
