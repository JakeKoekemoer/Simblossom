using Microsoft.Maui.Controls.Shapes;
using Simblossom.App.Controls;
using Simblossom.Contracts;

namespace Simblossom.App.Shell;

/// <summary>
/// The guided walkthrough on screen: one message card (in the middle for the big first lessons, at the top otherwise), a
/// pulsing ring around whatever the player is asked to use, and Next / Skip step / Skip tutorial buttons. The card can be minimised to a
/// small pill (and the grey veil goes with it); it stays minimised from step to step until the player opens it again. It never blocks the
/// game: touches go straight through to the farm except on its own buttons. It decides nothing; the game says which step this is.
/// </summary>
public sealed class CoachOverlay : Grid
{
    private readonly ScreenHost _host;
    private readonly SpotlightDrawable _spotlightShape = new();
    private readonly GraphicsView _spotlight;
    private readonly AbsoluteLayout _ringLayer = new() { InputTransparent = true, SafeAreaEdges = SafeAreaEdges.None };
    private readonly Border _ringOuter, _ringInner, _ring2Outer, _ring2Inner;
    private readonly Border _card;
    private readonly Label _stepLabel, _title, _text, _expandLabel, _speakerName, _reply;
    private readonly Border _portrait, _replyPortrait;
    private readonly Grid _replyRow;
    private string? _portraitKey;
    private readonly HorizontalStackLayout _gesture;
    private readonly Border _dot;
    private readonly UiButton _next, _skip, _skipStep;
    private readonly Border _expand;
    private readonly IDispatcherTimer _timer;
    private TutorialStepInfo? _step;
    private bool _pulsing, _dotMoving;

    /// <summary>The player minimised the card. It stays minimised from step to step (the pill follows the steps) until they open it again.</summary>
    private bool _collapsed;
    private string? _lastStepId;

    /// <summary>Where the card sits now (top, bottom, right, bottomright or centre), and the step and lit control it was last placed for (P20).</summary>
    private string _position = "top";
    private string? _placementKey;

    /// <summary>A step on a shop or village screen starts minimised by itself (see TutorialStepDef.Minimise); back on the farm the card opens again.</summary>
    private bool _autoMinimised;

    /// <summary>The step is not for the screen the player is on (they walked away from it): only the pill shows, at the bottom, and tapping it takes them back.</summary>
    private bool _away;

    private bool Minimised => _collapsed || _autoMinimised;

    /// <summary>Skip tutorial ends everything, so the first tap only arms it (the button says so) and a second tap within a few seconds does it.</summary>
    private bool _skipArmed;
    private int _skipToken;

    public CoachOverlay(ScreenHost host)
    {
        _host = host;
        SafeAreaEdges = SafeAreaEdges.None;
        InputTransparent = true;
        CascadeInputTransparent = false;
        IsVisible = false;

        // The spotlight: a light grey veil over everything except the thing to use, drawn under the ring and the message card.
        // It only draws; touches go straight through it to the farm and the buttons.
        _spotlight = new GraphicsView
        {
            Drawable = _spotlightShape, InputTransparent = true, IsVisible = false, AutomationId = "tutorial.spotlight",
        };
        Children.Add(_spotlight);

        // The ring: a dark outline under a gold one, so it still shows on grass, sand and parchment alike. Slimmer than before: the
        // veil now does most of the pointing, and a heavy black ring made the lit area look like a hole in the picture.
        _ringOuter = MakeRing(Palette.DarkInk, 6, "tutorial.ring");
        _ringInner = MakeRing(Palette.Butter, 3, "tutorial.ring.inner");
        _ringLayer.Children.Add(_ringOuter);
        _ringLayer.Children.Add(_ringInner);
        // A second ring for a step that points at two things (the ripe plot and the green button).
        _ring2Outer = MakeRing(Palette.DarkInk, 6, "tutorial.ring.2");
        _ring2Inner = MakeRing(Palette.Butter, 3, "tutorial.ring.2.inner");
        _ringLayer.Children.Add(_ring2Outer);
        _ringLayer.Children.Add(_ring2Inner);
        Children.Add(_ringLayer);

        _stepLabel = Ui.Text("", 10.5, Fonts.NunitoExtraBold, Palette.SageDeep);
        _stepLabel.AutomationId = "tutorial.step";
        _stepLabel.VerticalOptions = LayoutOptions.Center;
        _title = Ui.Heading("", 17);
        _title.AutomationId = "tutorial.title";
        _text = Ui.Text("", 13.5, Fonts.NunitoSemiBold);
        _text.AutomationId = "tutorial.text";

        // P19 (OWN G29 to G33): the walkthrough is a conversation. Who is speaking has a small portrait and a name beside the step label;
        // the child's short answer, when a step has one, sits under the text with the child's own portrait.
        _speakerName = Ui.Text("", 13, Fonts.NunitoExtraBold, Palette.DarkInk);
        _speakerName.AutomationId = "tutorial.speaker";
        _portrait = MakePortraitFrame(40, "tutorial.portrait");
        _replyPortrait = MakePortraitFrame(30, "tutorial.reply.portrait");
        _reply = Ui.Text("", 13, Fonts.NunitoSemiBold);
        _reply.AutomationId = "tutorial.reply";
        _reply.FontAttributes = FontAttributes.Italic;
        _reply.VerticalOptions = LayoutOptions.Center;
        _replyRow = new Grid { ColumnSpacing = 8, IsVisible = false, Margin = new Thickness(0, 2, 0, 0) };
        _replyRow.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
        _replyRow.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        _replyRow.Add(_replyPortrait, 0);
        _replyRow.Add(_reply, 1);
        foreach (var label in new[] { _stepLabel, _title, _text, _speakerName, _reply }) label.InputTransparent = true;

        // A finger that slides left and right: the picture for "drag to look around".
        _dot = new Border
        {
            WidthRequest = 26, HeightRequest = 26, BackgroundColor = Palette.Page, Stroke = new SolidColorBrush(Palette.DarkInk), StrokeThickness = 2.5,
            StrokeShape = new Ellipse(), InputTransparent = true, AutomationId = "tutorial.finger",
        };
        _gesture = new HorizontalStackLayout
        {
            Spacing = 10, HorizontalOptions = LayoutOptions.Center, InputTransparent = true,
            Children =
            {
                Arrows("‹ ‹ ‹"), _dot, Arrows("› › ›"),
            },
        };

        _next = Ui.Button("tutorial.next", "Next ›", OnNext, ButtonKind.Main, fontSize: 13);
        _next.MinimumHeightRequest = 36;
        _skipStep = Ui.Button("tutorial.skipstep", "Skip step", OnSkipStep, ButtonKind.Option, fontSize: 12);
        _skipStep.MinimumHeightRequest = 34;
        _skip = Ui.Button("tutorial.skip", "Skip tutorial", OnSkip, ButtonKind.Option, fontSize: 12);
        _skip.MinimumHeightRequest = 34;
        var buttons = new Grid { ColumnSpacing = 8, Margin = new Thickness(0, 2, 0, 0) };
        buttons.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
        buttons.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        buttons.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
        buttons.Add(_skip, 0);
        buttons.Add(_skipStep, 2);   // an information step has Next instead
        buttons.Add(_next, 2);

        // The step label and the minimise button share the top row.
        var collapse = Ui.RoundButton("tutorial.collapse", null, () => SetCollapsed(true), size: 28, glyph: "\u2013");
        SemanticProperties.SetDescription(collapse, "Minimise the tutorial");
        var header = new Grid { ColumnSpacing = 8 };
        header.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
        header.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        header.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
        header.Add(_portrait, 0);
        header.Add(new VerticalStackLayout { Spacing = 0, VerticalOptions = LayoutOptions.Center, InputTransparent = true, CascadeInputTransparent = true, Children = { _speakerName, _stepLabel } }, 1);
        header.Add(collapse, 2);

        var content = new VerticalStackLayout { Spacing = 3, Children = { header, _title, _text, _replyRow, _gesture, buttons } };
        _card = Ui.Panel("tutorial.card", content, radius: 18, padding: new Thickness(14, 8));
        _card.WidthRequest = 300;
        _card.HorizontalOptions = LayoutOptions.Center;
        // Nothing on the card takes a touch except its buttons, so a drag that starts on the card still moves the farm.
        Children.Add(_card);

        // The minimised card: a pill with the step, in the same place. Tapping it opens the card again.
        _expandLabel = Ui.Text("", 12, Fonts.NunitoExtraBold, Palette.SageDeep);
        _expandLabel.InputTransparent = true;
        _expandLabel.LineBreakMode = LineBreakMode.TailTruncation;
        _expandLabel.MaximumWidthRequest = 260;
        _expand = Ui.Pill("tutorial.expand", _expandLabel, height: 34);
        _expand.IsVisible = false;
        _expand.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(OnPillTapped) });
        Children.Add(_expand);

        // SB-3: while the farmer walks to what was just tapped, the card shrinks to three dots in the same place.
        var dots = Ui.Text("• • •", 20, Fonts.NunitoExtraBold, Palette.SageDeep);
        dots.InputTransparent = true;
        _waiting = Ui.Pill("tutorial.waiting", dots, height: 40);
        _waiting.IsVisible = false;
        _waiting.InputTransparent = true;
        SemanticProperties.SetDescription(_waiting, "Walking there. The next step appears when you arrive.");
        Children.Add(_waiting);

        _timer = Dispatcher.CreateTimer();
        _timer.Interval = TimeSpan.FromMilliseconds(200);
        _timer.Tick += (_, _) =>
        {
            UpdatePrompt();
            PlaceRing();
        };
    }

    private readonly Border _waiting;

    private const string GrandpaName = "Grandpa";

    /// <summary>A small rounded window for a portrait; its content is set by <see cref="ShowSpeaker"/>.</summary>
    private static Border MakePortraitFrame(double size, string id) => new()
    {
        WidthRequest = size, HeightRequest = size, Padding = 0, InputTransparent = true, AutomationId = id, IsVisible = false,
        StrokeShape = new RoundRectangle { CornerRadius = 12 }, Stroke = new SolidColorBrush(Palette.PanelBorder), StrokeThickness = 1.5,
    };

    private static string SpokenBy(TutorialStepInfo step) => step.Speaker switch
    {
        "grandpa" => $"{GrandpaName} says: ",
        "child" => $"{step.ChildName} says: ",
        _ => "",
    };

    /// <summary>The speaker row: Grandpa's portrait and name, the child's own, or none for the narration (shown in italics); and the child's reply under the text.</summary>
    private void ShowSpeaker(TutorialStepInfo step)
    {
        bool narration = step.Speaker == "narration";
        var look = _host.Game.Session?.State.Player.Look;
        _speakerName.Text = step.Speaker switch { "grandpa" => GrandpaName.ToUpperInvariant(), "child" => step.ChildName.ToUpperInvariant(), _ => "" };
        _speakerName.IsVisible = !narration;
        _text.FontAttributes = narration ? FontAttributes.Italic : FontAttributes.None;
        _portrait.IsVisible = !narration && look is not null;
        _reply.Text = step.Reply is null ? "" : $"\u201c{step.Reply}\u201d";
        _replyRow.IsVisible = step.Reply is not null && look is not null;
        if (look is null) return;

        // The portraits are rebuilt only when the speaker or the look changes (the look can be edited on New farm before the practice starts).
        var child = DollLayers.For(look, withShadow: false).Where(k => !k.StartsWith("farmer/item_", StringComparison.Ordinal)).ToArray();
        var grandpa = DollLayers.Grandpa(look.Skin, withShadow: false, withStick: false).ToArray();
        string key = string.Concat(step.Speaker, "|", string.Join(",", child));
        if (key == _portraitKey) return;
        _portraitKey = key;
        _portrait.Content = new DollThumb(step.Speaker == "grandpa" ? grandpa : child, 54, 56, 0.72f, 40, 40);
        _replyPortrait.Content = new DollThumb(child, 54, 56, 0.54f, 30, 30);
        _replyPortrait.IsVisible = true;
    }

    /// <summary>The card is never wider than about a third of the screen (at least 220), so on a narrow phone it still leaves the controls of the store, the counter and the market usable.</summary>
    private double CardWidth(double wanted) => Width > 0 ? Math.Min(wanted, Math.Max(220, Width * 0.38)) : wanted;

    /// <summary>How far a card at the bottom sits above the edge: clear of the tool dock on the farm, close to the edge on the village screens (their controls need the room).</summary>
    private double BottomMargin => _host.CurrentScreen == ScreenHost.Farm ? 74 : 14;

    /// <summary>
    /// The card; or the pill when the player minimised it; or three dots in its place while the farmer is on the way to what the step
    /// asked for (see <see cref="TutorialStepInfo.PromptMinimised"/>).
    /// </summary>
    private void UpdatePrompt()
    {
        bool walking = IsVisible && _step?.PromptMinimised(_host.Game.Session?.IsWalking == true) == true;
        bool pill = Minimised || _away;
        _card.IsVisible = !pill && !walking;
        _waiting.IsVisible = !pill && walking;
        _expand.IsVisible = IsVisible && pill;
    }

    private void SetCollapsed(bool collapsed)
    {
        _collapsed = collapsed;
        if (!collapsed) _autoMinimised = false;
        UpdatePrompt();
        PlaceRing();   // the veil goes with the card
        _host.Report();
    }

    /// <summary>The pill says which step this is, and nudges once when it changes so a player who has it minimised sees the walkthrough move on.</summary>
    private void UpdatePill(TutorialStepInfo step, bool changed)
    {
        _expandLabel.Text = _away ? $"\u25b8 Back to the tutorial: {step.Title}" : $"\u25b8 {step.Number}/{step.Total} \u00b7 {step.Title}";
        SemanticProperties.SetDescription(_expand, _away
            ? $"Go back to the tutorial. Step {step.Number} of {step.Total}: {step.Title}."
            : $"Open the tutorial. Step {step.Number} of {step.Total}: {step.Title}.");
        if (!changed || !Minimised || _host.Settings.ReducedEffects) return;
        this.AbortAnimation("coach-nudge");
        var nudge = new Animation();
        nudge.Add(0, 0.5, new Animation(v => _expand.Scale = v, 1.0, 1.14, Easing.SinOut));
        nudge.Add(0.5, 1, new Animation(v => _expand.Scale = v, 1.14, 1.0, Easing.SinIn));
        nudge.Commit(this, "coach-nudge", 16, 520);
    }

    /// <summary>Puts the card (and the three dots and the pill that stand in for it) at one of its places.</summary>
    private void ApplyPosition(string position)
    {
        _position = position;
        _card.VerticalOptions = position switch { "centre" => LayoutOptions.Center, "bottom" or "bottomright" => LayoutOptions.End, _ => LayoutOptions.Start };
        _card.HorizontalOptions = position switch { "centre" => LayoutOptions.Center, "right" or "bottomright" => LayoutOptions.End, _ => LayoutOptions.Start };
        _card.WidthRequest = CardWidth(position == "centre" ? 340 : 300);
        _card.Margin = position switch
        {
            "bottom" => new Thickness(24, 0, 0, BottomMargin),
            "bottomright" => new Thickness(0, 0, 24, BottomMargin),
            "right" => new Thickness(0, 96, 24, 0),
            "top" => new Thickness(24, 96, 0, 0),
            _ => new Thickness(0),
        };

        // The three dots sit where the card does. The pill sits there too, except for a centred card: a pill in the middle would cover the farm.
        _waiting.VerticalOptions = _card.VerticalOptions;
        _waiting.HorizontalOptions = _card.HorizontalOptions;
        _waiting.Margin = _card.Margin;
        bool centred = position == "centre";
        _expand.VerticalOptions = centred ? LayoutOptions.Start : _card.VerticalOptions;
        _expand.HorizontalOptions = centred ? LayoutOptions.Start : _card.HorizontalOptions;
        _expand.Margin = centred ? new Thickness(24, 96, 0, 0) : _card.Margin;
    }

    /// <summary>
    /// P20: the card never covers the control to press. For a step that points at controls on screen (not at a world target, whose camera fly-to
    /// is set up for the author's side) the card goes to the free place nearest the author's choice. It is decided again only when the step, the
    /// lit control, the card's height or the screen size changes, so it never jumps about.
    /// </summary>
    private void AutoPlace(TutorialStepInfo step, string litFocus, IReadOnlyList<Rect> lit)
    {
        if (step.Position == "centre" || step.Foci.Any(f => f.StartsWith("world:", StringComparison.Ordinal))) return;
        float cardWidth = (float)CardWidth(300);
        float cardHeight = _card.Height > 0 ? (float)_card.Height : 190f;
        string key = $"{step.Id}|{litFocus}|{(int)(cardHeight / 24)}|{(int)Width}x{(int)Height}";
        if (key == _placementKey) return;
        _placementKey = key;
        var spot = Simblossom.Rendering.CardPlacement.Choose(
            lit.Select(r => new RectF((float)r.X, (float)r.Y, (float)r.Width, (float)r.Height)).ToList(),
            cardWidth, cardHeight, (float)Width, (float)Height, 24f, 96f, (float)BottomMargin, step.Position);
        if (spot.Position != _position) ApplyPosition(spot.Position);
    }

    /// <summary>Nothing is lit (the control is not on screen yet): the card goes back to the author's place.</summary>
    private void RevertPlacement(TutorialStepInfo step)
    {
        _placementKey = null;
        if (_position != step.Position) ApplyPosition(step.Position);
    }

    /// <summary>
    /// Shows this step, or hides the overlay when there is none. <paramref name="here"/> is false when the player is on a screen the step is
    /// not about: then only the pill shows, at the bottom, and tapping it takes them back to the step.
    /// </summary>
    public void Update(TutorialStepInfo? step, bool here = true)
    {
        _step = step;
        _away = step is not null && !here;
        if (step is null)
        {
            IsVisible = false;
            _waiting.IsVisible = false;
            _expand.IsVisible = false;
            _collapsed = false;   // a replay starts with the card open
            _autoMinimised = false;
            _lastStepId = null;
            _timer.Stop();
            StopAnimations();
            return;
        }

        bool changed = step.Id != _lastStepId;
        _lastStepId = step.Id;
        if (changed) DisarmSkip();
        if (changed && step.Minimise) _autoMinimised = true;                          // the first step on a shop screen: out of the way of the shop
        if (changed && step.Screens.Contains("farm")) _autoMinimised = false;         // back on the farm the card opens again

        _stepLabel.Text = $"STEP {step.Number} OF {step.Total}";
        _title.Text = step.Title;
        _text.Text = step.Text;
        ShowSpeaker(step);
        _gesture.IsVisible = step.Id == "pan";
        _next.IsVisible = step.IsInfo;
        _skipStep.IsVisible = !step.IsInfo;
        _next.Text = step.Button ?? (step.Number == step.Total ? "Finish" : "Next ›");
        _skip.IsVisible = step.Number < step.Total;
        SemanticProperties.SetDescription(_card, $"Step {step.Number} of {step.Total}. {step.Title}. {SpokenBy(step)}{step.Text}{(step.Reply is null ? "" : $" {step.ChildName} replies: {step.Reply}")}");

        // The big first lessons sit in the middle. Everything else sits at the left, so the thing it points at can be shown on the right.
        // A screen whose controls are on the left asks for "right" or "bottomright" instead. P20: and PlaceRing moves the card to the free side
        // when it would otherwise sit over the control to press (see AutoPlace).
        _placementKey = null;
        ApplyPosition(step.Position);
        if (_away)
        {
            // Away from the step's screen the pill is a fixed item at the bottom middle, where no screen keeps a control.
            _expand.VerticalOptions = LayoutOptions.End;
            _expand.HorizontalOptions = LayoutOptions.Center;
            _expand.Margin = new Thickness(0, 0, 0, 8);
        }
        UpdatePill(step, changed);

        IsVisible = true;
        _host.FarmScreen.HideHint();
        UpdatePrompt();
        PlaceRing();
        if (!_timer.IsRunning) _timer.Start();
        if (step.Id == "pan") StartDot();
        else StopDot();
    }

    /// <summary>The pill: opens the card, or (when the player has left the step behind) takes them back to the screen it is about.</summary>
    private void OnPillTapped()
    {
        if (_away && _step is { } step)
        {
            _collapsed = false;
            _autoMinimised = false;
            _host.ReturnToTutorial(step.ReturnTarget);
            return;
        }
        SetCollapsed(false);
    }

    private void OnNext() => _host.Game.Session?.Execute(new TutorialNext());

    private void OnSkipStep() => _host.Game.Session?.Execute(new TutorialSkipStep());

    private void OnSkip()
    {
        if (!_skipArmed)
        {
            _skipArmed = true;
            _skip.Text = "Tap again to skip all";
            int token = ++_skipToken;
            Dispatcher.DispatchDelayed(TimeSpan.FromSeconds(4), () =>
            {
                if (token == _skipToken) DisarmSkip();
            });
            return;
        }
        DisarmSkip();
        _host.Game.Session?.Execute(new TutorialSkip());
        _host.Toast("Skipped. You can replay it any time from the Field guide.");
    }

    private void DisarmSkip()
    {
        _skipArmed = false;
        _skipToken++;
        _skip.Text = "Skip tutorial";
    }

    /// <summary>Puts the ring round the thing the step points at; hides it when that is not on screen.</summary>
    private void PlaceRing()
    {
        if (_step is not { } step || step.Foci.Count == 0 || !IsVisible || _away)
        {
            HideRing();
            return;
        }

        // One highlight at a time: the last of the things the step points at that is on screen right now. The green button is only there once a plot
        // is chosen, the Go button once a building is tapped, so the ring moves from the one to the next as the player goes. The one exception
        // (P20) is a step with lightAll, the fishing step: the bar with the green zone and the Hold button are used together, so both are lit.
        var rects = new List<Rect>();
        string litFocus = "";
        foreach (string focus in step.Foci)
        {
            if (_host.FocusRect(focus) is { } r && r.Width >= 2 && r.Height >= 2 && r.Right >= 0 && r.Bottom >= 0 && r.X <= Width && r.Y <= Height)
            {
                if (step.LightAll) rects.Add(r);
                else rects = [r];
                litFocus = step.LightAll ? litFocus + "+" + focus : focus;
            }
        }
        if (rects.Count == 0)
        {
            RevertPlacement(step);
            HideRing();
            return;
        }
        AutoPlace(step, litFocus, rects);

        if (Minimised)
        {
            // A minimised tutorial keeps the ring but not the grey veil: the player has chosen to look at the game as it is.
            _spotlight.IsVisible = false;
            _spotlightShape.Layers = [];
            _spotlightShape.Targets = [];
        }
        else
        {
            ShowSpotlight(rects.Select(r => new RectF((float)r.X, (float)r.Y, (float)r.Width, (float)r.Height)).ToList());
        }
        var pairs = new[] { (_ringOuter, _ringInner), (_ring2Outer, _ring2Inner) };
        for (int i = 0; i < pairs.Length; i++)
        {
            bool on = i < rects.Count;
            var (outer, inner) = pairs[i];
            outer.IsVisible = inner.IsVisible = on;
            if (!on) continue;
            var r = rects[i];
            var padded = new Rect(r.X - 7, r.Y - 7, r.Width + 14, r.Height + 14);
            foreach (var ring in new[] { outer, inner })
            {
                AbsoluteLayout.SetLayoutBounds(ring, padded);
                ring.StrokeShape = new RoundRectangle { CornerRadius = Simblossom.Rendering.Spotlight.CornerRadius(new RectF(0, 0, (float)padded.Width, (float)padded.Height)) };
            }
        }
        StartPulse();
    }

    private void HideRing()
    {
        foreach (var ring in new[] { _ringOuter, _ringInner, _ring2Outer, _ring2Inner }) ring.IsVisible = false;
        _spotlight.IsVisible = false;
        _spotlightShape.Layers = [];
        _spotlightShape.Targets = [];
        StopPulse();
    }

    /// <summary>Greys everything out except the targets (re-drawn only when one has moved).</summary>
    private void ShowSpotlight(IReadOnlyList<RectF> targets)
    {
        var layers = Simblossom.Rendering.Spotlight.Layers(targets, (float)Width, (float)Height);
        if (layers.Count == 0)
        {
            _spotlight.IsVisible = false;
            _spotlightShape.Layers = [];
            _spotlightShape.Targets = [];
            return;
        }
        bool moved = !_spotlight.IsVisible || !_spotlightShape.Targets.SequenceEqual(targets);
        _spotlightShape.Targets = targets;
        _spotlightShape.Layers = layers;
        _spotlight.IsVisible = true;
        if (moved) _spotlight.Invalidate();
    }

    private void StartPulse()
    {
        if (_pulsing || _host.Settings.ReducedEffects) return;
        _pulsing = true;
        var pulse = new Animation();
        pulse.Add(0, 0.5, new Animation(v => SetRingScale(v), 1.0, 1.07, Easing.SinInOut));
        pulse.Add(0.5, 1, new Animation(v => SetRingScale(v), 1.07, 1.0, Easing.SinInOut));
        pulse.Commit(this, "coach-pulse", 16, 1100, repeat: () => true);
    }

    private void StopPulse()
    {
        if (!_pulsing) return;
        _pulsing = false;
        this.AbortAnimation("coach-pulse");
        SetRingScale(1);
    }

    private void SetRingScale(double v)
    {
        foreach (var ring in new[] { _ringOuter, _ringInner, _ring2Outer, _ring2Inner }) ring.Scale = v;
    }

    private void StartDot()
    {
        if (_dotMoving || _host.Settings.ReducedEffects) return;
        _dotMoving = true;
        var slide = new Animation();
        slide.Add(0, 0.5, new Animation(v => _dot.TranslationX = v, -22, 22, Easing.SinInOut));
        slide.Add(0.5, 1, new Animation(v => _dot.TranslationX = v, 22, -22, Easing.SinInOut));
        slide.Commit(this, "coach-dot", 16, 1600, repeat: () => true);
    }

    private void StopDot()
    {
        if (!_dotMoving) return;
        _dotMoving = false;
        this.AbortAnimation("coach-dot");
        _dot.TranslationX = 0;
    }

    private void StopAnimations()
    {
        StopPulse();
        StopDot();
    }

    private static Border MakeRing(Color colour, double thickness, string id) => new()
    {
        AutomationId = id,
        BackgroundColor = Colors.Transparent,
        Stroke = new SolidColorBrush(colour),
        StrokeThickness = thickness,
        StrokeShape = new RoundRectangle { CornerRadius = 16 },
        InputTransparent = true,
        IsVisible = false,
    };

    /// <summary>Paints the veil: each layer is the whole screen with a rounded hole in it (even-odd fill), light grey and see-through.</summary>
    private sealed class SpotlightDrawable : IDrawable
    {
        // A light neutral grey, so the dimmed farm still reads, only calmer, and the lit target stands out.
        private static readonly Color Grey = Color.FromRgb(0x6E, 0x6E, 0x6E);

        public IReadOnlyList<Simblossom.Rendering.Spotlight.Layer> Layers { get; set; } = [];

        /// <summary>Where the things are, to tell whether the picture has to be drawn again.</summary>
        public IReadOnlyList<RectF> Targets { get; set; } = [];

        public void Draw(ICanvas canvas, RectF dirty)
        {
            foreach (var layer in Layers)
            {
                var path = new PathF();
                path.AppendRectangle(dirty.X - 2, dirty.Y - 2, dirty.Width + 4, dirty.Height + 4);
                foreach (var opening in layer.Openings)
                    path.AppendRoundedRectangle(opening.Rect.X, opening.Rect.Y, opening.Rect.Width, opening.Rect.Height, opening.Radius);
                canvas.FillColor = Grey.WithAlpha(layer.Alpha);
                canvas.FillPath(path, WindingMode.EvenOdd);
            }
        }
    }

    private static Label Arrows(string text)
    {
        var label = Ui.Text(text, 18, Fonts.NunitoExtraBold, Palette.SageDeep);
        label.VerticalOptions = LayoutOptions.Center;
        label.InputTransparent = true;
        return label;
    }
}
