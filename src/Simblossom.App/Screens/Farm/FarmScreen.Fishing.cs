using Simblossom.App.Controls;
using Simblossom.Contracts;

namespace Simblossom.App.Screens.Farm;

/// <summary>
/// The reel bar and the big button while a line is out (SB-10). The Engine owns every rule; this only shows the snapshot each frame
/// and sends HoldReel and TapBite.
/// </summary>
public sealed partial class FarmScreen
{
    private Border _reelPanel = null!, _fishButtonHost = null!, _fishHint = null!;
    private ReelBarView _reelBar = null!;
    private HoldButtonView _fishButton = null!;
    private Label _fishProgress = null!, _fishHintLabel = null!;
    private Border? _actionButton;
    private bool _fishUiShown;
    private long _lastReelTick;

    private void BuildFishingHud()
    {
        _reelBar = new ReelBarView { WidthRequest = 46, HeightRequest = 170 };
        _fishProgress = Ui.Text("", 11.5, Fonts.NunitoExtraBold);
        _fishProgress.AutomationId = "farm.fishing.progress";
        _fishProgress.HorizontalTextAlignment = TextAlignment.Center;
        _reelPanel = Ui.Panel("farm.fishing.reel", new VerticalStackLayout { Spacing = 2, Children = { _reelBar, _fishProgress } }, radius: 16, padding: new Thickness(8, 8));
        _reelPanel.IsVisible = false;
        Place(_reelPanel, 758, 100, 66, 214);

        _fishButton = new HoldButtonView { AutomationId = "farm.fishing.hold", WidthRequest = 84, HeightRequest = 84 };
        _fishButton.Pressed += OnFishPressed;
        _fishButton.Released += () => _session?.Execute(new HoldReel(false));
        _fishButtonHost = new Border { BackgroundColor = Colors.Transparent, StrokeThickness = 0, Content = _fishButton, IsVisible = false, Padding = 0 };
        Place(_fishButtonHost, _leftHanded ? 27 : 804, 314, 84, 84);

        _fishHintLabel = Ui.Text("", 12.5, Fonts.NunitoBold, Palette.Page);
        _fishHintLabel.AutomationId = "farm.fishing.hint";
        _fishHint = Ui.Pill("farm.fishing.hintpill", _fishHintLabel, dark: true, height: 32);
        _fishHint.IsVisible = false;
        Place(_fishHint, 300, 104);
        _fishUiShown = false;
    }

    private void OnFishPressed()
    {
        if (_session is null) return;
        switch (_session.Fishing.Phase)
        {
            case FishingPhase.Bite:
                _session.Execute(new TapBite());
                break;
            case FishingPhase.Reeling:
                _session.Execute(new HoldReel(true));
                break;
        }
    }

    /// <summary>Called every frame while the farm animates, and after every event: shows or hides the fishing controls and moves the bar.</summary>
    private void UpdateFishing()
    {
        if (_reelPanel is null) return;
        bool active = _session?.FishingActive == true;
        if (!active)
        {
            if (_fishUiShown)
            {
                _fishUiShown = false;
                _reelPanel.IsVisible = _fishButtonHost.IsVisible = _fishHint.IsVisible = false;
                UpdateActionHud();
                ReportProbeSoon();
            }
            return;
        }

        var snap = _session!.Fishing.Snapshot;
        bool reeling = snap.Phase == FishingPhase.Reeling;
        if (!_fishUiShown)
        {
            _fishUiShown = true;
            if (_actionButton is not null) _actionButton.IsVisible = false;
            ReportProbeSoon();
        }
        // SB-33: the big button is there for the whole session so the player knows where it will be, greyed (and saying "Wait")
        // until something bites; the bar only while a fish is on.
        _fishButtonHost.IsVisible = FishingHud.ButtonShown(snap.Phase);
        _fishButton.Enabled = FishingHud.ButtonEnabled(snap.Phase);
        SemanticProperties.SetDescription(_fishButton, FishingHud.ButtonDescription(snap.Phase));
        _reelPanel.IsVisible = reeling;
        _fishHint.IsVisible = true;
        string hint = FishingHud.Hint(snap.Phase);
        if (_fishHintLabel.Text != hint)
        {
            _fishHintLabel.Text = hint;
            ReportProbeSoon();
        }

        // A ratchet tick about every tenth of a second while the button is held on a fish.
        if (reeling && snap.Holding && Environment.TickCount64 - _lastReelTick > 110)
        {
            _lastReelTick = Environment.TickCount64;
            Ui.Audio?.Play(Simblossom.Audio.Sound.ReelTick);
        }

        _fishButton.Label = FishingHud.ButtonLabel(snap.Phase);
        _fishButton.Active = snap.Holding;
        if (reeling)
        {
            _reelBar.Set(snap);
            string words = $"{(int)Math.Round(snap.Progress * 100)}%";
            if (_fishProgress.Text != words) _fishProgress.Text = words;
        }
    }

    /// <summary>The back button reels in a line that has no fish on it yet. Returns true when it used the press.</summary>
    public bool TryReelIn()
    {
        if (_session is not { FishingActive: true }) return false;
        if (_session.Fishing.Phase == FishingPhase.Reeling)
        {
            ShowToast("Finish reeling in first.");
            return true;
        }
        _session.Execute(new StopFishing());
        ShowPondCard();
        return true;
    }

    private void OnFishingEvent(IGameEvent e)
    {
        switch (e)
        {
            case CastStarted:
                break;
            case BiteStarted:
                Canvas.Wake();
                break;
            case FishCaught:
                ShowCatchCard();
                break;
            case FishKept when _cardKind == "catch": // the player moved on without choosing, and the Engine kept it
                CloseCards();
                ShowToast("Fish kept");
                break;
            case FishSlipped:
            case BiteMissed:
                ShowPondCard();
                break;
        }
    }
}

/// <summary>The reel bar: the fish marker drifts up and down, the green catch zone follows the button, and a strip fills with progress.</summary>
public sealed class ReelBarView : GraphicsView, IDrawable
{
    private FishingSnapshot _snap = FishingSnapshot.Idle;

    public ReelBarView()
    {
        Drawable = this;
        InputTransparent = true;
    }

    public void Set(FishingSnapshot snap)
    {
        _snap = snap;
        Invalidate();
    }

    public void Draw(ICanvas canvas, RectF dirty)
    {
        float w = dirty.Width, h = dirty.Height;
        float barW = w * 0.62f, stripX = barW + 4, stripW = w - stripX;

        canvas.FillColor = Palette.PageShade;
        canvas.FillRoundedRectangle(0, 0, barW, h, 8);

        // The catch zone, bottom of the bar = 0.
        float zoneH = _snap.ZoneHeight * h;
        float zoneTop = (1 - _snap.ZoneY) * h - zoneH / 2;
        canvas.FillColor = Palette.Sage;
        canvas.FillRoundedRectangle(2, zoneTop, barW - 4, zoneH, 6);
        canvas.StrokeColor = Palette.SageDeep;
        canvas.StrokeSize = 1.5f;
        canvas.DrawRoundedRectangle(2, zoneTop, barW - 4, zoneH, 6);

        // The fish: an ink silhouette (body and tail), with an eye so it reads as a fish and not a dot.
        float my = (1 - _snap.MarkerY) * h;
        float cx = barW / 2;
        canvas.FillColor = Palette.DarkInk;
        canvas.FillEllipse(cx - 9, my - 5, 17, 10);
        var tail = new PathF();
        tail.MoveTo(cx + 6, my);
        tail.LineTo(cx + 13, my - 5);
        tail.LineTo(cx + 13, my + 5);
        tail.Close();
        canvas.FillPath(tail);
        canvas.FillColor = Palette.Page;
        canvas.FillCircle(cx - 5, my - 1, 1.4f);

        canvas.StrokeColor = Palette.DarkInk;
        canvas.StrokeSize = 2;
        canvas.DrawRoundedRectangle(0, 0, barW, h, 8);

        // Progress: a strip beside the bar that fills from the bottom.
        canvas.FillColor = Palette.PageShade;
        canvas.FillRoundedRectangle(stripX, 0, stripW, h, 4);
        float fill = Math.Clamp(_snap.Progress, 0f, 1f) * h;
        canvas.FillColor = Palette.Thatch;
        canvas.FillRoundedRectangle(stripX, h - fill, stripW, fill, 4);
        canvas.StrokeColor = Palette.DarkInk;
        canvas.StrokeSize = 1.5f;
        canvas.DrawRoundedRectangle(stripX, 0, stripW, h, 4);
    }
}

/// <summary>A round green button that tells when it is pressed and when it is let go (the reel needs both).</summary>
public sealed class HoldButtonView : GraphicsView, IDrawable
{
    private string _label = "Tap!";
    private bool _active;
    private bool _enabled = true;

    public HoldButtonView()
    {
        Drawable = this;
        StartInteraction += (_, _) =>
        {
            if (!_enabled) return; // SB-33: shown but not usable until there is a bite or a fish on
            Active = true;
            Pressed?.Invoke();
        };
        EndInteraction += (_, _) => Release();
        CancelInteraction += (_, _) => Release();
    }

    public event Action? Pressed;
    public event Action? Released;

    public string Label
    {
        get => _label;
        set
        {
            if (_label == value) return;
            _label = value;
            Invalidate();
        }
    }

    /// <summary>False while there is nothing to do: the button is drawn muted and ignores presses.</summary>
    public bool Enabled
    {
        get => _enabled;
        set
        {
            if (_enabled == value) return;
            _enabled = value;
            IsEnabled = value; // the real view flag: the system and the UI probe see a disabled button
            if (!value) Active = false;
            Invalidate();
        }
    }

    public bool Active
    {
        get => _active;
        set
        {
            if (_active == value) return;
            _active = value;
            Invalidate();
        }
    }

    private void Release()
    {
        Active = false;
        Released?.Invoke();
    }

    public void Draw(ICanvas canvas, RectF dirty)
    {
        float s = Math.Min(dirty.Width, dirty.Height) - 6;
        float x = (dirty.Width - s) / 2, y = (dirty.Height - s) / 2;
        canvas.FillColor = !_enabled ? Palette.PageShade : _active ? Palette.DarkInk : Palette.SageDeep;
        canvas.FillEllipse(x, y, s, s);
        canvas.StrokeColor = !_enabled ? Palette.OptionBorder : Palette.DarkInk;
        canvas.StrokeSize = 2;
        canvas.DrawEllipse(x, y, s, s);
        canvas.FontColor = !_enabled ? Palette.MutedText : Palette.Page;
        canvas.FontSize = 15;
        canvas.Font = new Microsoft.Maui.Graphics.Font(Fonts.NunitoExtraBold);
        canvas.DrawString(_label, x, y, s, s, HorizontalAlignment.Center, VerticalAlignment.Center);
    }
}
