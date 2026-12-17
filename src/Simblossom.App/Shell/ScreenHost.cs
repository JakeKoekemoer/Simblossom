using Simblossom.App.Controls;
using Simblossom.App.Debugging;
using Simblossom.App.Screens.Farm;
using Simblossom.App.Services;
using Simblossom.Rendering;

namespace Simblossom.App.Shell;

/// <summary>
/// A full screen or an overlay panel. Laid out in the design's 915 × 412 units on <see cref="Surface"/>, which is
/// scaled uniformly to the device and centred; the background bleeds to the edges (Appendix D1).
/// </summary>
public abstract class GameScreen : Grid
{
    public const double DesignWidth = 915, DesignHeight = 412;

    protected GameScreen(string id, ScreenHost host, bool isPanel)
    {
        ScreenId = id;
        Host = host;
        IsPanel = isPanel;
        SafeAreaEdges = SafeAreaEdges.None;

        if (isPanel)
        {
            // A scrim under the panel: tapping outside closes it.
            var scrim = new BoxView { Color = Palette.Scrim, AutomationId = id + ".scrim" };
            scrim.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(() => { if (CloseOnOutsideTap) Host.ClosePanel(); }) });
            Children.Add(scrim);
        }
        else
        {
            Children.Add(new ParchmentBackground());
        }

        Surface = new AbsoluteLayout
        {
            WidthRequest = DesignWidth,
            HeightRequest = DesignHeight,
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center,
            SafeAreaEdges = SafeAreaEdges.None,
        };
        if (isPanel)
        {
            Surface.InputTransparent = true;
            Surface.CascadeInputTransparent = false;
        }
        Children.Add(Surface);
        SizeChanged += (_, _) =>
        {
            if (Width <= 0 || Height <= 0) return;

            // A screen that has a portrait layout turns the design on its side when the phone is held upright (13 Nov).
            bool portrait = SupportsPortrait && OrientationPolicy.IsPortrait((float)Width, (float)Height);
            if (portrait != Portrait)
            {
                Portrait = portrait;
                var (w, h) = OrientationPolicy.DesignSize(portrait);
                Surface.WidthRequest = w;
                Surface.HeightRequest = h;
                ApplyLayout(portrait);
            }
            var (designW, designH) = OrientationPolicy.DesignSize(Portrait);
            Surface.Scale = Math.Min(Width / designW, Height / designH);
        };
    }

    public string ScreenId { get; }

    /// <summary>True while this screen is laid out upright (412 by 915). Only a screen that <see cref="SupportsPortrait"/> ever is.</summary>
    protected bool Portrait { get; private set; }

    /// <summary>The front-end screens (title, New farm, How to play and the panels on the title) have an upright layout; the game never does.</summary>
    protected virtual bool SupportsPortrait => false;

    /// <summary>Moves the screen's views to their upright or landscape places. The constructor lays out landscape; this is called on every turn.</summary>
    protected virtual void ApplyLayout(bool portrait)
    {
    }

    /// <summary>Gives an already placed view new bounds on the design surface (or on a layout inside it).</summary>
    protected static void Move(View view, double x, double y, double width = -1, double height = -1) =>
        AbsoluteLayout.SetLayoutBounds(view, new Rect(x, y, width < 0 ? AbsoluteLayout.AutoSize : width, height < 0 ? AbsoluteLayout.AutoSize : height));

    public bool IsPanel { get; }

    /// <summary>
    /// Where a control of this screen is on screen, in the frame of the screen itself (what the walkthrough rings), or null when it is
    /// hidden or scrolled out of sight. An id ending in * matches the first visible control whose id starts with the rest ("counter.sellall.*").
    /// </summary>
    public Rect? FocusRect(string id)
    {
        if (Width <= 0 || Height <= 0 || Surface.Width <= 0) return null;
        bool prefix = id.EndsWith("*", StringComparison.Ordinal);
        string key = prefix ? id[..^1] : id;
        foreach (var view in Matches(Surface, key, prefix))
        {
            if (Measure(view) is not { } m) continue;
            var visible = m.Rect.Intersect(m.Clip);
            if (visible.Width < 2 || visible.Height < 2) continue;

            // The surface is scaled about its middle, which is the middle of this screen.
            double s = Surface.Scale;
            return new Rect(Width / 2 + (visible.X - Surface.Width / 2) * s, Height / 2 + (visible.Y - Surface.Height / 2) * s, visible.Width * s, visible.Height * s);
        }
        return null;
    }

    private static IEnumerable<VisualElement> Matches(Element root, string key, bool prefix)
    {
        if (root is VisualElement visual && visual.AutomationId is { Length: > 0 } id && (prefix ? id.StartsWith(key, StringComparison.Ordinal) : id == key))
            yield return visual;
        if (root is IVisualTreeElement tree)
        {
            foreach (var child in tree.GetVisualChildren())
                if (child is Element element)
                    foreach (var found in Matches(element, key, prefix))
                        yield return found;
        }
    }

    /// <summary>A view place on the surface, with the area its scroll views let through (null when it, or something around it, is hidden).</summary>
    private (Rect Rect, Rect Clip)? Measure(VisualElement view)
    {
        if (ReferenceEquals(view, Surface)) return (new Rect(0, 0, Surface.Width, Surface.Height), new Rect(0, 0, Surface.Width, Surface.Height));
        if (!view.IsVisible || view.Width <= 0 || view.Height <= 0 || view.Parent is not VisualElement parent) return null;
        if (Measure(parent) is not { } p) return null;

        var scroll = parent as ScrollView;
        var rect = new Rect(p.Rect.X + view.X - (scroll?.ScrollX ?? 0), p.Rect.Y + view.Y - (scroll?.ScrollY ?? 0), view.Width, view.Height);
        var clip = scroll is null ? p.Clip : p.Clip.Intersect(p.Rect);
        return (rect, clip);
    }

    protected ScreenHost Host { get; }

    protected GameServices Game => Host.Game;

    protected AbsoluteLayout Surface { get; }

    /// <summary>Panels close when the scrim is tapped, unless a choice must be made.</summary>
    protected virtual bool CloseOnOutsideTap => true;

    /// <summary>Called each time the screen is shown, with the argument after the colon in "id:arg".</summary>
    public virtual void OnShown(string? argument)
    {
    }

    /// <summary>
    /// Called when a panel that was opened on top of this screen has closed and this screen is in front again, so it can show what changed
    /// underneath (the greenhouse beds after planting from their details panel).
    /// </summary>
    /// <summary>The screen was replaced by another full screen (P30.23). Let go of anything heavy; it is shown again with <see cref="OnShown"/>.</summary>
    /// <summary>What this screen remembered last time it was open (its tab, its pick). Screens are dropped when left; see <see cref="ScreenHost.Memory"/>.</summary>
    protected string? Remembered(string key) => Host.Memory.Get(ScreenId, key);

    /// <summary>Remembers a small choice (a tab, a pick) so it is still there when the screen is built again.</summary>
    protected void Remember(string key, string? value) => Host.Memory.Set(ScreenId, key, value);

    public virtual void OnHidden() { }

    public virtual void OnRevealed()
    {
    }

    /// <summary>
    /// Back brought this full screen into view again (31.2). The default shows it afresh, as it always did; a screen that must stay as the player
    /// left it (a conversation, after the shop it opened is closed) overrides this.
    /// </summary>
    public virtual void OnReturned() => OnShown(null);

    /// <summary>The Android back button. Return true when the screen handled it itself.</summary>
    public virtual bool OnBack() => false;

    protected T Place<T>(T view, double x, double y, double width = -1, double height = -1) where T : View
    {
        AbsoluteLayout.SetLayoutBounds(view, new Rect(x, y, width < 0 ? AbsoluteLayout.AutoSize : width, height < 0 ? AbsoluteLayout.AutoSize : height));
        Surface.Children.Add(view);
        return view;
    }

    protected static HorizontalStackLayout Row(double spacing, params View[] children)
    {
        var row = new HorizontalStackLayout { Spacing = spacing, VerticalOptions = LayoutOptions.Center };
        foreach (var child in children)
        {
            child.VerticalOptions = LayoutOptions.Center;
            row.Children.Add(child);
        }
        return row;
    }

    /// <summary>The × that closes a panel, or the ‹ that goes back a screen.</summary>
    protected Border CloseButton(string id, bool back = false) =>
        Ui.RoundButton(id, null, () => { if (IsPanel) Host.ClosePanel(); else Host.Back(); }, size: 38, glyph: back ? "‹" : "×");
}

/// <summary>Parchment with a 1.2-unit dot every 20 units (SPEC §3.6).</summary>
public sealed class ParchmentBackground : GraphicsView, IDrawable
{
    public ParchmentBackground()
    {
        Drawable = this;
        InputTransparent = true;
    }

    public void Draw(ICanvas canvas, RectF rect)
    {
        canvas.FillColor = Palette.Parchment;
        canvas.FillRectangle(rect);
        canvas.FillColor = Palette.ParchmentDot;
        for (float y = 10; y < rect.Height; y += 20)
            for (float x = 10; x < rect.Width; x += 20)
                canvas.FillEllipse(x - 1.2f, y - 1.2f, 2.4f, 2.4f);
    }
}

/// <summary>
/// The stack of screens and panels (SPEC §4.4). The farm stays alive underneath so its bitmap cache survives;
/// one full screen shows at a time; panels stack on top. Every change is reported to the UI probe.
/// </summary>
public sealed class ScreenHost : Grid
{
    public const string Farm = "farm", Title = "title";

    private readonly Dictionary<string, Func<GameScreen>> _factories = new(StringComparer.Ordinal);
    private readonly Dictionary<string, GameScreen> _instances = new(StringComparer.Ordinal);
    private readonly Grid _screenLayer = new() { SafeAreaEdges = SafeAreaEdges.None };
    private readonly Grid _panelLayer = new() { SafeAreaEdges = SafeAreaEdges.None, InputTransparent = true, CascadeInputTransparent = false };
    private readonly List<GameScreen> _panels = [];
    private readonly Stack<string> _history = new();

    /// <summary>
    /// Only the screen that is open, the panels on top of it and the screens on the back stack stay built (the farm always does); every
    /// other screen and panel is dropped as soon as it is left and built again next time, to keep memory down on 2 GB phones (Dec 2026:
    /// kept screens and panels were the .NET heap's main growth). What a screen should still show next time lives in <see cref="Memory"/>.
    /// </summary>
    private readonly Simblossom.Contracts.ScreenKeeper _keeper = new(keep: 0);

    /// <summary>The small choices screens remember while they are not built (their tab, their pick). Emptied for a new or loaded game.</summary>
    public Simblossom.Contracts.UiMemory Memory { get; } = new();

    private readonly CoachOverlay _coach;
    private readonly Border _toast;
    private readonly Label _toastLabel;
    private int _toastToken;

    public ScreenHost(GameServices game, AppSettings settings, FarmScreen farm, Simblossom.Audio.GameAudio? audio = null)
    {
        Game = game;
        Audio = audio;
        Settings = settings;
        FarmScreen = farm;
        SafeAreaEdges = SafeAreaEdges.None;
        BackgroundColor = Palette.Parchment;

        Children.Add(farm);
        Children.Add(_screenLayer);
        Children.Add(_panelLayer);
        _coach = new CoachOverlay(this);
        Children.Add(_coach);

        _toastLabel = Ui.Text("", 13, Fonts.NunitoBold, Palette.Page);
        _toastLabel.LineBreakMode = LineBreakMode.TailTruncation;
        _toastLabel.MaximumWidthRequest = 520;
        _toast = Ui.Pill("toast", new HorizontalStackLayout { Spacing = 8, VerticalOptions = LayoutOptions.Center, Children = { Ui.Text("✓", 14, Fonts.NunitoExtraBold, Palette.Sage), _toastLabel } }, dark: true, height: 36);
        _toast.HorizontalOptions = LayoutOptions.Center;
        _toast.VerticalOptions = LayoutOptions.End;
        _toast.Margin = new Thickness(0, 0, 0, 22);
        _toast.IsVisible = false;
        _toast.InputTransparent = true;
        Children.Add(_toast);
        // Held upright the screen is narrower than a toast: keep the words inside it.
        SizeChanged += (_, _) =>
        {
            _toastLabel.MaximumWidthRequest = Math.Clamp(Width - 90, 180, 520);
            ReportView(); // the phone turned: the probe's view size (and so every tap the checks make) follows it
        };

        farm.IsVisible = false;
        farm.NavigateHandles = Knows;
        farm.Navigate += target => Go(target);
        farm.ToastOverride = Toast;
        farm.ProbeExtra = () => UiProbe.Controls(_coach);

        game.SessionChanged += HookSession;
        Audio?.Tune(game.Tuner.Profile.Values);
        game.TuningChanged += () =>
        {
            Audio?.Tune(Game.Tuner.Profile.Values);
            farm.ApplyTuning();
        };
        settings.Changed += () => Dispatcher.Dispatch(RefreshCoach); // Tips switched on or off: the walkthrough shows or hides
#if SB_HOOKS
        Simblossom.App.Debugging.DebugSwitches.Changed += () =>
        {
            Simblossom.App.Debugging.DebugSwitches.ApplyTo(Game.Session);
            Simblossom.App.Screens.System.SettingsApplier.Apply(Settings, this);
        };
#endif
    }

    /// <summary>True when motion should be kept to a minimum: the player's Reduced effects setting, or the Debug "Animations off" switch.</summary>
    public bool Calm => Settings.ReducedEffects || Simblossom.App.Debugging.DebugSwitches.NoAnimations;

    /// <summary>How long to pause before a scene: none while the Debug "Animations off" switch is on.</summary>
    private static TimeSpan Pause(int ms) => TimeSpan.FromMilliseconds(Simblossom.App.Debugging.DebugSwitches.NoAnimations ? 0 : ms);

    private Simblossom.Engine.GameSession? _hooked;

    /// <summary>Listens to the running game for scenes that are ready to be shown.</summary>
    private void HookSession()
    {
        if (_hooked is not null) _hooked.EventRaised -= OnGameEvent;
        _hooked = Game.Session;
        if (_hooked is not null) _hooked.EventRaised += OnGameEvent;
        Memory.Clear(); // a new or loaded game: nothing carries over from the last one
        Simblossom.App.Debugging.DebugSwitches.ApplyTo(_hooked);
        Dispatcher.Dispatch(RefreshCoach);
    }

    private void OnGameEvent(Simblossom.Contracts.IGameEvent e)
    {
        if (e is Simblossom.Contracts.ScenePending) Dispatcher.DispatchDelayed(Pause(400), ShowPendingScene);
        if (e is Simblossom.Contracts.TutorialChanged changed) Dispatcher.Dispatch(() => OnTutorialChanged(changed.Step));
        PlaySoundFor(e);
    }

    /// <summary>Called when a scene has been read to the end: the next one waiting may start.</summary>
    /// <summary>Which music a screen has: the farm and its personal screens, the village, the market, the evening, the finale.</summary>
    public static Simblossom.Audio.MusicPlace PlaceFor(string screen) => screen switch
    {
        "map" or "store" or "counter" or "toolshop" or "resident" or "cafe" or "innrestore" or "inn" or "contract" or "deliver" => Simblossom.Audio.MusicPlace.Village,
        "marketstall" or "marketscene" or "marketresults" => Simblossom.Audio.MusicPlace.Market,
        "endofday" or "morning" => Simblossom.Audio.MusicPlace.Evening,
        "intro" => Simblossom.Audio.MusicPlace.IntroCity,
        "finale" or "ending" or "credits" => Simblossom.Audio.MusicPlace.Finale,
        _ => Simblossom.Audio.MusicPlace.Farm,
    };

    private static Simblossom.Audio.MusicSeason SeasonFor(Simblossom.Domain.Calendar.Season season) => season switch
    {
        Simblossom.Domain.Calendar.Season.Summer => Simblossom.Audio.MusicSeason.Summer,
        Simblossom.Domain.Calendar.Season.Autumn => Simblossom.Audio.MusicSeason.Autumn,
        Simblossom.Domain.Calendar.Season.Winter => Simblossom.Audio.MusicSeason.Winter,
        _ => Simblossom.Audio.MusicSeason.Spring,
    };

    private void UpdateAudio()
    {
        if (Audio is null) return;
        if (Game.Session is { } session) Audio.SetSeason(SeasonFor(session.State.Date.Season));
        // The intro chooses its own music page by page (the last page is the evening).
        long music = Debugging.Perf.Start();
        if (CurrentScreen != "intro") Audio.SetPlace(PlaceFor(_panels.Any(p => p.ScreenId == "endofday") ? "endofday" : CurrentScreen));
        Debugging.Perf.Add("audio: change of music", music);
        Audio.SetDialogue(_panels.Any(p => p.ScreenId == "scene") || CurrentScreen is "store" or "resident");
    }

    /// <summary>The catch chime by tier: three notes, a fourth from Rare, the six-note fanfare for the Legendary (which dips the music itself).</summary>
    private Simblossom.Audio.Sound CatchSound(Simblossom.Contracts.FishCaught caught) =>
        Game.Content.Fish.Find(caught.SpeciesId)?.Tier switch
        {
            Simblossom.Domain.Fishing.FishTier.Legendary => Simblossom.Audio.Sound.CatchLegendary,
            >= Simblossom.Domain.Fishing.FishTier.Rare => Simblossom.Audio.Sound.CatchRare,
            _ => Simblossom.Audio.Sound.CatchCommon,
        };

    private void PlaySoundFor(Simblossom.Contracts.IGameEvent e)
    {
        // The bobber settles when the cast lands.
        if (e is Simblossom.Contracts.CastStarted && Audio is not null) Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(600), () => Audio?.Play(Simblossom.Audio.Sound.BobberPlop));
        if (e is Simblossom.Contracts.CharmChanged { Improved: true }) Settings.Buzz(); // a small tick when the farm looks better, never when it looks worse
        if (Audio is null) return;
        // SB-30: the birdsong swells by 40 percent while the farmer sits and settles when they stand.
        if (e is Simblossom.Contracts.SatDown) Audio.SetSitting(true);
        else if (e is Simblossom.Contracts.StoodUp) Audio.SetSitting(false);
        // SB-26: chimes in the key of the music; the echo at half volume (Sound effects off: silence, the flower still bends).
        if (e is Simblossom.Contracts.ChimeTapped chime)
        {
            var rules = Game.Content.Bench.Chimes;
            Audio.PlayChime(chime.Index, rules.DuckGain, rules.DuckSeconds);
        }
        else if (e is Simblossom.Contracts.ChimeEcho echo)
        {
            var rules = Game.Content.Bench.Chimes;
            Audio.PlayChimeEcho(echo.Notes, rules.EchoVolume, rules.EchoStepMs);
        }
        var sound = e switch
        {
            Simblossom.Contracts.Cooked => Simblossom.Audio.Sound.Cooking,
            Simblossom.Contracts.RequestDelivered => Simblossom.Audio.Sound.SendDish,
            Simblossom.Contracts.StarsGained => Simblossom.Audio.Sound.StarEarned,
            Simblossom.Contracts.SprinklersRan => Simblossom.Audio.Sound.Sprinklers,
            Simblossom.Contracts.Planted => Simblossom.Audio.Sound.PlopIn,
            Simblossom.Contracts.PlotCleared or Simblossom.Contracts.Composted or Simblossom.Contracts.DebrisCleared or Simblossom.Contracts.ClutterCleared => Simblossom.Audio.Sound.DirtPuff,
            Simblossom.Contracts.Watered => Simblossom.Audio.Sound.Watering,
            Simblossom.Contracts.Harvested => Simblossom.Audio.Sound.HarvestPick,
            Simblossom.Contracts.DugUp => Simblossom.Audio.Sound.PlopOut,
            Simblossom.Contracts.Sold or Simblossom.Contracts.Bought or Simblossom.Contracts.SlipDelivered or Simblossom.Contracts.MarketOpened => Simblossom.Audio.Sound.Coins,
            Simblossom.Contracts.ErrorEvent => Simblossom.Audio.Sound.Error,
            Simblossom.Contracts.ToastEvent t when t.Text.Contains("Collected", StringComparison.Ordinal) && t.Text.Contains("egg", StringComparison.Ordinal) => Simblossom.Audio.Sound.HenCluck,
            Simblossom.Contracts.ToastEvent => Simblossom.Audio.Sound.Toast,
            Simblossom.Contracts.Arrived a when a.Target.Kind == Simblossom.Contracts.TargetId.Building => Simblossom.Audio.Sound.Door,
            Simblossom.Contracts.SatDown => Simblossom.Audio.Sound.SitDown,
            Simblossom.Contracts.StoodUp => Simblossom.Audio.Sound.StandUp,
            Simblossom.Contracts.VisitorArrived v => Simblossom.Audio.VisitorSounds.For(v.Id, Simblossom.Audio.VisitorSounds.Moment.Arrived),
            Simblossom.Contracts.VisitorReacted v => Simblossom.Audio.VisitorSounds.For(v.Id, Simblossom.Audio.VisitorSounds.Moment.Reacted),
            Simblossom.Contracts.VisitorLeft v => Simblossom.Audio.VisitorSounds.For(v.Id, Simblossom.Audio.VisitorSounds.Moment.Left),
            Simblossom.Contracts.Footstep => Simblossom.Audio.Sound.Footstep,
            Simblossom.Contracts.CastStarted => Simblossom.Audio.Sound.FishCast,
            Simblossom.Contracts.BiteStarted => Simblossom.Audio.Sound.FishBite,
            Simblossom.Contracts.FishSlipped => Simblossom.Audio.Sound.FishSlip,
            Simblossom.Contracts.FishCaught c => CatchSound(c),
            Simblossom.Contracts.LotBuilt or Simblossom.Contracts.BuildingFinished => Simblossom.Audio.Sound.PlopIn,
            _ => (Simblossom.Audio.Sound?)null,
        };
        if (sound is { } s) Audio.Play(s);
    }

    public void SceneFinished() => Dispatcher.DispatchDelayed(Pause(300), () =>
    {
        ShowPendingScene();
        MaybeShowTip(CurrentScreen); // the first farm tip waits for the arrival letter to be read
        RefreshCoach();              // and so does the walkthrough
    });

    private static readonly string[] Cheers = ["Nice!", "Well done!", "That's the way!", "Lovely.", "Just right."];
    private bool _coachPreviousWasAction;

    /// <summary>The walkthrough moved on: cheer if the player just did something, fly the camera if the new step asks, and redraw it.</summary>
    private void OnTutorialChanged(Simblossom.Contracts.TutorialStepInfo? step)
    {
        if (step is null && Game.IsPractice)
        {
            FinishPractice();
            return;
        }
        if (step is not null && _coachPreviousWasAction) Toast(Cheers[step.Number % Cheers.Length]);
        _coachPreviousWasAction = step is { IsInfo: false };
        if (step?.Camera is { } camera) FarmScreen.FlyTo(camera, step.Position);
        RefreshCoach();
    }

    /// <summary>
    /// The practice farm is over, finished or skipped. A new farm goes on to the intro storybook and then its real farm; a replay just
    /// goes back to the farm it came from.
    /// </summary>
    private void FinishPractice()
    {
        bool first = Game.PracticeIsFirstRun;
        Game.EndPractice();
        CloseAllPanels();
        _coachPreviousWasAction = false;
        if (first && Knows("intro")) Go("intro");
        else ShowFarm();
    }

    /// <summary>
    /// Shows the walkthrough step on the farm, when Tips are on (the practice farm always shows it: it is what the practice is for). It steps aside for story scenes, tip cards and any other
    /// panel (except the end-of-day panel, where it explains the Sleep button), and for every screen but the farm.
    /// </summary>
    /// <summary>A step shows only on the screens it names (a story scene, a tip card or any other screen makes it wait): see TutorialStepInfo.ShowsOn.</summary>
    public void RefreshCoach()
    {
        var step = Game.Session?.TutorialStep;
        bool farmClear = CurrentScreen == Farm && _panels.All(p => p.ScreenId == "endofday");
        string here = _panels.Count > 0 ? _panels[^1].ScreenId : CurrentScreen;
        bool enabled = step is not null && (Settings.Tips || Game.IsPractice);
        bool onItsScreen = enabled && step!.ShowsOn(here, farmClear);
        // Away from the step's screen the walkthrough does not vanish: a small pill stays at the bottom, and tapping it goes back to the step.
        bool awayPill = enabled && !onItsScreen && Game.IsPractice
            && CurrentScreen is not (Title or "newfarm" or "intro" or "deletefarm" or "") && _panels.Count == 0; // a panel over the screen (menu, scene, tip) has the player's attention
        _coach.Update(onItsScreen || awayPill ? step : null, onItsScreen);
    }

    /// <summary>The pill was tapped away from the step: go to the screen the step is about.</summary>
    public void ReturnToTutorial(string target)
    {
        if (target == Farm && CurrentScreen == Farm && _panels.Count == 0) Toast("Tap the plot, then Details, to carry on.");
        else Go(target);
    }

    /// <summary>Where a focus of the step is on screen (see GameScreen.FocusRect, and the farm screen own): the control of whatever is on top.</summary>
    public Rect? FocusRect(string focus)
    {
        GameScreen? top = _panels.Count > 0 ? _panels[^1] : CurrentScreen == Farm ? null : _instances.GetValueOrDefault(CurrentScreen);
        if (top is null) return FarmScreen.FocusRect(focus);
        return focus.StartsWith("hud:", StringComparison.Ordinal) ? top.FocusRect(focus[4..]) : null;
    }

    /// <summary>
    /// Shows the tutorial card for a place that just opened, once per farm, when tips are on and nothing more important is
    /// waiting (a story scene, the title screen, the intro, a market run). The card marks itself read when it shows.
    /// </summary>
    public void MaybeShowTip(string place)
    {
        var session = Game.Session;
        if (session is null || !Settings.Tips || !_factories.ContainsKey("tip")) return;
        if (CurrentScreen is Title or "newfarm" or "deletefarm" or "marketscene" or "intro" or "guide" or "") return;
        if (_panels.Any(p => p.ScreenId is "scene" or "tip")) return;
        if (session.PendingScene is not null || session.FinalePromptDue || session.EndingScreenDue) return;
        if (session.NextTip(place) is { } tip) Go($"tip:{tip.Id}");
    }

    /// <summary>Shows the next waiting scene, when the player is somewhere calm.</summary>
    public void ShowPendingScene()
    {
        var session = Game.Session;
        if (session is null) return;
        if (CurrentScreen is Title or "newfarm" or "morning" or "deletefarm" or "marketscene" or "intro" or "") return;
        if (_panels.Any(p => p.ScreenId == "scene")) return;
        if (!_factories.ContainsKey("scene")) return;

        if (session.PendingScene is { } id) Go($"scene:{id}");
        else if (session.FinalePromptDue && Knows("finale") && CurrentScreen != "finale") Go("finale"); // asks once by itself; the journal brings it back
        else if (session.EndingScreenDue && Knows("ending") && CurrentScreen != "ending") Go("ending");
    }

    /// <summary>Tells the story a place opened: a scene for it may start (the store, a resident, the farm…).</summary>
    private void PlaceOpened(string id, string argument)
    {
        if (id is "scene" or "tip") return;
        Game.Session?.Signal(id == Farm ? "screen.farm" : $"panel.{id}"); // the walkthrough may be waiting for a place to open (the satchel, the store, the farm again)
        string place = id == "resident" && argument.Length > 0 ? $"resident.{argument}" : id;
        Game.Session?.PlaceOpened(place);
        ShowPendingScene();
        MaybeShowTip(id);
    }

    public Simblossom.Audio.GameAudio? Audio { get; }

    public GameServices Game { get; }

    public AppSettings Settings { get; }

    public FarmScreen FarmScreen { get; }

    public string CurrentScreen { get; private set; } = "";

    public IReadOnlyList<GameScreen> Panels => _panels;

    /// <summary>The screens and panels that are built and held in memory right now (the farm is always built and not listed).</summary>
    public IReadOnlyCollection<string> BuiltScreens => _instances.Keys;

    public void Register(string id, Func<GameScreen> factory) => _factories[id] = factory;

    public bool Knows(string id) => id == Farm || _factories.ContainsKey(id);

    /// <summary>Every registered screen and panel id, sorted (the Debug menu's screen list).</summary>
    public IReadOnlyList<string> ScreenIds => [Farm, .. _factories.Keys.Order(StringComparer.Ordinal)];

    /// <summary>Opens a screen or a panel by id; "id:argument" passes an argument. Unknown ids say so in a toast.</summary>
    public void Go(string target)
    {
        Diagnostics.Crumb("go " + (target.Contains(':') ? target[..target.IndexOf(':')] : target));
        Diagnostics.Crumb($"go {(target.IndexOf(':') is > 0 and var c ? target[..c] : target)}");
        string id = target, argument = "";
        int colon = target.IndexOf(':');
        if (colon > 0)
        {
            id = target[..colon];
            argument = target[(colon + 1)..];
        }

        if (id == Farm)
        {
            ShowFarm();
            return;
        }
        if (Game.IsPractice && PracticeBlocked.Contains(id))
        {
            Toast("That is part of your real farm. Finish the practice first.");
            return;
        }
        // P20: the practice ends with Grandpa saying goodbye. The Good morning screen behind that message only gets in the way, and Start the day
        // would just go to the farm, so on the last step the day simply begins.
        if (id == "morning" && Game.IsPractice && Game.Session?.TutorialStep is { } goodbye && goodbye.Number == goodbye.Total)
        {
            ShowFarm();
            return;
        }
        if (!_factories.ContainsKey(id))
        {
            Toast("That part of the game opens in a later step.");
            return;
        }

        // P20 (owner play-test): leaving the farm for the village map puts the farmer at the road edge, and the map's token starts from the farm.
        // Going from the store or the market back to the map is not leaving the farm: the token stays where the player is.
        if (id == "map" && CurrentScreen == Farm && Game.Session is { } leaving)
        {
            leaving.Execute(new Simblossom.Contracts.LeaveFarm());
            _farmerLeft = true;
            if (argument.Length == 0) argument = "farm";
        }

        long opening = Debugging.Perf.Start();
        var screen = Instance(id);
        if (screen.IsPanel) OpenPanel(screen, argument);
        else ShowScreen(screen, argument);
        PlaceOpened(id, argument);
        Debugging.Perf.Add("open screen: " + id, opening);
    }

    /// <summary>The farmer was sent to the road edge when the map opened (see <see cref="Go"/>), so the camera follows them when the farm comes back.</summary>
    private bool _farmerLeft;

    /// <summary>The places of the real game that the practice farm does not have: tapping a way there says so. The kitchen, the village map, the store, its counter, the upgrades and the market are there to learn on.</summary>
    private static readonly HashSet<string> PracticeBlocked = new(StringComparer.Ordinal)
    {
        "resident", "space", "workshop", "build", "stand", "greenhouse", "cafe", "innrestore", "inn", "journal", "deliver", "contract", "finale", "ending", "wardrobe",
    };

    public void ShowFarm()
    {
        // A game saved in the forest, the quarry or the mine opens there, not on the farm (32.6).
        if (Game.Session?.CurrentSpace is { } inSpace)
        {
            CloseAllPanels();
            Go("space:" + inSpace.Id);
            return;
        }
        long opening = Debugging.Perf.Start();
        CloseAllPanels();
        if (_screenLayer.Children.Count > 0 && _screenLayer.Children[0] is GameScreen leaving) leaving.OnHidden(); // before the clear, or it never runs
        _screenLayer.Children.Clear();
        _history.Clear();
        FarmScreen.IsVisible = true;
        CurrentScreen = Farm;
        _instances.Remove(Title);   // the title screen is not wanted again until the player quits to it
        _keeper.Forget(Title);
        TrimScreens();
        if (_farmerLeft && Game.Session is { } session) FarmScreen.Canvas.JumpTo(new System.Numerics.Vector2(session.Farmer.X, session.Farmer.Y));
        _farmerLeft = false;
        FarmScreen.Canvas.Wake();
        Report();
        MemoryRelief.AfterScreensReleased(ReleasedScreens);
        PlaceOpened(Farm, "");
        Debugging.Perf.Add("open screen: farm", opening);
    }

    private void ShowScreen(GameScreen screen, string argument)
    {
        Audio?.StopSpeaking(); // whoever was talking on the screen we are leaving falls silent
        CloseAllPanels();
        if (CurrentScreen.Length > 0 && CurrentScreen != screen.ScreenId) _history.Push(CurrentScreen);
        if (_screenLayer.Children.Count > 0 && _screenLayer.Children[0] is GameScreen previous && previous != screen) previous.OnHidden();
        _screenLayer.Children.Clear();
        _screenLayer.Children.Add(screen);
        FarmScreen.IsVisible = false; // kept alive, not drawn
        CurrentScreen = screen.ScreenId;
        _keeper.Used(screen.ScreenId);
        TrimScreens();
        screen.OnShown(argument.Length == 0 ? null : argument);
        FadeIn(screen);
        Report();
    }

    private void OpenPanel(GameScreen panel, string argument)
    {
        if (_panels.Contains(panel)) _panels.Remove(panel);
        else _panelLayer.Children.Add(panel);
        _panels.Add(panel);
        if (panel.ScreenId != "scene") Audio?.Play(Simblossom.Audio.Sound.PanelOpen);
        panel.OnShown(argument.Length == 0 ? null : argument);
        FadeIn(panel);
        Report();
    }

    /// <summary>Closes the top panel.</summary>
    public void ClosePanel()
    {
        if (_panels.Count == 0) return;
        var top = _panels[^1];
        if (top.ScreenId == "scene") Audio?.StopSpeaking();
        else Audio?.Play(Simblossom.Audio.Sound.PanelClose);
        _panels.RemoveAt(_panels.Count - 1);
        _panelLayer.Children.Remove(top);
        Release(top);
        if (CurrentScreen == Farm) { FarmScreen.Canvas.Wake(); FarmScreen.OnPanelClosed(); }
        if (CurrentScreen == Farm && _panels.Count == 0) MemoryRelief.AfterScreensReleased(ReleasedScreens);
        // Whatever is in front now may have changed underneath it: a panel below, else the full screen.
        if (_panels.Count > 0) _panels[^1].OnRevealed();
        else if (_screenLayer.Children.Count > 0 && _screenLayer.Children[0] is GameScreen screen) screen.OnRevealed();
        Report();
    }

    public void CloseAllPanels()
    {
        if (_panels.Count > 0) Audio?.StopSpeaking();
        var closing = _panels.ToArray();
        _panels.Clear();
        _panelLayer.Children.Clear();
        foreach (var panel in closing) Release(panel);
    }

    /// <summary>
    /// Back: closes the top panel, else goes back a screen, else on the farm asks to save and quit.
    /// Returns false when there is nothing to go back to (the title screen): Android then leaves the app.
    /// </summary>
    public bool Back()
    {
        if (_panels.Count > 0)
        {
            if (!_panels[^1].OnBack()) ClosePanel();
            return true;
        }
        if (CurrentScreen == Farm)
        {
            if (FarmScreen.TryReelIn()) return true; // SB-10: back reels in a line that has no fish on it
            Go("quit");
            return true;
        }
        if (CurrentScreen == Title || CurrentScreen.Length == 0) return false;
        if (_screenLayer.Children.Count > 0 && _screenLayer.Children[0] is GameScreen current && current.OnBack()) return true;

        Audio?.StopSpeaking();
        string previous = _history.Count > 0 ? _history.Pop() : Farm;
        if (previous == Farm) ShowFarm();
        else
        {
            if (_screenLayer.Children.Count > 0 && _screenLayer.Children[0] is GameScreen leaving) leaving.OnHidden();
            var screen = Instance(previous);
            _screenLayer.Children.Clear();
            _screenLayer.Children.Add(screen);
            CurrentScreen = previous;
            _keeper.Used(previous);
            TrimScreens(); // the screen just left is no longer wanted
            screen.OnReturned();
            Report();
        }
        return true;
    }

    /// <summary>True when the screen is somewhere behind this one in the Back history.</summary>
    public bool CameFrom(string screen) => _history.Contains(screen);

    /// <summary>Opens a screen as the new bottom of the Back history (Back from it goes to the farm), for a screen that is a place of its own.</summary>
    public void GoFresh(string target)
    {
        Go(target);
        _history.Clear();
    }

    /// <summary>Forgets cached screens so they are rebuilt (after Large text or Strong outlines change).</summary>
    public void RebuildScreens()
    {
        _instances.Clear();
        _keeper.Clear();
    }

    /// <summary>How many screens and panels have been dropped since the app started (the <c>heapstats</c> probe line).</summary>
    public int ReleasedScreens { get; private set; }

    /// <summary>
    /// Drops a screen or panel that has just been closed or left: it stops listening, its Android views are let go, and it is built
    /// again (fresh) the next time it opens. A panel that is still open, or a screen still showing or on the back stack, is never dropped.
    /// </summary>
    private void Release(GameScreen gone)
    {
        if (_panels.Contains(gone) || (_screenLayer.Children.Count > 0 && _screenLayer.Children[0] == gone)) return;
        string? id = null;
        foreach (var (key, built) in _instances)
        {
            if (built == gone) { id = key; break; }
        }
        if (id is null || id == CurrentScreen || _history.Contains(id)) return;
        _instances.Remove(id);
        _keeper.Forget(id);
        gone.OnHidden();
        try
        {
            gone.DisconnectHandlers();
        }
        catch (Exception e)
        {
            Diagnostics.Warn($"Releasing screen '{id}': {e.Message}");
        }
        ReleasedScreens++;
    }

    /// <summary>A short message in a dark pill: at the bottom, or (the character creator, as designed) near the top so it never covers the buttons along the bottom.</summary>
    public void Toast(string text) => Toast(text, atTop: false);

    public void Toast(string text, bool atTop)
    {
        UiProbe.Toast(text);
        _toastLabel.Text = text;
        _toast.VerticalOptions = atTop ? LayoutOptions.Start : LayoutOptions.End;
        _toast.Margin = atTop ? new Thickness(0, 66, 0, 0) : new Thickness(0, 0, 0, 22);
        _toast.IsVisible = true;
        int token = ++_toastToken;
        Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(Game.Content.Rules.Presentation.ToastMs), () =>
        {
            if (token == _toastToken) _toast.IsVisible = false;
        });
    }

    /// <summary>Drops the built screens the keeper no longer wants (every screen that is not open or on the back stack). Panels go when they close.</summary>
    private void TrimScreens()
    {
        foreach (string id in _keeper.Evictable(CurrentScreen, _history))
        {
            if (_instances.TryGetValue(id, out var gone)) Release(gone);
            _keeper.Forget(id);
        }
    }

    private GameScreen Instance(string id)
    {
        if (!_instances.TryGetValue(id, out var screen))
        {
            screen = _factories[id]();
            _instances[id] = screen;
        }
        return screen;
    }

    private void FadeIn(View view)
    {
        if (Calm) return;
        view.Opacity = 0;
        _ = view.FadeToAsync(1, 150);
    }

    private bool? _portraitAllowed;

    /// <summary>Debug only (the emulator checks are written for landscape): keeps the app landscape even where it could turn upright.</summary>
    public bool ForceLandscape
    {
        get => _forceLandscape;
        set
        {
            _forceLandscape = value;
            _portraitAllowed = null;
            UpdateOrientation();
        }
    }

    private bool _forceLandscape;

    /// <summary>
    /// The phone follows how it is held on the front-end screens and is landscape everywhere else (<see cref="OrientationPolicy"/>).
    /// When a farm opens while the phone is upright, the screen turns to landscape and a toast says to turn the phone.
    /// </summary>
    private void UpdateOrientation()
    {
        bool allow = !_forceLandscape && OrientationPolicy.AllowsPortrait(CurrentScreen, _panels.Select(p => p.ScreenId), Game.Session is not null);
        if (_portraitAllowed == allow) return;
        bool wasAllowed = _portraitAllowed == true;
        _portraitAllowed = allow;
        UiProbe.Note($"orientation portraitAllowed={allow}");
        DeviceOrientation.Allow(allow);

        if (wasAllowed && !allow && OrientationPolicy.IsPortrait((float)Width, (float)Height))
            Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(700), () => Toast("The game is played sideways: turn your phone to landscape."));
    }

    /// <summary>
    /// Tells the UI probe the size of the view in device pixels (the units of the probe's controls), so the checks can tell upright from
    /// landscape, tap inside the screen and see that every control is inside it.
    /// </summary>
    public void ReportView()
    {
        double density = DeviceDisplay.MainDisplayInfo.Density;
        UiProbe.Note($"view w={Math.Round(Width * density)} h={Math.Round(Height * density)} portrait={OrientationPolicy.IsPortrait((float)Width, (float)Height)}");
    }

    /// <summary>Tells the UI probe what is on screen, once the layout has settled.</summary>
    public void Report()
    {
        UpdateOrientation();
        UpdateAudio();
        RefreshCoach();
        Debugging.Perf.Where(_panels.Count > 0 ? _panels[^1].ScreenId : CurrentScreen);
        Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(350), () =>
        {
            // Debug builds only: named in the report so it is not mistaken for the game's own cost.
            long probing = Debugging.Perf.Start();
            Describe();
            Debugging.Perf.Add("debug only: describing the screen for UI checks", probing);
        });

        void Describe()
        {
            ReportView();
            string[] panels = _panels.Select(p => p.ScreenId).ToArray();
            if (CurrentScreen == Farm && panels.Length == 0)
            {
                FarmScreen.ReportProbe();
                return;
            }
            UiProbe.Screen(CurrentScreen, panels);
            UiProbe.Controls(_panels.Count > 0 ? _panels[^1] : _screenLayer);
            UiProbe.Controls(_coach);
        }
    }
}
