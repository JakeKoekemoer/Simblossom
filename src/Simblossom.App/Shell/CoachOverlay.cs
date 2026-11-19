using Microsoft.Maui.Controls.Shapes;
using Simblossom.App.Controls;
using Simblossom.Contracts;

namespace Simblossom.App.Shell;

/// <summary>
/// The guided walkthrough on screen: one message card (in the middle for the big first lessons, at the top otherwise), a
/// pulsing ring around whatever the player is asked to use, and Next / Skip buttons. It never blocks the game: touches go
/// straight through to the farm except on its own buttons. It decides nothing; the game says which step this is.
/// </summary>
public sealed class CoachOverlay : Grid
{
    private readonly ScreenHost _host;
    private readonly SpotlightDrawable _spotlightShape = new();
    private readonly GraphicsView _spotlight;
    private readonly AbsoluteLayout _ringLayer = new() { InputTransparent = true, SafeAreaEdges = SafeAreaEdges.None };
    private readonly Border _ringOuter, _ringInner, _ring2Outer, _ring2Inner;
    private readonly Border _card;
    private readonly Label _stepLabel, _title, _text, _hint;
    private readonly HorizontalStackLayout _gesture;
    private readonly Border _dot;
    private readonly UiButton _next, _skip;
    private readonly IDispatcherTimer _timer;
    private TutorialStepInfo? _step;
    private bool _pulsing, _dotMoving;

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

        _stepLabel = Ui.Text("", 11, Fonts.NunitoExtraBold, Palette.SageDeep);
        _stepLabel.AutomationId = "tutorial.step";
        _title = Ui.Heading("", 21);
        _title.AutomationId = "tutorial.title";
        _text = Ui.Text("", 15, Fonts.NunitoSemiBold);
        _text.AutomationId = "tutorial.text";
        _hint = Ui.Text("Your turn: try it now.", 12.5, Fonts.NunitoExtraBold, Palette.SageDeep);
        _hint.AutomationId = "tutorial.hint";
        foreach (var label in new[] { _stepLabel, _title, _text, _hint }) label.InputTransparent = true;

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

        _next = Ui.Button("tutorial.next", "Next ›", OnNext, ButtonKind.Main, fontSize: 14);
        _next.MinimumHeightRequest = 40;
        _skip = Ui.Button("tutorial.skip", "Skip tutorial", OnSkip, ButtonKind.Option, fontSize: 12);
        _skip.MinimumHeightRequest = 34;
        var buttons = new Grid { ColumnSpacing = 8, Margin = new Thickness(0, 4, 0, 0) };
        buttons.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
        buttons.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        buttons.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
        buttons.Add(_skip, 0);
        buttons.Add(_next, 2);

        var content = new VerticalStackLayout { Spacing = 5, Children = { _stepLabel, _title, _text, _gesture, _hint, buttons } };
        _card = Ui.Panel("tutorial.card", content, radius: 22, padding: new Thickness(20, 14));
        _card.WidthRequest = 400;
        _card.HorizontalOptions = LayoutOptions.Center;
        // Nothing on the card takes a touch except its two buttons, so a drag that starts on the card still moves the farm.
        Children.Add(_card);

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

    /// <summary>How far a card at the bottom sits above the edge: clear of the tool dock on the farm, close to the edge on the village screens (their controls need the room).</summary>
    private double BottomMargin => _host.CurrentScreen == ScreenHost.Farm ? 74 : 14;

    /// <summary>The card, or three dots in its place while the farmer is on the way to what the step asked for (see <see cref="TutorialStepInfo.PromptMinimised"/>).</summary>
    private void UpdatePrompt()
    {
        bool minimised = IsVisible && _step?.PromptMinimised(_host.Game.Session?.IsWalking == true) == true;
        _card.IsVisible = !minimised;
        _waiting.IsVisible = minimised;
    }

    /// <summary>Shows this step, or hides the overlay when there is none (or it should not show right now).</summary>
    public void Update(TutorialStepInfo? step)
    {
        _step = step;
        if (step is null)
        {
            IsVisible = false;
            _waiting.IsVisible = false;
            _timer.Stop();
            StopAnimations();
            return;
        }

        _stepLabel.Text = $"STEP {step.Number} OF {step.Total}";
        _title.Text = step.Title;
        _text.Text = step.Text;
        _gesture.IsVisible = step.Id == "pan";
        _hint.IsVisible = !step.IsInfo;
        _next.IsVisible = step.IsInfo;
        _next.Text = step.Button ?? (step.Number == step.Total ? "Finish" : "Next ›");
        _skip.IsVisible = step.Number < step.Total;
        SemanticProperties.SetDescription(_card, $"Step {step.Number} of {step.Total}. {step.Title}. {step.Text}");

        // The big first lessons sit in the middle. Everything else sits at the left, so the thing it points at can be shown on the right.
        // A screen whose controls are on the left asks for "right" or "bottomright" instead.
        _card.VerticalOptions = step.Position switch { "centre" => LayoutOptions.Center, "bottom" or "bottomright" => LayoutOptions.End, _ => LayoutOptions.Start };
        _card.HorizontalOptions = step.Position switch { "centre" => LayoutOptions.Center, "right" or "bottomright" => LayoutOptions.End, _ => LayoutOptions.Start };
        _card.WidthRequest = step.Position == "centre" ? 400 : 370;
        _card.Margin = step.Position switch
        {
            "bottom" => new Thickness(24, 0, 0, BottomMargin),
            "bottomright" => new Thickness(0, 0, 24, BottomMargin),
            "right" => new Thickness(0, 96, 24, 0),
            "top" => new Thickness(24, 96, 0, 0),
            _ => new Thickness(0),
        };

        // The three dots sit where the card does.
        _waiting.VerticalOptions = _card.VerticalOptions;
        _waiting.HorizontalOptions = _card.HorizontalOptions;
        _waiting.Margin = _card.Margin;

        IsVisible = true;
        _host.FarmScreen.HideHint();
        UpdatePrompt();
        PlaceRing();
        if (!_timer.IsRunning) _timer.Start();
        if (step.Id == "pan") StartDot();
        else StopDot();
    }

    private void OnNext() => _host.Game.Session?.Execute(new TutorialNext());

    private void OnSkip()
    {
        _host.Game.Session?.Execute(new TutorialSkip());
        _host.Toast("Skipped. You can replay it any time from How to play.");
    }

    /// <summary>Puts the ring round the thing the step points at; hides it when that is not on screen.</summary>
    private void PlaceRing()
    {
        if (_step is not { } step || step.Foci.Count == 0 || !IsVisible)
        {
            HideRing();
            return;
        }

        // Everything the step points at that is on screen right now (the green button is only there once a plot is chosen).
        var rects = new List<Rect>();
        foreach (string focus in step.Foci.Take(2))
        {
            if (_host.FocusRect(focus) is { } r && r.Width >= 2 && r.Height >= 2 && r.Right >= 0 && r.Bottom >= 0 && r.X <= Width && r.Y <= Height)
                rects.Add(r);
        }
        if (rects.Count == 0)
        {
            HideRing();
            return;
        }

        ShowSpotlight(rects.Select(r => new RectF((float)r.X, (float)r.Y, (float)r.Width, (float)r.Height)).ToList());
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
