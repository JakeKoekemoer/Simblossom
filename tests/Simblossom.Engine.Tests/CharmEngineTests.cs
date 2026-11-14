using Simblossom.Contracts;
using Simblossom.Domain.Farming;
using Simblossom.Infrastructure.Content;

namespace Simblossom.Engine.Tests;

/// <summary>SB-17: the engine reads the farm's charm from its state, publishes it in the HUD snapshot and says when the label changes.</summary>
public class CharmEngineTests
{
    private static FarmLayout Layout() => FarmLayoutLoader.Load(DirectoryContentSource.ForRepo());

    private static Farm NewFarmWithWorld()
    {
        var farm = new Farm();
        farm.Session.AttachWorld(Layout());
        return farm;
    }

    [Fact]
    public void ANewFarm_StartsAtMinusOneHundred_SixteenPlotsEightDebrisSpotsTwelveClutterSpots()
    {
        var farm = NewFarmWithWorld();
        var charm = farm.Session.Charm;
        Assert.Equal(-16, charm.Lines.Single(l => l.Name == "Overgrown plots").Value);
        Assert.Equal(-16 - 68, charm.Lines.Single(l => l.Name == "Clutter").Value); // 8 debris spots at -2, 12 clutter spots at -68
        Assert.Equal(-100, charm.Score);
        Assert.Equal("Neglected", charm.Label);
    }

    [Fact]
    public void TheHudSnapshot_CarriesTheCharm()
    {
        var farm = NewFarmWithWorld();
        var hud = farm.Session.Snapshot.Hud.Charm;
        Assert.Equal(farm.Session.Charm.Score, hud.Score);
        Assert.Equal("Neglected", hud.Label);
        Assert.Equal(-20, hud.Percent);
        Assert.Equal(7, hud.Lines.Count);
        Assert.Equal(farm.Session.Charm.ToNext, hud.ToNext);
    }

    [Fact]
    public void ClearingAPlot_RaisesTheScoreByOne()
    {
        var farm = NewFarmWithWorld();
        int before = farm.Session.Charm.Score;
        var plot = farm.State.AllPlots().First(p => p.Plot.State == PlotState.Overgrown).Plot;
        Assert.True(farm.Do(new ClearPlot(plot.Id)).Ok);
        Assert.Equal(before + 1, farm.Session.Charm.Score);
    }

    [Fact]
    public void ClearingADebrisSpot_RaisesTheScoreByTwo()
    {
        var farm = NewFarmWithWorld();
        int before = farm.Session.Charm.Score;
        farm.State.ClearedDebris.Add(Layout().Debris[0].Id);
        farm.Session.Touch();
        Assert.Equal(before + 2, farm.Session.Charm.Score);
    }

    [Fact]
    public void TheCharmIsReadFromTheStateEachTime_NotKeptAsATotal()
    {
        var farm = NewFarmWithWorld();
        int before = farm.Session.Charm.Score;
        farm.State.BuildingLevels["cottage"] = 3;
        farm.State.Fields.Values.First().FenceLevel = 4;
        farm.Session.Touch();
        Assert.Equal(before + 6 + 3, farm.Session.Charm.Score);
        farm.State.BuildingLevels["cottage"] = 1;
        farm.State.Fields.Values.First().FenceLevel = 1;
        farm.Session.Touch();
        Assert.Equal(before, farm.Session.Charm.Score);
    }

    [Fact]
    public void WhenTheLabelImproves_CharmChangedSaysSo()
    {
        var farm = NewFarmWithWorld();
        _ = farm.Session.Snapshot; // the label so far is known
        farm.State.BuildingLevels["cottage"] = 8; // +21: Neglected (-100) to Neglected (-79)? no: -79 is Untidy
        farm.State.BuildingLevels["shed"] = 8;     // +21 more: -58, Untidy
        farm.Session.Touch();
        var changed = farm.Last<CharmChanged>();
        Assert.Equal("Neglected", changed.OldLabel);
        Assert.Equal("Untidy", changed.NewLabel);
        Assert.True(changed.Improved);
    }

    [Fact]
    public void WhenTheLabelDoesNotChange_NothingIsRaised()
    {
        var farm = NewFarmWithWorld();
        _ = farm.Session.Snapshot;
        farm.State.BuildingLevels["cottage"] = 2; // +3, still Neglected
        farm.Session.Touch();
        Assert.Empty(farm.Events.OfType<CharmChanged>());
    }

    [Fact]
    public void AFlowerPlotInBloom_AddsToTheFlowers()
    {
        var farm = NewFarmWithWorld();
        var plot = farm.State.AllPlots().First().Plot;
        plot.State = PlotState.Planted;
        plot.Crop = new CropInstance { CropId = "sunflower", Progress = Farm.Content.Crop("sunflower").GrowthDays };
        farm.Session.Touch();
        Assert.Equal(1, farm.Session.Charm.Lines.Single(l => l.Name == "Flowers").Value);
    }

    [Fact]
    public void ASunflowerStillYoung_AddsNothing()
    {
        var farm = NewFarmWithWorld();
        var plot = farm.State.AllPlots().First().Plot;
        plot.State = PlotState.Planted;
        plot.Crop = new CropInstance { CropId = "sunflower", Progress = 0 };
        farm.Session.Touch();
        Assert.Equal(0, farm.Session.Charm.Lines.Single(l => l.Name == "Flowers").Value);
    }
}
