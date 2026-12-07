using Simblossom.Contracts;
using Simblossom.Infrastructure.Content;
using Simblossom.Infrastructure.Tuning;

namespace Simblossom.Infrastructure.Tests.Tuning;

/// <summary>The player's own numbers over the loaded content (Appendix B30).</summary>
public class TunerTests
{
    private static readonly DirectoryContentSource Source = DirectoryContentSource.ForRepo();

    private static Tuner New(TuningProfile? profile = null) => new(Source, profile ?? new TuningProfile());

    private static TunableNumber Number(Tuner t, string key) => t.Numbers.Single(n => n.Key == key);

    private const string CarrotSeed = "crops.json:crops[carrot].seedCost";

    [Fact]
    public void WithStandardValues_EveryFileIsExactlyTheOneInTheGame()
    {
        var tuned = New().Source;

        foreach (string file in Directory.EnumerateFiles(Source.Folder, "*.json", SearchOption.AllDirectories))
        {
            string name = Path.GetRelativePath(Source.Folder, file).Replace(Path.DirectorySeparatorChar, '/');
            using var stream = tuned.Open(name)!;
            using var copy = new MemoryStream();
            stream.CopyTo(copy);
            Assert.True(File.ReadAllBytes(file).AsSpan().SequenceEqual(copy.ToArray()), name + " was rewritten");
        }
    }

    [Fact]
    public void EveryNumberInTheContent_IsOnTheList_OrNamedAsNotEditable()
    {
        var missing = New().Unlisted().ToList();

        Assert.True(missing.Count == 0, "Not covered by tuning-rules.json:\n" + string.Join("\n", missing));
    }

    [Fact]
    public void EveryNumber_HasAName_AKnownGroup_AndLimitsThatHoldItsStandardValue()
    {
        var tuner = New();

        Assert.True(tuner.Numbers.Count > 500, $"only {tuner.Numbers.Count}");
        Assert.Equal(tuner.Numbers.Count, tuner.Numbers.Select(n => n.Key).Distinct().Count());
        Assert.All(tuner.Numbers, n =>
        {
            Assert.Contains(n.Group, tuner.Groups);
            Assert.DoesNotContain("{", n.Name);
            Assert.True(n.Min <= n.Standard && n.Standard <= n.Max, $"{n.Key}: {n.Standard} outside {n.Min}..{n.Max}");
            Assert.True(n.Step > 0);
        });
    }

    [Fact]
    public void ThereAreTenDials()
    {
        var tuner = New();

        Assert.Equal(["Rare fish", "Rainy days", "Market buyers", "Selling prices", "Buying and building costs", "Growth speed", "Stamina use", "Storage space", "Friendship gain", "Quest rewards"],
            tuner.Dials.Select(d => d.Name));
        Assert.All(tuner.Dials, d => Assert.Contains(tuner.Numbers, n => n.Dial == d.Id));
    }

    [Theory]
    [InlineData(25)]
    [InlineData(50)]
    [InlineData(200)]
    [InlineData(400)]
    public void EveryDial_AloneAndAllTogether_LeavesAGameThatLoads(int percent)
    {
        var all = New();
        foreach (var dial in all.Dials)
        {
            var alone = New().SetDial(dial.Id, percent);
            Assert.True(alone.Ok, $"{dial.Name} {percent}: {alone.Reason}");
            var together = all.SetDial(dial.Id, percent);
            Assert.True(together.Ok, $"{dial.Name} {percent} (with the others): {together.Reason}");
        }
    }

    [Fact]
    public void ADial_MultipliesHandEditedValuesToo()
    {
        var tuner = New();
        Assert.True(tuner.SetValue(CarrotSeed, 20).Ok);

        tuner.SetDial("costs", 200);

        Assert.Equal(40, tuner.Value(CarrotSeed));
        Assert.Equal(40, tuner.Content.Crop("carrot").SeedCost);
    }

    [Fact]
    public void GrowthSpeed_ShortensTheDays()
    {
        var tuner = New();
        int days = tuner.Content.Crop("pumpkin").GrowthDays;

        tuner.SetDial("growth", 200);

        Assert.Equal((int)Math.Round(days / 2.0, MidpointRounding.AwayFromZero), tuner.Content.Crop("pumpkin").GrowthDays);
    }

    [Fact]
    public void AValue_IsKeptInsideItsLimits()
    {
        var tuner = New();
        var number = Number(tuner, CarrotSeed);

        tuner.SetValue(CarrotSeed, 999999);
        Assert.Equal(number.Max, tuner.Value(CarrotSeed));

        tuner.SetValue(CarrotSeed, -5);
        Assert.Equal(number.Min, tuner.Value(CarrotSeed));
    }

    [Fact]
    public void AChangeTheGameCannotLiveWith_IsRefusedInWords_AndNothingMoves()
    {
        var tuner = New();
        const string Market = "crops.json:crops[carrot].marketBase";
        double before = tuner.Value(Market);

        var result = tuner.SetValue(Market, 1);   // the market would then pay less than the store

        Assert.False(result.Ok);
        Assert.False(string.IsNullOrWhiteSpace(result.Reason));
        Assert.DoesNotContain(".json", result.Reason);
        Assert.Equal(before, tuner.Value(Market));
        Assert.False(tuner.IsChanged(Market));
    }

    [Fact]
    public void WeatherShares_AlwaysAddUp()
    {
        var tuner = New();

        Assert.True(tuner.SetValue("weather.json:seasons.Spring.rain", 70).Ok);

        var spring = tuner.Content.Weather.Seasons[Simblossom.Domain.Calendar.Season.Spring];
        Assert.Equal(70, spring.Rain);
        Assert.Equal(100, spring.Sunny + spring.Cloudy + spring.Rain);
    }

    [Fact]
    public void RareFish_MovesOnlyTheRareTiers_AndTheWeightsStillAddUp()
    {
        var tuner = New();

        tuner.SetDial("fish", 200);

        var weights = tuner.Content.Fish.TierWeights;
        Assert.Equal(1000, weights.Values.Sum());
        Assert.Equal(200, weights[Simblossom.Domain.Fishing.FishTier.Rare]);
        Assert.Equal(36, weights[Simblossom.Domain.Fishing.FishTier.VeryRare]);
    }

    [Fact]
    public void LandPrices_AreOnTheListToo()
    {
        var tuner = New();

        Assert.True(tuner.SetValue("farm-layout.json:lots[east].price", 700).Ok);

        Assert.Equal(700, tuner.Layout.Lots.Single(l => l.Key == "east").Price);
    }

    [Fact]
    public void OneRow_OneGroup_OrEverything_CanBeReset()
    {
        var tuner = New();
        const string Lettuce = "crops.json:crops[lettuce].seedCost", Walk = "game-rules.json:feel.walkSpeed";
        tuner.SetValue(CarrotSeed, 30);
        tuner.SetValue(Lettuce, 30);
        tuner.SetValue(Walk, 300);
        tuner.SetDial("rain", 150);

        tuner.Reset(CarrotSeed);
        Assert.False(tuner.IsChanged(CarrotSeed));
        Assert.True(tuner.IsChanged(Lettuce));

        tuner.ResetGroup(Number(tuner, Lettuce).Group);
        Assert.False(tuner.IsChanged(Lettuce));
        Assert.True(tuner.IsChanged(Walk));

        tuner.ResetAll();
        Assert.False(tuner.IsChanged(Walk));
        Assert.Equal(100, tuner.Dial("rain"));
        Assert.True(tuner.Profile.IsStandard);
    }

    [Fact]
    public void Dials_StepThroughTheNineSettings()
    {
        Assert.Equal([25, 50, 75, 100, 125, 150, 200, 300, 400], TuningProfile.DialSteps);
        var tuner = New();

        tuner.StepDial("costs", 1);
        Assert.Equal(125, tuner.Dial("costs"));
        tuner.StepDial("costs", -2);
        Assert.Equal(75, tuner.Dial("costs"));
        tuner.StepDial("costs", -10);
        Assert.Equal(25, tuner.Dial("costs"));
    }

    [Fact]
    public void TheNumbers_AreKeptWithThePhone_AndADamagedFileMeansStandard()
    {
        string folder = Directory.CreateTempSubdirectory().FullName;
        var tuner = New(new TuningStore(folder).Load());
        tuner.SetValue(CarrotSeed, 30);
        tuner.SetDial("rain", 150);
        new TuningStore(folder).Save(tuner.Profile);

        var again = New(new TuningStore(folder).Load());
        Assert.Equal(30, again.Value(CarrotSeed));
        Assert.Equal(150, again.Dial("rain"));

        File.WriteAllText(Path.Combine(folder, "tuning.json"), "{ nonsense");
        Assert.True(new TuningStore(folder).Load().IsStandard);
    }

    [Fact]
    public void KeptNumbersThatNoLongerFit_AreLeftOut_RatherThanBreakingTheGame()
    {
        var profile = new TuningProfile();
        profile.Values["crops.json:crops[carrot].marketBase"] = 1;
        profile.Values["crops.json:crops[gone].seedCost"] = 5;

        var tuner = New(profile);

        Assert.True(tuner.Profile.IsStandard);
        Assert.True(tuner.Content.Crop("carrot").MarketBase > 1);
    }
}
