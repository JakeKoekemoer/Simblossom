using Microsoft.Extensions.Logging;
using Simblossom.App.Debugging;
using Simblossom.App.Screens.Day;
using Simblossom.App.Screens.Farm;
using Simblossom.App.Screens.Gallery;
using Simblossom.App.Screens.Start;
using Simblossom.App.Screens.Story;
using Simblossom.App.Screens.System;
using Simblossom.App.Screens.Village;
using Simblossom.App.Services;
using Simblossom.Engine;
using Simblossom.Rendering.Assets;
using Simblossom.Rendering.Cache;

namespace Simblossom.App.Shell;

/// <summary>
/// The single page of the app: it holds the <see cref="ScreenHost"/>, registers every screen, and passes the
/// Android back button and the debug set-up commands on.
/// </summary>
public sealed class MainPage : ContentPage
{
    private readonly AssetCatalog _catalog;
    private readonly BitmapCache _cache;
    private readonly GameServices _game;
    private readonly AppSettings _settings;
    private readonly ScreenHost _host;
    private readonly Simblossom.Audio.GameAudio _audio;
    private AssetGalleryView? _gallery;
    private MapPerfView? _mapPerf;

    public MainPage(ILogger<MainPage> log, AssetCatalog catalog, BitmapCache cache, GameServices game, AppSettings settings, Simblossom.Audio.GameAudio audio, IAssetSource assets)
    {
        _catalog = catalog;
        _cache = cache;
        _game = game;
        _settings = settings;
        _audio = audio;
        BackgroundColor = (Color)Application.Current!.Resources["Parchment"];
        // Backgrounds bleed to the screen edges; each screen keeps its own controls inside the safe area (D1).
        SafeAreaEdges = SafeAreaEdges.None;

        long building = Perf.Start();
        var farm = new FarmScreen(game, catalog, cache);
        _host = new ScreenHost(game, settings, farm, audio);
        Controls.Ui.Audio = audio;
        RegisterScreens();
        Content = _host;

        settings.Changed += () => { SettingsApplier.Apply(settings, _host); audio.ApplySettings(); };
        SettingsApplier.Apply(settings, _host);
        game.LoadMessage += _host.Toast;

        Loaded += (_, _) =>
        {
            log.LogInformation("MainPage loaded (first frame); {Count} assets in the catalog", catalog.Entries.Count);
            bool audioStarted = audio.Start();
            log.LogInformation("Audio output started: {Started}", audioStarted);
            UiProbe.Note($"audio started={audioStarted}");
            audio.SetPlace(Simblossom.Audio.MusicPlace.Farm);
            LoadInstruments(log, assets);
            _host.Go(ScreenHost.Title);
            Perf.Watch();
        };

        DebugCommandBus.Command += OnDebugCommand;
        Perf.Add("startup: build the farm and first page", building);
    }

    private const string SoundFontPath = "audio/GeneralUser-GS.sf2";

    /// <summary>
    /// The SoundFont is big, so it is read in the background; until then (and if it cannot be read) the music plays on the
    /// built-in synthesiser.
    /// </summary>
    private void LoadInstruments(ILogger log, IAssetSource assets) => Task.Run(() =>
    {
        try
        {
            var clock = System.Diagnostics.Stopwatch.StartNew();
            long reading = Perf.Start();
            var stream = assets.Open(SoundFontPath);
            bool loaded = stream is not null && _audio.UseSoundFont(stream);
            log.LogInformation("SoundFont loaded: {Loaded} in {Ms} ms", loaded, clock.ElapsedMilliseconds);
            UiProbe.Note($"soundfont loaded={loaded} ms={clock.ElapsedMilliseconds}");
            Perf.Add("startup: load the SoundFont (in the background)", reading);
        }
        catch (Exception e)
        {
            Diagnostics.Error("Loading the SoundFont", e);
        }
    });

    private void RegisterScreens()
    {
        _host.Register("title", () => new TitleScreen(_host));
        _host.Register("newfarm", () => new NewFarmScreen(_host));
        _host.Register("deletefarm", () => new DeleteFarmPanel(_host));
        _host.Register("quicksettings", () => new SettingsScreen(_host, quick: true));
        _host.Register("endofday", () => new EndOfDayPanel(_host));
        _host.Register("morning", () => new MorningSummaryScreen(_host));
        _host.Register("calendar", () => new CalendarPanel(_host));
        _host.Register("plotdetails", () => new PlotDetailsPanel(_host));
        _host.Register("satchel", () => new SatchelPanel(_host));
        _host.Register("storage", () => new StoragePanel(_host));
        _host.Register("wardrobe", () => new WardrobeScreen(_host));
        _host.Register("menu", () => new MenuPanel(_host));
        _host.Register("settings", () => new SettingsScreen(_host, quick: false));
        _host.Register("quit", () => new QuitPanel(_host));
        _host.Register("map", () => new VillageMapScreen(_host));
        _host.Register("store", () => new ConversationScreen(_host, isStore: true));
        _host.Register("resident", () => new ConversationScreen(_host, isStore: false));
        _host.Register("counter", () => new StoreCounterScreen(_host));
        _host.Register("toolshop", () => new ToolShopScreen(_host));
        _host.Register("marketstall", () => new MarketStallScreen(_host));
        _host.Register("marketscene", () => new MarketSceneScreen(_host));
        _host.Register("marketresults", () => new MarketResultsScreen(_host));
        _host.Register("upgrades", () => new UpgradesScreen(_host));
        _host.Register("workshop", () => new CraftScreen(_host, "workshop"));
        _host.Register("kitchen", () => new KitchenScreen(_host));
        _host.Register("build", () => new BuildPanel(_host));
        _host.Register("buildview", () => new BuildingScreen(_host));
        _host.Register("crops", () => new CropOverviewScreen(_host));
        _host.Register("space", () => new SpaceScreen(_host));
        _host.Register("dayreport", () => new DayReportScreen(_host));
        _host.Register("stand", () => new StandPanel(_host));
        _host.Register("greenhouse", () => new GreenhousePanel(_host));
        _host.Register("cafe", () => new CafeScreen(_host));
        _host.Register("innrestore", () => new CafeScreen(_host, CafeScreen.Inn));
        _host.Register("inn", () => new InnBoardScreen(_host));
        _host.Register("scene", () => new SceneScreen(_host));
        _host.Register("journal", () => new JournalScreen(_host));
        _host.Register("deliver", () => new DeliverScreen(_host));
        _host.Register("intro", () => new IntroScreen(_host));
        _host.Register("contract", () => new ContractScreen(_host));
        _host.Register("finale", () => new FinaleScreen(_host));
        _host.Register("ending", () => new EndingScreen(_host));
        _host.Register("credits", () => new CreditsScreen(_host));
        _host.Register("tip", () => new TipPanel(_host));
        _host.Register("guide", () => new GuideScreen(_host));
        _host.Register("everynumber", () => new TuningScreen(_host));
        _host.Register("backup", () => new BackupPanel(_host));
        _host.Register("crashreports", () => new CrashReportsPanel(_host));
        _host.Register("restore", () => new RestorePanel(_host));
#if DEBUG
        _host.Register("debug", () => new DebugPanel(_host));
#endif
    }

    /// <summary>The Android back button: close the top panel, else go back a screen, else ask to quit (SPEC §3.5).</summary>
    protected override bool OnBackButtonPressed()
    {
        if (Content != _host)
        {
            Content = _host;
            _host.Report();
            return true;
        }
        return _host.Back() || base.OnBackButtonPressed();
    }

    /// <summary>
    /// Debug set-up commands (Debug builds only): screen &lt;id&gt;[:arg], newfarm [seed], back, gallery &lt;row&gt;,
    /// asset &lt;key&gt;, mapperf, setting &lt;name&gt; on|off; everything else goes to the farm.
    /// </summary>
#if DEBUG
    private static int Recurse(int depth) => depth > 0 ? Recurse(depth + 1) + 1 : 0;
#endif

    private void OnDebugCommand(string[] words)
    {
        switch (words[0])
        {
            case "screen" when words.Length > 1 && words[1] == "gallery":
                ShowGallery();
                break;
            case "screen" when words.Length > 1:
                Content = _host;
                if (words[1] == "farm" && _game.Session is null && !_game.Load(1)) _game.StartNew(new NewGameOptions(2026), slot: 1);
                _host.Go(words[1]);
                break;
            case "newfarm":
                ulong seed = words.Length > 1 && ulong.TryParse(words[1], out ulong s) ? s : 2026;
                Content = _host;
                _game.StartNew(new NewGameOptions(seed), slot: words.Length > 2 && int.TryParse(words[2], out int slot) ? slot : 1);
                _host.ShowFarm();
                break;
            case "back":
                OnBackButtonPressed();
                break;
            case "state": // read-only: the whole game state as JSON, in numbered pieces (scripts/e2e/sbtest/state.py puts them back together)
                if (_game.Session is { } reading)
                {
                    var pieces = Simblossom.Engine.TestStateBuilder.Chunks(Simblossom.Engine.TestStateBuilder.Build(reading));
                    for (int i = 0; i < pieces.Count; i++) UiProbe.Note($"state.part {i + 1}/{pieces.Count} {pieces[i]}");
                }
                else UiProbe.Note("state.none");
                break;
#if SB_HOOKS
            case "instantmove" when words.Length > 1:
                DebugSwitches.Set(instantMove: words[1] == "on");
                UiProbe.Note($"instantmove {(DebugSwitches.InstantMove ? "on" : "off")}");
                break;
            case "animations" when words.Length > 1:
                DebugSwitches.Set(noAnimations: words[1] == "off");
                UiProbe.Note($"animations {(DebugSwitches.NoAnimations ? "off" : "on")}");
                break;
#endif
#if SB_HOOKS // these call test hooks that exist only in Debug builds and Profile builds (-p:SimblossomTestHooks=true), never in a Play bundle
            case "water": // the test suite may use this only after it has watered by hand (scripts/e2e/sbtest/guard.py)
                if (_game.Session is { } watering)
                {
                    UiProbe.Note($"water {watering.DebugWaterAll(true)}");
                    _host.FarmScreen.RefreshAfterDebug();
                }
                break;
            case "item" when words.Length > 3: // item <id> <quality> <count>: the suite may add crops and goods only after one crop was grown by hand (guard.py); never coins
                if (_game.Session is { } giving && Enum.TryParse(words[2], true, out Simblossom.Domain.Content.Quality quality) && int.TryParse(words[3], out int count))
                {
                    UiProbe.Note($"item {giving.DebugItem(words[1], quality, count)}");
                    _host.FarmScreen.RefreshAfterDebug();
                }
                break;
#endif
            case "closepanels":
                _host.CloseAllPanels();
                _host.Report();
                break;
            case "practice": // start the practice farm from the farm that is open (a replay)
                _game.BeginPractice(firstRun: false);
                _host.ShowFarm();
                break;
            case "setting" when words.Length > 2:
                SetSetting(words[1], words[2] == "on");
                break;
            case "deleteslots":
                for (int i = 1; i <= 3; i++) _game.Saves.Delete(i, "debug");
                _host.Go(ScreenHost.Title);
                break;
            case "gallery" when words.Length > 1 && int.TryParse(words[1], out int row):
                ShowGallery().ShowRow(row);
                break;
#if SB_HOOKS
            case "perfreport":
                Perf.Write();
                break;
            case "memory":
                // "memory clean" first runs both garbage collectors, to tell what is in use from what is only waiting to be freed.
                // "memory empty" empties the picture cache first, "memory screens" forgets the kept screens first.
                if (words.Length > 1 && words[1] == "empty") _cache.Clear();
                if (words.Length > 1 && words[1] == "screens") _host.RebuildScreens();
                if (words.Length > 1)
                {
                    GC.Collect();
                    GC.WaitForPendingFinalizers();
                    GC.Collect();
                    Java.Lang.JavaSystem.Gc();
                    Java.Lang.JavaSystem.RunFinalization();
                }
                UiProbe.Note(FormattableString.Invariant(
                    $"memory cacheMB={_cache.Bytes / 1048576.0:0.0} cacheCount={_cache.Count} evictions={_cache.Evictions} managedMB={GC.GetTotalMemory(false) / 1048576.0:0.0} screens={_host.BuiltScreens.Count}"));
                break;
            case "heapstats":
                // One line of what holds memory, for scripts/e2e/sbtest/heapdump.py: the .NET heap after a full collection, how the
                // collector sees it, and the app's own long-lived holders. Exact per-type sizes come from a gcdump (docs/testing/E2E.md).
                long live = GC.GetTotalMemory(forceFullCollection: true);
                var gc = GC.GetGCMemoryInfo();
                UiProbe.Note(FormattableString.Invariant(
                    $"heapstats liveMB={live / 1048576.0:0.0} heapMB={gc.HeapSizeBytes / 1048576.0:0.0} fragmentedMB={gc.FragmentedBytes / 1048576.0:0.0} committedMB={gc.TotalCommittedBytes / 1048576.0:0.0} ") +
                    FormattableString.Invariant(
                    $"gen0={GC.CollectionCount(0)} gen1={GC.CollectionCount(1)} gen2={GC.CollectionCount(2)} pssMB={Android.OS.Debug.Pss / 1024.0:0.0} nativeMB={Android.OS.Debug.NativeHeapAllocatedSize / 1048576.0:0.0} ") +
                    FormattableString.Invariant(
                    $"cacheMB={_cache.Bytes / 1048576.0:0.0} cacheCount={_cache.Count} drawLists={_catalog.CachedDrawLists} svgDocs={_catalog.CachedDocuments} ") +
                    $"screens={_host.BuiltScreens.Count} released={_host.ReleasedScreens} viewsReleased={Simblossom.App.Controls.ViewRelease.Released} ids={string.Join(',', _host.BuiltScreens)}");
                break;
#endif
#if DEBUG
            case "crash":
                // SB-35 (Debug only): "crash" throws on the UI thread outside this handler's catch, so the app really dies and leaves a
                // report; "crash overflow" recurses until the stack overflows (leaves only Android's exit record); "crash java" throws a Java exception.
                if (words.Length > 1 && words[1] == "overflow") new Android.OS.Handler(Android.OS.Looper.MainLooper!).Post(() => Recurse(1));
                else if (words.Length > 1 && words[1] == "java") new Android.OS.Handler(Android.OS.Looper.MainLooper!).Post(() => throw new Java.Lang.IllegalStateException("Debug crash (java)"));
                else new Android.OS.Handler(Android.OS.Looper.MainLooper!).Post(() => throw new InvalidOperationException("Debug crash on the UI thread"));
                break;
            case "report" when words.Length > 1:
                // SB-36 (Debug only): "report 3" writes three sample reports without crashing, for the Crash reports screen.
                if (int.TryParse(words[1], out int sample))
                    for (int i = 0; i < Math.Clamp(sample, 0, 25); i++)
                        Diagnostics.Store.Write(DateTime.Now.AddMinutes(-i), "Crash · SampleException", "Sample report " + (i + 1) + "\nWritten by the Debug report command.\n");
                break;
#endif
            case "drawperf":
            {
                var perf = _host.FarmScreen.Canvas.Scene.Times.Summary();
                if (words.Length > 1 && words[1] == "reset") _host.FarmScreen.Canvas.Scene.Times.Clear();
                UiProbe.Note($"drawperf frames={perf.Frames} avg={perf.Average:0.00} p95={perf.P95:0.00} max={perf.Max:0.00}");
                break;
            }
            case "mapperf":
                _mapPerf ??= new MapPerfView(_catalog, _cache);
                Content = _mapPerf;
                UiProbe.Screen("debug.mapperf");
                bool half = words.Length > 1 && words[1] == "half";
                Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(400), () => _mapPerf.Run(half));
                break;
            case "view":
                _host.ReportView();
                break;
            case "orientation" when words.Length > 1:
                // orientation landscape | free: the emulator checks pin the app to landscape; "free" gives the phone its say again
                _host.ForceLandscape = words[1] == "landscape";
                break;
            case "buzz":
                // buzz [strong]: the vibration with the Vibration setting as it is; it must never crash (P21 check)
                _settings.Buzz(words.Length > 1 && words[1] == "strong");
                UiProbe.Note($"buzz haptics={_settings.Haptics}");
                break;
            case "audio":
                UiProbe.Note($"audio running={_audio.IsRunning} place={_audio.Place} piece={_audio.NowPlaying?.Replace(' ', '-') ?? "-"} sampled={_audio.Engine.PlayingSampled} samplednotes={_audio.Engine.SampledCueNotes} music={_settings.Music} musicvolume={_settings.MusicVolume} sound={_settings.SoundEffects} soundvolume={_settings.SoundVolume} peak={_audio.Engine.PeakLevel:0.000} cues={_audio.Engine.CuesPlayed} voices={_settings.Voices} voicevolume={_settings.VoiceVolume} spoken={_audio.LinesSpoken} lastvoice={_audio.LastVoice ?? "-"} lastline={_audio.LastLineSeconds:0.0}s speaking={_audio.Engine.VoicePlaying}");
                break;
            case "fishgallery":
                Content = new Simblossom.App.Screens.Gallery.FishGalleryView();
                UiProbe.Screen("debug.fishgallery");
                break;
            case "asset":
                ShowGallery().ShowSingle(words.Length > 1 ? words[1] : null);
                break;
            case "node" when words.Length > 1 && _game.Session is { } nodeSession:
            {
                // node <id>: the same command a tap on a tree, rock or vein sends (32.4)
                var gathered = nodeSession.Execute(new Simblossom.Contracts.GatherNode(words[1]));
                UiProbe.Note($"node {words[1]} ok={gathered.Ok} {gathered.Reason}");
                break;
            }
            case "probe" when _host.CurrentScreen != ScreenHost.Farm || _host.Panels.Count > 0:
                _host.Report();
                break;
            default:
                _host.FarmScreen.OnDebugCommand(words);
                break;
        }
    }

    private void SetSetting(string name, bool on)
    {
        switch (name)
        {
            case "music": _settings.Music = on; break;
            case "sound": _settings.SoundEffects = on; break;
            case "voices": _settings.Voices = on; break;
            case "largetext": _settings.LargeText = on; break;
            case "reducedeffects": _settings.ReducedEffects = on; break;
            case "haptics": _settings.Haptics = on; break;
            case "lefthanded": _settings.LeftHanded = on; break;
            case "strongoutlines": _settings.StrongOutlines = on; break;
            case "tips": _settings.Tips = on; break;
            case "iconlabels": _settings.ShowLabelWords = on; break;
            case "cropbars": _settings.CropBars = on; break;
        }
        _host.Report();
    }

    private AssetGalleryView ShowGallery()
    {
        _gallery ??= new AssetGalleryView(_catalog, _cache);
        if (Content != _gallery)
        {
            Content = _gallery;
            UiProbe.Screen("debug.gallery");
        }
        Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(600), _gallery.Report);
        return _gallery;
    }
}
