using Microsoft.Maui.Controls.Shapes;
using Simblossom.Rendering.Assets;
using Simblossom.Rendering.Cache;

namespace Simblossom.App.Controls;

/// <summary>The Hedgerow Tales palette for C# code (SPEC §3.6). Theme.xaml carries the same values for XAML.</summary>
public static class Palette
{
    public static readonly Color Ink = Color.FromArgb("#5A4334");
    public static readonly Color Meadow = Color.FromArgb("#A5BF7A");
    public static readonly Color Thatch = Color.FromArgb("#D9B25E");
    public static readonly Color Berry = Color.FromArgb("#C4553F");
    public static readonly Color Parchment = Color.FromArgb("#F7EEDB");
    public static readonly Color ParchmentDot = Color.FromArgb("#E6D6B4");
    public static readonly Color Page = Color.FromArgb("#FBF5E8");
    public static readonly Color PageShade = Color.FromArgb("#EFE2C6");
    public static readonly Color SageDeep = Color.FromArgb("#4F6B56");
    public static readonly Color BerryDeep = Color.FromArgb("#8F3F31");
    public static readonly Color Text = Color.FromArgb("#4A372B");
    public static readonly Color MutedText = Color.FromArgb("#6E5A49");
    public static readonly Color DarkInk = Color.FromArgb("#3B2C22");
    public static readonly Color Butter = Color.FromArgb("#F6E3AE");
    public static readonly Color FreshTint = Color.FromArgb("#E3ECCF");
    public static readonly Color WarningTint = Color.FromArgb("#F6DDD3");
    public static readonly Color Sage = Color.FromArgb("#86A86C");
    public static readonly Color DarkPill = Color.FromRgba(74, 55, 43, 219);     // rgba(74,55,43,0.86)
    public static readonly Color OptionBorder = Color.FromRgba(90, 67, 52, 128); // rgba(90,67,52,0.5)
    public static readonly Color PanelBorder = Color.FromRgba(90, 67, 52, 115);  // rgba(90,67,52,0.45)
    public static readonly Color Scrim = Color.FromRgba(59, 44, 34, 90);
}

public enum ButtonKind
{
    /// <summary>The one green main action of a screen.</summary>
    Main,
    /// <summary>Cream, outlined: an option.</summary>
    Option,
    /// <summary>Butter: suggested, or "tap again to confirm".</summary>
    Suggested,
    /// <summary>Greyed, still tappable: it says why not.</summary>
    NotYet,
}

/// <summary>Draws one asset fitted into its box, from the bitmap cache.</summary>
public sealed class AssetIcon : GraphicsView, IDrawable
{
    private string? _key;

    public AssetIcon(string? key, double size)
    {
        _key = key;
        WidthRequest = size;
        HeightRequest = size;
        InputTransparent = true;
        Drawable = this;
    }

    public string? Key
    {
        get => _key;
        set
        {
            if (_key == value) return;
            _key = value;
            Invalidate();
        }
    }

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        if (_key is null || Ui.Catalog is null || Ui.Cache is null) return;
        var list = Ui.Catalog.GetDrawList(_key);
        var vb = list.ViewBox;
        float fit = Math.Min(dirtyRect.Width / vb.Width, dirtyRect.Height / vb.Height);
        if (fit <= 0) return;
        float pixelScale = fit * Ui.Density;
        var image = Ui.Cache.GetOrRender(new BitmapKey("icon:" + _key, ScaleBuckets.Bucket(pixelScale)), list,
            new RectF(vb.X, vb.Y, vb.Width, vb.Height), (int)MathF.Ceiling(vb.Width * pixelScale), (int)MathF.Ceiling(vb.Height * pixelScale));
        float w = vb.Width * fit, h = vb.Height * fit;
        canvas.DrawImage(image, (dirtyRect.Width - w) / 2, (dirtyRect.Height - h) / 2, w, h);
    }
}

/// <summary>A tappable rounded control with a label (and optionally an icon): the design's buttons and chips.</summary>
public sealed class UiButton : Border
{
    private readonly Label _label;
    private ButtonKind _kind;

    public UiButton(string id, string text, ButtonKind kind, Action onTap, string? icon = null, double fontSize = 15, double minHeight = 44)
    {
        AutomationId = id;
        _label = Ui.Text(text, fontSize, Fonts.NunitoExtraBold, Palette.Page);
        _label.VerticalTextAlignment = TextAlignment.Center;
        _label.HorizontalTextAlignment = TextAlignment.Center;
        _label.LineBreakMode = LineBreakMode.TailTruncation;

        View content = _label;
        if (icon is not null)
        {
            content = new HorizontalStackLayout
            {
                Spacing = 6,
                VerticalOptions = LayoutOptions.Center,
                HorizontalOptions = LayoutOptions.Center,
                Children = { new AssetIcon(icon, 22) { VerticalOptions = LayoutOptions.Center }, _label },
            };
        }

        Content = content;
        Padding = new Thickness(16, 6);
        MinimumHeightRequest = minHeight;
        StrokeThickness = 1.5;
        StrokeShape = new RoundRectangle { CornerRadius = 16 };
        Kind = kind;
        OnTap = onTap;
        GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(() => { Ui.Audio?.Play(Simblossom.Audio.Sound.Tap); OnTap?.Invoke(); }) });
    }

    public Action? OnTap { get; set; }

    public string Text
    {
        get => _label.Text;
        set => _label.Text = value;
    }

    public ButtonKind Kind
    {
        get => _kind;
        set
        {
            _kind = value;
            (BackgroundColor, Stroke, _label.TextColor) = value switch
            {
                ButtonKind.Main => (Palette.SageDeep, new SolidColorBrush(Palette.DarkInk), Palette.Page),
                ButtonKind.Suggested => (Palette.Butter, new SolidColorBrush(Palette.Ink), Palette.Text),
                ButtonKind.NotYet => (Palette.PageShade, new SolidColorBrush(Palette.OptionBorder), Palette.MutedText),
                _ => (Palette.Page, new SolidColorBrush(Palette.OptionBorder), Palette.Text),
            };
        }
    }
}

/// <summary>The shared control styles, made once and used on every screen (SPEC §3.6).</summary>
public static class Ui
{
    public static AssetCatalog? Catalog { get; private set; }

    /// <summary>The game's sound, for the small sounds of buttons (set once at start-up; may be null in tests).</summary>
    public static Simblossom.Audio.GameAudio? Audio { get; set; }

    public static BitmapCache? Cache { get; private set; }

    public static float Density { get; private set; } = 2.625f;

    /// <summary>Large text multiplies every font size by 1.25 (SPEC §3.12).</summary>
    public static double TextScale { get; set; } = 1.0;

    /// <summary>Strong outlines: heavier, darker borders.</summary>
    public static bool StrongOutlines { get; set; }

    public static void Init(AssetCatalog catalog, BitmapCache cache)
    {
        Catalog = catalog;
        Cache = cache;
        Density = (float)DeviceDisplay.MainDisplayInfo.Density;
    }

    public static Label Text(string text, double size = 14, string? font = null, Color? color = null) => new()
    {
        Text = text,
        FontFamily = font ?? Fonts.NunitoSemiBold,
        FontSize = size * TextScale,
        TextColor = color ?? Palette.Text,
        LineBreakMode = LineBreakMode.WordWrap,
    };

    public static Label Heading(string text, double size = 20) => Text(text, size, Fonts.FrauncesBold, Palette.Text);

    public static UiButton Button(string id, string text, Action onTap, ButtonKind kind = ButtonKind.Option, string? icon = null, double fontSize = 15) =>
        new(id, text, kind, onTap, icon, fontSize);

    /// <summary>A round 44 dp button holding an icon (Map, Satchel, zoom…).</summary>
    public static Border RoundButton(string id, string? icon, Action onTap, double size = 44, string? glyph = null, Color? fill = null, Color? glyphColor = null)
    {
        View content = icon is not null
            ? new AssetIcon(icon, size * 0.6) { HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center }
            : new Label
            {
                Text = glyph ?? "",
                FontFamily = Fonts.NunitoExtraBold,
                FontSize = size * 0.48,
                TextColor = glyphColor ?? Palette.Text,
                HorizontalTextAlignment = TextAlignment.Center,
                VerticalTextAlignment = TextAlignment.Center,
                InputTransparent = true,
            };

        var button = new Border
        {
            AutomationId = id,
            WidthRequest = size,
            HeightRequest = size,
            BackgroundColor = fill ?? Palette.Page,
            Stroke = new SolidColorBrush(StrongOutlines ? Palette.DarkInk : Palette.OptionBorder),
            StrokeThickness = StrongOutlines ? 2.5 : 1.5,
            StrokeShape = new Ellipse(),
            Content = content,
            Shadow = SoftShadow(),
        };
        button.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(() => { Audio?.Play(Simblossom.Audio.Sound.Tap); onTap(); }) });
        return button;
    }

    /// <summary>A pill: cream with an outline, or the dark information-only pill.</summary>
    public static Border Pill(string id, View content, bool dark = false, Action? onTap = null, double height = 36)
    {
        var pill = new Border
        {
            AutomationId = id,
            HeightRequest = height,
            Padding = new Thickness(12, 0),
            BackgroundColor = dark ? Palette.DarkPill : Palette.Page,
            Stroke = new SolidColorBrush(dark ? Colors.Transparent : StrongOutlines ? Palette.DarkInk : Palette.OptionBorder),
            StrokeThickness = dark ? 0 : StrongOutlines ? 2.5 : 1.5,
            StrokeShape = new RoundRectangle { CornerRadius = height / 2 },
            Content = content,
            Shadow = SoftShadow(),
        };
        if (onTap is not null) pill.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(onTap) });
        return pill;
    }

    /// <summary>A panel: Page fill, soft border, radius 22, soft shadow.</summary>
    public static Border Panel(string id, View content, double radius = 22, Thickness? padding = null) => new()
    {
        AutomationId = id,
        BackgroundColor = Palette.Page,
        Stroke = new SolidColorBrush(StrongOutlines ? Palette.DarkInk : Palette.PanelBorder),
        StrokeThickness = StrongOutlines ? 2.5 : 1.5,
        StrokeShape = new RoundRectangle { CornerRadius = radius },
        Padding = padding ?? new Thickness(16, 12),
        Content = content,
        Shadow = SoftShadow(),
    };

    /// <summary>
    /// For a card or chip that sits in a list: the outline without the shadow. Android keeps a bitmap for every shadow, and a list
    /// that is rebuilt on each visit or tap piles them up until the phone runs out of memory.
    /// </summary>
    public static Border Flat(Border border)
    {
        border.Shadow = null!;
        return border;
    }

    public static Shadow SoftShadow() => new() { Brush = new SolidColorBrush(Palette.DarkInk), Opacity = 0.18f, Radius = 10, Offset = new Point(0, 3) };

    /// <summary>Puts a bar in <paramref name="host"/> the first time and afterwards only moves its fill (P30.10: no new views on every change).</summary>
    public static void UpdateBar(Grid host, double fraction, Color fill, double width = 80, double height = 8)
    {
        if (host.Children.Count == 1 && host.Children[0] is Grid existing && existing.Children.Count == 2 && existing.Children[1] is BoxView fillView)
        {
            double w = Math.Max(0, Math.Min(1, fraction)) * width;
            if (fillView.WidthRequest != w) fillView.WidthRequest = w;
            return;
        }
        host.ClearAndRelease();
        host.Children.Add(Bar(fraction, fill, width, height));
    }

    /// <summary>A horizontal bar that fills from the left, with its value always given in words beside it.</summary>
    public static Grid Bar(double fraction, Color fill, double width = 80, double height = 8)
    {
        var grid = new Grid { WidthRequest = width, HeightRequest = height, VerticalOptions = LayoutOptions.Center };
        grid.Children.Add(new BoxView { Color = Palette.PageShade, CornerRadius = height / 2 });
        grid.Children.Add(new BoxView
        {
            Color = fill,
            CornerRadius = height / 2,
            HorizontalOptions = LayoutOptions.Start,
            WidthRequest = Math.Max(0, Math.Min(1, fraction)) * width,
        });
        return grid;
    }
}

/// <summary>
/// P30.24: a full-screen painting (the WebP scenes). Decoded once at no more than 1.5 screens of pixels, drawn to fill (cropping the overflow,
/// like <c>Aspect.AspectFill</c>), and shared through the bitmap cache by every screen that shows it, so a painting used on three screens is
/// one bitmap, and it is the first thing Android's trim callbacks can give back.
/// </summary>
public sealed class PaintingView : GraphicsView, IDrawable
{
    private readonly string _key;

    public PaintingView(string key)
    {
        _key = key;
        InputTransparent = true;
        Drawable = this;
    }

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        if (Ui.Catalog is not { } catalog || Ui.Cache is not { } cache || dirtyRect.Width <= 0 || dirtyRect.Height <= 0) return;
        int maxW = (int)MathF.Ceiling(dirtyRect.Width * Ui.Density), maxH = (int)MathF.Ceiling(dirtyRect.Height * Ui.Density);
        // Screens of the same size share one entry: round up to 64 px so a nudge in layout does not decode again.
        maxW = (maxW + 63) / 64 * 64;
        maxH = (maxH + 63) / 64 * 64;
        var image = cache.GetDecoded(_key, () => catalog.OpenRaster(_key), maxW, maxH);
        if (image is null) return;
        float fill = Math.Max(dirtyRect.Width / image.Width, dirtyRect.Height / image.Height);
        float w = image.Width * fill, h = image.Height * fill;
        canvas.DrawImage(image, (dirtyRect.Width - w) / 2, (dirtyRect.Height - h) / 2, w, h);
    }
}
