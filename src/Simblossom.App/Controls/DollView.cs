using Simblossom.Domain.State;
using Simblossom.Rendering;
using Simblossom.Rendering.Assets;
using Simblossom.Rendering.Cache;

namespace Simblossom.App.Controls;

/// <summary>The paper-doll farmer: the layers of a look in order (Appendix E2).</summary>
public static class DollLayers
{
    // The names and colours are those of the character creator design of 12 Nov (design/updates/2026-11-12).
    public static readonly string[] SkinNames = ["Fair", "Peach", "Tan", "Brown", "Deep"];
    public static readonly (string Id, string Name)[] HairStyles = [("short", "Short"), ("long", "Long"), ("pony", "Ponytail"), ("bun", "Bun"), ("curly", "Curly"), ("crop", "Cropped")];
    public static readonly (string Name, string Hex)[] HairColours = [("Chestnut", "#A0623C"), ("Black", "#3B2C22"), ("Blonde", "#E2B85C"), ("Ginger", "#C8653A"), ("Grey", "#B9B2A8")];
    public static readonly (string Id, string Name)[] Tops =
    [
        ("oat", "Oatmeal knit"), ("berry", "Berry jumper"), ("sage", "Sage cardigan"), ("stripe", "Striped top"), ("plaid", "Plaid shirt"), ("honey", "Honey hoodie"),
        ("vest", "Quilted vest"), ("polo", "Polo shirt"), ("dots", "Spotty jumper"), ("bib", "Dungaree top"),
    ];
    public static readonly (string Id, string Name)[] Bottoms =
    [
        ("olive", "Olive trousers"), ("denim", "Denim jeans"), ("cord", "Brown cords"), ("charcoal", "Charcoal"), ("skirt", "Floral skirt"),
        ("cargo", "Cargo trousers"), ("rolled", "Rolled jeans"), ("wide", "Wide trousers"),
    ];
    public static readonly (string Id, string Name)[] Shoes =
    [("boots", "Leather boots"), ("wellies", "Wellies"), ("canvas", "Canvas shoes"), ("clogs", "Wooden clogs"), ("sandals", "Sandals"), ("trainers", "Trainers")];
    public static readonly (string? Id, string Name)[] Hats =
    [(null, "No hat"), ("knit", "Knit beanie"), ("straw", "Straw hat"), ("cap", "Cap"), ("flat", "Flat cap"), ("beret", "Beret"), ("bucket", "Bucket hat"), ("flowers", "Flower crown")];
    public static readonly (string? Id, string Name)[] Items =
    [
        (null, "Empty hands"), ("can", "Watering can"), ("hoe", "Hoe"), ("basket", "Basket"), ("pot", "Flower pot"), ("crate", "Crate"),
        ("rod", "Fishing rod"), ("flowers", "Flower bunch"), ("lantern", "Lantern"), ("trowel", "Trowel"), ("seeds", "Seed bag"),
    ];

    /// <summary>The farmer's head: skin and face (the base of the Hair and Hat thumbnails).</summary>
    public static IEnumerable<string> Head(FarmerLook look)
    {
        yield return $"farmer/skin_{Math.Clamp(look.Skin, 0, 4)}";
        yield return $"farmer/face_{look.Face}";
    }

    /// <summary>The hair behind the head (only long and ponytail have any), for a style in the look's colour.</summary>
    public static IEnumerable<string> HairBack(string style, int colour)
    {
        if (style is "long" or "pony") yield return $"farmer/hairb_{style}_{Math.Clamp(colour, 0, 4)}";
    }

    /// <summary>The hair in front of the head for a style in a colour.</summary>
    public static string HairFront(string style, int colour) => $"farmer/hairf_{style}_{Math.Clamp(colour, 0, 4)}";

    /// <summary>Grandpa (P19, OWN G29 to G33): his fixed look on the player's own skin tone, bottom layer first. The stick is left out when he sits.</summary>
    public static IEnumerable<string> Grandpa(int skin, bool withShadow = true, bool withStick = true)
    {
        if (withShadow) yield return "farmer/shadow";
        yield return "farmer/legs_cord";
        yield return "farmer/shoes_wellies";
        yield return "farmer/top_plaid";
        yield return $"farmer/skin_{Math.Clamp(skin, 0, 4)}";
        yield return "farmer/face_man";
        yield return "farmer/moustache";
        yield return "farmer/hairf_short_grey";
        yield return "farmer/hat_flat";
        if (withStick) yield return "farmer/item_stick";
    }

    /// <summary>The asset keys of a look, bottom layer first.</summary>
    public static IEnumerable<string> For(FarmerLook look, string? itemOverride = null, bool withShadow = true)
    {
        if (withShadow) yield return "farmer/shadow";
        if (look.HairStyle is "long" or "pony") yield return $"farmer/hairb_{look.HairStyle}_{Math.Clamp(look.HairColor, 0, 4)}";
        yield return FarmerColours.Key($"farmer/legs_{look.Legs}", look.LegsColor);
        yield return FarmerColours.Key($"farmer/shoes_{look.Shoes}", look.ShoesColor);
        yield return FarmerColours.Key($"farmer/top_{look.Top}", look.TopColor);
        yield return $"farmer/skin_{Math.Clamp(look.Skin, 0, 4)}";
        yield return $"farmer/face_{look.Face}";
        yield return $"farmer/hairf_{look.HairStyle}_{Math.Clamp(look.HairColor, 0, 4)}";
        if (look.Hat is not null) yield return FarmerColours.Key($"farmer/hat_{look.Hat}", look.HatColor);
        string? item = itemOverride ?? look.Item;
        if (item is not null) yield return itemOverride is null ? FarmerColours.Key($"farmer/item_{item}", look.ItemColor) : $"farmer/item_{item}";
    }
}

/// <summary>Draws a farmer look, or a single layer over a plain body, fitted into its box.</summary>
public sealed class DollView : GraphicsView, IDrawable
{
    private FarmerLook _look;
    private string[] _keys;

    public DollView(FarmerLook look, double width, double height)
    {
        _look = look;
        _keys = DollLayers.For(look).ToArray();
        WidthRequest = width;
        HeightRequest = height;
        InputTransparent = true;
        Drawable = this;
    }

    public FarmerLook Look
    {
        get => _look;
        set
        {
            _look = value;
            _keys = DollLayers.For(value).ToArray();
            Redraw();
        }
    }

    /// <summary>
    /// P20: ask for a repaint now and once more when the current pass is over. Tapping the Woman / Man / Non-binary pill changes the pill, the
    /// tiles and the bar in the same pass (the pill is moved in the bar), and on Android the first request was lost: the card kept the old face
    /// (the brows did not change) until something else repainted it.
    /// </summary>
    private void Redraw()
    {
        Invalidate();
        Dispatcher?.Dispatch(Invalidate);
    }

    public void Draw(ICanvas canvas, RectF rect)
    {
        if (Ui.Catalog is null || Ui.Cache is null) return;
        // Every layer shares one frame: -54 -110 110 122, origin at the feet.
        const float frameW = 110, frameH = 122;
        float fit = Math.Min(rect.Width / frameW, rect.Height / frameH);
        if (fit <= 0) return;
        float pixelScale = fit * Ui.Density;
        float w = frameW * fit, h = frameH * fit;
        float x = (rect.Width - w) / 2, y = (rect.Height - h) / 2;

        foreach (string key in _keys)
        {
            var list = Ui.Catalog.GetDrawList(key);
            var vb = list.ViewBox;
            var image = Ui.Cache.GetOrRender(new BitmapKey("icon:" + key, ScaleBuckets.Bucket(pixelScale)), list,
                new RectF(vb.X, vb.Y, vb.Width, vb.Height), (int)MathF.Ceiling(vb.Width * pixelScale), (int)MathF.Ceiling(vb.Height * pixelScale));
            ImageBlit.Draw(canvas, image, x, y, w, h);
        }
    }
}

/// <summary>
/// A zoomed picture of some layers of the doll in a small rounded window: the option tiles of the character creator show
/// just the piece being chosen (the top, the shoes, the hat…) on the farmer. (fx, fy) is the point of the 110 x 122 doll frame
/// that sits in the middle of the window, and zoom is dp per frame unit.
/// </summary>
public sealed class DollThumb : GraphicsView, IDrawable
{
    private readonly string[] _keys;
    private readonly float _fx, _fy, _zoom;

    public DollThumb(IEnumerable<string> keys, float fx, float fy, float zoom, double width = 80, double height = 60)
    {
        _keys = keys.ToArray();
        _fx = fx;
        _fy = fy;
        _zoom = zoom;
        WidthRequest = width;
        HeightRequest = height;
        InputTransparent = true;
        Drawable = this;
    }

    public void Draw(ICanvas canvas, RectF rect)
    {
        canvas.SaveState();
        var clip = new PathF();
        clip.AppendRoundedRectangle(rect, 12);
        canvas.ClipPath(clip);
        canvas.FillColor = Color.FromArgb("#F3EAD6");
        canvas.FillRectangle(rect);

        if (Ui.Catalog is not null && Ui.Cache is not null)
        {
            const float frameW = 110, frameH = 122;
            float pixelScale = _zoom * Ui.Density;
            float w = frameW * _zoom, h = frameH * _zoom;
            float x = rect.Width / 2 - _fx * _zoom, y = rect.Height / 2 - _fy * _zoom;
            foreach (string key in _keys)
            {
                var list = Ui.Catalog.GetDrawList(key);
                var vb = list.ViewBox;
                var image = Ui.Cache.GetOrRender(new BitmapKey("icon:" + key, ScaleBuckets.Bucket(pixelScale)), list,
                    new RectF(vb.X, vb.Y, vb.Width, vb.Height), (int)MathF.Ceiling(vb.Width * pixelScale), (int)MathF.Ceiling(vb.Height * pixelScale));
                ImageBlit.Draw(canvas, image, x, y, w, h);
            }
        }
        canvas.RestoreState();
    }
}