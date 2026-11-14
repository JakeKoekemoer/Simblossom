using Simblossom.Domain.Charm;
using Simblossom.Domain.Content;

namespace Simblossom.Domain.Tests.Content;

/// <summary>SB-17: charm.json is checked when the content loads, with a message that names the file and the problem.</summary>
public class CharmContentTests
{
    private static readonly GameContent Real = TestContent.Real;

    private static void AssertError(CharmRules charm, string fragment)
    {
        var errors = ContentValidator.Validate(Real with { Charm = charm });
        Assert.True(errors.Any(e => e.StartsWith("charm.json:", StringComparison.Ordinal) && e.Contains(fragment, StringComparison.Ordinal)),
            $"Expected a charm.json error containing \"{fragment}\" but got:\n" + string.Join("\n", errors));
    }

    [Fact]
    public void ARisingPenalty_IsRefused() => AssertError(Real.Charm with { OvergrownPlot = 1 }, "overgrownPlot");

    [Fact]
    public void ARisingDebrisPenalty_IsRefused() => AssertError(Real.Charm with { Debris = 2 }, "debris");

    [Fact]
    public void ANegativeBonus_IsRefused() => AssertError(Real.Charm with { FencePerLevel = -1 }, "bonuses");

    [Fact]
    public void ANegativeLotBuildingValue_IsRefused() =>
        AssertError(Real.Charm with { LotBuildings = new Dictionary<string, int> { ["orchard"] = -1 } }, "lotBuildings 'orchard'");

    [Fact]
    public void ABuildingThatDoesNotExist_IsRefused() =>
        AssertError(Real.Charm with { Buildings = ["cottage", "castle"] }, "'castle'");

    [Fact]
    public void AFlowerCropThatDoesNotExist_IsRefused() => AssertError(Real.Charm with { FlowerCrop = "moonflower" }, "flowerCrop");

    [Fact]
    public void LabelsThatDoNotRise_AreRefused() =>
        AssertError(Real.Charm with { Labels = [new CharmLabelDef("A", 0), new CharmLabelDef("B", 0)] }, "must start above");

    [Fact]
    public void NoLabels_IsRefused() => AssertError(Real.Charm with { Labels = [] }, "labels");

    [Fact]
    public void TheRealFile_IsValid() => Assert.DoesNotContain(ContentValidator.Validate(Real), e => e.StartsWith("charm.json:", StringComparison.Ordinal));
}
