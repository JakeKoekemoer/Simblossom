using Simblossom.Contracts;
using Simblossom.Domain.Calendar;
using Simblossom.Domain.Content;
using Simblossom.Domain.Farming;
using Simblossom.Domain.State;
using Simblossom.Domain.Tips;
using Simblossom.Engine;

namespace Simblossom.Engine.Tests;

/// <summary>The practice farm: an ideal little farm to learn on, apart from the real game.</summary>
public class PracticeFarmTests
{
    private static Farm Practice(string name = "Rowan") => new(PracticeFarm.Create(Farm.Content, NewGame.Create(Farm.Content, new NewGameOptions(1, name, Pronouns: "she", Look: new FarmerLook(Face: "man"))).Player));

    private static IEnumerable<Plot> HomePlots(Farm farm) => farm.State.Fields[NewGame.HomeFieldId].Plots;

    [Fact]
    public void ItCarriesThePlayersNameAndLook_ButIsNamedAsPractice()
    {
        var farm = Practice("Wren");

        Assert.Equal("Wren", farm.State.Player.Name);
        Assert.Equal("man", farm.State.Player.Look.Face);
        Assert.Equal("Practice farm", farm.State.Player.FarmName);
        Assert.True(PracticeFarm.IsPractice(farm.State.Flags));
    }

    [Fact]
    public void TheFieldHasWhatEachLessonNeeds()
    {
        var farm = Practice();
        var plots = HomePlots(farm).ToList();

        Assert.Equal(16, plots.Count);
        Assert.Equal(Farm.Content.Rules.Practice.RipeLettuce, plots.Count(p => p.IsReady(Farm.Content)));
        Assert.Equal(Farm.Content.Rules.Practice.GrowingTurnips, plots.Count(p => p.State == PlotState.Planted && !p.IsReady(Farm.Content)));
        Assert.Equal(Farm.Content.Rules.Practice.ClearedSoil, plots.Count(p => p.State == PlotState.Empty));
        Assert.Equal(16 - Farm.Content.Rules.Practice.RipeLettuce - Farm.Content.Rules.Practice.GrowingTurnips - Farm.Content.Rules.Practice.ClearedSoil, plots.Count(p => p.State == PlotState.Overgrown));
        Assert.All(plots.Where(p => p.IsReady(Farm.Content)), p => Assert.Equal("lettuce", p.Crop!.CropId));
    }

    [Fact]
    public void ARipeLettuce_CanBePickedStraightAway()
    {
        var farm = Practice();

        Assert.True(farm.Do(new HarvestPlot("A1")).Ok);
        Assert.True(farm.State.Inventory.Satchel.Stacks.Any(s => s.ItemId == "lettuce"));
    }

    [Fact]
    public void ThePlayerStartsWithSeedsAndTools_AndRelaxedPace()
    {
        var farm = Practice();

        Assert.True(farm.State.Inventory.SeedCount("lettuce") >= 6);
        Assert.Equal(Pace.Relaxed, farm.State.Pace);
        Assert.Equal(ToolKind.Hoe, farm.State.Tools.Selected);
    }

    [Fact]
    public void NoLotsForSale_AndNoDebris_ClutterTheFarm()
    {
        var real = new Farm();
        var practice = Practice();
        var layout = Layout();

        var realTargets = TargetBuilder.Build(layout, real.State);
        var practiceTargets = TargetBuilder.Build(layout, practice.State);

        Assert.Contains(realTargets, t => t.Id.Kind == TargetId.Lot);
        Assert.DoesNotContain(practiceTargets, t => t.Id.Kind == TargetId.Lot);
        Assert.DoesNotContain(practiceTargets, t => t.Id.Kind == TargetId.Debris);
        Assert.Contains(practiceTargets, t => t.Id.Kind == TargetId.Plot);
        Assert.Contains(practiceTargets, t => t.Id.Kind == TargetId.Building && t.Id.Key == "cottage");
    }

    [Fact]
    public void ThePondAndTheDecorSpots_AreThereToLearnOn_ButNoClutterEither()
    {
        var practice = Practice();
        var targets = TargetBuilder.Build(Layout(), practice.State);

        Assert.Contains(targets, t => t.Id.Kind == TargetId.Pond);
        Assert.Contains(targets, t => t.Id.Kind == TargetId.Decor);
        Assert.Contains(targets, t => t.Id.Kind == TargetId.Bench);
        Assert.DoesNotContain(targets, t => t.Id.Kind == TargetId.Clutter);
    }

    [Fact]
    public void ItStartsOnAFriday_SoTheStoreBuysToday_AndTheMarketOpensAfterOneNight()
    {
        var farm = Practice();

        Assert.Equal(Weekday.Friday, farm.State.Date.Weekday);
        Assert.True(farm.State.Date.IsStoreBuyingDay);
        Assert.False(farm.State.Date.IsMarketDay);
        Assert.Equal(farm.State.Date, farm.State.Forecast.FirstDate);

        farm.Do(new Sleep());

        Assert.Equal(Weekday.Saturday, farm.State.Date.Weekday);
        Assert.True(farm.State.Date.IsMarketDay);
    }

    [Fact]
    public void TheBenchStartsAtTheStumpSeat_SoThereIsAnUpgradeToLearn()
    {
        var farm = Practice();

        Assert.Equal(1, farm.State.Level(Buildings.Bench));
    }

    [Fact]
    public void TheFirstStepsGrants_AreGivenAtTheStart()
    {
        var content = Farm.Content with
        {
            Tutorial = new TutorialDef([new TutorialStepDef("a", "A", "Text.", "next", Grants: [new Simblossom.Domain.Story.EffectDef("coins", Amount: 40)])], []),
        };
        var player = NewGame.Create(content, new NewGameOptions(1, "Rowan")).Player;

        var state = PracticeFarm.Create(content, player);

        Assert.Equal(Farm.Content.Rules.NewFarm.Coins + 40, state.Wallet.Coins);
    }

    [Fact]
    public void ThereIsNoStory_NoScenes_NoOrderSlips_NothingToCarryIntoTheRealGame()
    {
        var farm = Practice();
        foreach (string place in new[] { "farm", "store", "map", "resident.shopkeeper", "journal" }) farm.Session.PlaceOpened(place);
        farm.Do(new Sleep());

        Assert.DoesNotContain(farm.Events, e => e is ScenePending);
        Assert.Null(farm.Session.PendingScene);
        Assert.Equal("Practice farm: learn the basics", farm.Session.CurrentTaskText());
        Assert.False(farm.State.Flags.Keys.Any(k => k.StartsWith("slip.", StringComparison.Ordinal)));
    }

    [Fact]
    public void ASleep_GrowsTheCrops_LikeAnyNight()
    {
        var farm = Practice();
        int before = HomePlots(farm).First(p => p.Crop?.CropId == "turnip").Crop!.Progress;

        farm.Do(new Sleep());

        Assert.True(HomePlots(farm).First(p => p.Crop?.CropId == "turnip").Crop!.Progress > before);
    }

    [Fact]
    public void ItIsTheSameFarmEveryTime()
    {
        Assert.Equal(NightRunner.Digest(Practice().State), NightRunner.Digest(Practice().State));
    }

    [Fact]
    public void ItNeverMarksTheRealGameAsPracticeOrPending()
    {
        var real = NewGame.Create(Farm.Content, new NewGameOptions(77, "Rowan", StartChapter: 0));

        Assert.False(PracticeFarm.IsPractice(real.Flags));
        Assert.Equal(1, real.Flags[TutorialService.PendingFlag]);
        Assert.False(real.Flags.ContainsKey(TutorialService.StepFlag));
    }

    private static Simblossom.Contracts.FarmLayout Layout() => Simblossom.Infrastructure.Content.FarmLayoutLoader.Load(Simblossom.Infrastructure.Content.DirectoryContentSource.ForRepo());
}
