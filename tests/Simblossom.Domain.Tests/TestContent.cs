using Simblossom.Domain.Content;
using Simblossom.Infrastructure.Content;

namespace Simblossom.Domain.Tests;

/// <summary>The real content files, loaded once. Rule tests run against the real balance numbers.</summary>
public static class TestContent
{
    public static readonly GameContent Real = ContentLoader.Load(DirectoryContentSource.ForRepo());

    public static CropDef Lettuce => Real.Crop("lettuce");
    public static CropDef Potato => Real.Crop("potato");
    public static CropDef Strawberry => Real.Crop("strawberry");
    public static CropDef Turnip => Real.Crop("turnip");
    public static CropDef Tomato => Real.Crop("tomato");
    public static CropDef Pumpkin => Real.Crop("pumpkin");
}
