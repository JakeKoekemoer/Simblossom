using Simblossom.Domain.Charm;

namespace Simblossom.Domain.Tests.Charm;

/// <summary>SB-17: the charm score, recomputed from the farm every time it is needed (never a running total).</summary>
public class CharmServiceTests
{
    private static readonly CharmRules Rules = TestContent.Real.Charm;

    private static CharmInput Empty() => new(
        OvergrownPlots: 0, DebrisSpots: 0, ClutterPenalty: 0,
        BuildingLevels: new Dictionary<string, int>(), FenceLevels: [], LotBuildings: [],
        FlowersInBloom: 0, OrchardInBlossom: false, DecorationValue: 0, SpecialValue: 0);

    private static CharmResult Compute(CharmInput input) => CharmService.Compute(input, Rules);

    private static int Line(CharmResult r, string name) => r.Lines.Single(l => l.Name == name).Value;

    [Fact]
    public void ABareFarmWithNothingWrongScoresZero_AndIsPlain()
    {
        var r = Compute(Empty());
        Assert.Equal(0, r.Score);
        Assert.Equal("Plain", r.Label);
        Assert.Equal(1000, r.MultiplierPerMille);
        Assert.Equal(0, r.Percent);
    }

    [Fact]
    public void TheBreakdownNamesSevenLines_InOrder()
    {
        var r = Compute(Empty());
        Assert.Equal(["Clutter", "Overgrown plots", "Buildings", "Fences", "Decorations", "Flowers", "Special"], r.Lines.Select(l => l.Name));
    }

    [Fact]
    public void EachOvergrownPlotCostsOne() => Assert.Equal(-16, Line(Compute(Empty() with { OvergrownPlots = 16 }), "Overgrown plots"));

    [Fact]
    public void EachDebrisSpotCostsTwo_AndCountsAsClutter()
    {
        var r = Compute(Empty() with { DebrisSpots = 8 });
        Assert.Equal(-16, Line(r, "Clutter"));
        Assert.Equal(-16, r.Score);
    }

    [Fact]
    public void ClutterPenaltiesAreAddedAsGiven() => Assert.Equal(-68, Line(Compute(Empty() with { ClutterPenalty = -68 }), "Clutter"));

    [Fact]
    public void Buildings_GiveThreePerLevelAboveOne_ForTheFourBuildingsThatCount()
    {
        var levels = new Dictionary<string, int> { ["cottage"] = 3, ["shed"] = 2, ["greenhouse"] = 1, ["coop"] = 4, ["store"] = 5 };
        Assert.Equal(3 * (2 + 1 + 0 + 3), Line(Compute(Empty() with { BuildingLevels = levels }), "Buildings"));
    }

    [Fact]
    public void LotBuildings_AddTheirOwnValues_ToTheBuildingsLine()
    {
        var r = Compute(Empty() with { LotBuildings = ["orchard", "hives", "stand", "polytunnel", "shed", "hutch"] });
        Assert.Equal(8 + 4 + 3 + 2 + 1 + 2, Line(r, "Buildings"));
    }

    [Fact]
    public void Fences_GiveOnePerLevelAboveOne_ForEveryField() => Assert.Equal(0 + 2 + 4, Line(Compute(Empty() with { FenceLevels = [1, 3, 5] }), "Fences"));

    [Fact]
    public void Flowers_GiveOneEach_UpToTen()
    {
        Assert.Equal(4, Line(Compute(Empty() with { FlowersInBloom = 4 }), "Flowers"));
        Assert.Equal(10, Line(Compute(Empty() with { FlowersInBloom = 25 }), "Flowers"));
    }

    [Fact]
    public void SpringOrchardBlossom_AddsTwoToTheFlowers() => Assert.Equal(2, Line(Compute(Empty() with { OrchardInBlossom = true }), "Flowers"));

    [Fact]
    public void DecorationsAndSpecialItems_AreAddedAsGiven()
    {
        var r = Compute(Empty() with { DecorationValue = 18, SpecialValue = 10 });
        Assert.Equal(18, Line(r, "Decorations"));
        Assert.Equal(10, Line(r, "Special"));
        Assert.Equal(28, r.Score);
    }

    [Theory]
    [InlineData(-100, "Neglected")]
    [InlineData(-61, "Neglected")]
    [InlineData(-60, "Neglected")]
    [InlineData(-59, "Untidy")]
    [InlineData(-20, "Untidy")]
    [InlineData(-19, "Plain")]
    [InlineData(19, "Plain")]
    [InlineData(20, "Tidy")]
    [InlineData(59, "Tidy")]
    [InlineData(60, "Lovely")]
    [InlineData(99, "Lovely")]
    [InlineData(100, "Charming")]
    [InlineData(250, "Charming")]
    public void LabelsChangeAtEveryEdge(int score, string label) => Assert.Equal(label, Compute(Empty() with { DecorationValue = score }).Label);

    [Theory]
    [InlineData(-300, 800)]
    [InlineData(-100, 800)]
    [InlineData(-45, 910)]
    [InlineData(0, 1000)]
    [InlineData(30, 1060)]
    [InlineData(100, 1200)]
    [InlineData(400, 1200)]
    public void TheMultiplierIsClampedToPlusOrMinusOneHundred(int score, int perMille) => Assert.Equal(perMille, Compute(Empty() with { DecorationValue = score }).MultiplierPerMille);

    [Theory]
    [InlineData(-45, -9)]
    [InlineData(-100, -20)]
    [InlineData(30, 6)]
    [InlineData(3, 1)]
    [InlineData(-3, -1)]
    [InlineData(2, 0)]
    [InlineData(100, 20)]
    public void ThePercentIsShownAsASignedWholeNumber_RoundedAwayFromZero(int score, int percent) => Assert.Equal(percent, Compute(Empty() with { DecorationValue = score }).Percent);

    [Fact]
    public void ToNextLabel_SaysHowManyPointsAreLeft()
    {
        var r = Compute(Empty() with { DecorationValue = 8 });
        Assert.Equal(12, r.ToNext);
        Assert.Equal("Tidy", r.NextLabel);
    }

    [Fact]
    public void AtTheTopLabel_ThereIsNothingNext()
    {
        var r = Compute(Empty() with { DecorationValue = 100 });
        Assert.Null(r.ToNext);
        Assert.Null(r.NextLabel);
    }

    [Fact]
    public void TheContent_HasSixLabels_WithRisingThresholds()
    {
        Assert.Equal(6, Rules.Labels.Count);
        for (int i = 1; i < Rules.Labels.Count; i++) Assert.True(Rules.Labels[i].Min > Rules.Labels[i - 1].Min);
    }

    [Fact]
    public void TheContent_PenaltiesAreNotPositive_AndBonusesAreNotNegative()
    {
        Assert.True(Rules.OvergrownPlot <= 0);
        Assert.True(Rules.Debris <= 0);
        Assert.True(Rules.BuildingPerLevel >= 0 && Rules.FencePerLevel >= 0 && Rules.FlowerPerPlot >= 0 && Rules.OrchardBlossom >= 0);
        Assert.All(Rules.LotBuildings.Values, v => Assert.True(v >= 0));
    }
}
