using Simblossom.Domain.State;
using Simblossom.Rendering.Cache;

namespace Simblossom.App.Controls;

/// <summary>The paper-doll farmer: the layers of a look in order (Appendix E2).</summary>
public static class DollLayers
{
    public static readonly string[] SkinNames = ["Fair", "Peach", "Tan", "Brown", "Deep"];
    public static readonly (string Id, string Name)[] HairStyles = [("short", "Short"), ("long", "Long"), ("pony", "Ponytail"), ("bun", "Bun"), ("curly", "Curly"), ("crop", "Crop")];
    public static readonly (string Name, string Hex)[] HairColours = [("Chestnut", "#9A5B3C"), ("Black", "#3A2A22"), ("Blonde", "#E3B95A"), ("Ginger", "#C96A3A"), ("Grey", "#B8B2AA")];
    public static readonly (string Id, string Name)[] Tops = [("oat", "Oat"), ("berry", "Berry"), ("sage", "Sage"), ("stripe", "Stripe"), ("plaid", "Plaid"), ("honey", "Honey")];
    public static readonly (string Id, string Name)[] Bottoms = [("olive", "Olive"), ("denim", "Denim"), ("cord", "Cord"), ("charcoal", "Charcoal"), ("skirt", "Skirt")];
    public static readonly (string Id, string Name)[] Shoes = [("boots", "Boots"), ("wellies", "Wellies"), ("canvas", "Canvas"), ("clogs", "Clogs")];
    public static readonly (string? Id, string Name)[] Hats = [(null, "No hat"), ("knit", "Knit"), ("straw", "Straw"), ("cap", "Cap"), ("flat", "Flat cap")];
    public static readonly (string? Id, string Name)[] Items = [(null, "Nothing"), ("can", "Can"), ("hoe", "Hoe"), ("basket", "Basket"), ("pot", "Pot"), ("crate", "Crate")];

    /// <summary>The asset keys of a look, bottom layer first.</summary>
    public static IEnumerable<string> For(FarmerLook look, string? itemOverride = null, bool withShadow = true)
    {
        if (withShadow) yield return "farmer/shadow";
        if (look.HairStyle is "long" or "pony") yield return $"farmer/hairb_{look.HairStyle}_{Math.Clamp(look.HairColor, 0, 4)}";
        yield return $"farmer/legs_{look.Legs}";
        yield return $"farmer/shoes_{look.Shoes}";
        yield return $"farmer/top_{look.Top}";
        yield return $"farmer/skin_{Math.Clamp(look.Skin, 0, 4)}";
        yield return $"farmer/face_{look.Face}";
        yield return $"farmer/hairf_{look.HairStyle}_{Math.Clamp(look.HairColor, 0, 4)}";
        if (look.Hat is not null) yield return $"farmer/hat_{look.Hat}";
        string? item = itemOverride ?? look.Item;
        if (item is not null) yield return $"farmer/item_{item}";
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
            Invalidate();
        }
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
            canvas.DrawImage(image, x, y, w, h);
        }
    }
}
