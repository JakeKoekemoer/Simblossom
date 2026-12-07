using Simblossom.Contracts;
using Simblossom.Domain.State;
using Simblossom.Domain.Story;
using Simblossom.Domain.Village;

namespace Simblossom.Engine.Tests.Movement;

/// <summary>The four parcels across the river (SPEC 23.16, Appendix B27).</summary>
public class ParcelTests
{
    private static WalkingFarm Ready(bool bridge = true, int stars = 0, int coins = 20000)
    {
        var w = new WalkingFarm();
        w.Farm.State.Flags[StoryService.ChapterFlag] = 2;
        w.Farm.State.Flags[InnService.StarsFlag] = stars;
        w.Farm.State.BuildingLevels[Buildings.Footbridge] = bridge ? 2 : 1;
        w.Farm.State.Wallet.Coins = coins;
        w.World.Rebuild(w.Farm.State);
        w.Session.Touch();
        return w;
    }

    [Theory]
    [InlineData("river")]
    [InlineData("ford")]
    public void NothingAcrossTheRiver_CanBeBought_WithTheBridgeBroken(string lot)
    {
        var w = Ready(bridge: false);

        var result = w.Farm.Do(new BuyLand(lot));

        Assert.False(result.Ok);
        Assert.Equal("Mend the footbridge first.", result.Reason);
        Assert.Equal(20000, w.Farm.State.Wallet.Coins);
    }

    [Theory]
    [InlineData("river", 0, 2500)]
    [InlineData("ford", 0, 3500)]
    [InlineData("hillside", 10, 5000)]
    [InlineData("longacre", 20, 7500)]
    public void EachParcel_SellsForItsPrice_WithEnoughStars(string lot, int stars, int price)
    {
        var w = Ready(stars: stars);

        var result = w.Farm.Do(new BuyLand(lot));

        Assert.True(result.Ok, result.Reason);
        Assert.Equal(20000 - price, w.Farm.State.Wallet.Coins);
    }

    [Theory]
    [InlineData("hillside", 9, "Cook for the valley and they'll sell you the hillside.")]
    [InlineData("longacre", 19, "Long acre goes to a name the valley knows.")]
    public void TheLastTwo_WaitForStars_AndSaySo(string lot, int stars, string words)
    {
        var w = Ready(stars: stars);

        var result = w.Farm.Do(new BuyLand(lot));

        Assert.False(result.Ok);
        Assert.Equal(words, result.Reason);
        Assert.Equal(words, w.Session.LandBlocker(lot));
    }

    [Fact]
    public void FarmLandOnABoughtParcel_IsAFieldWithAHedgerow_OnceTheClutterIsGone()
    {
        var w = Ready();
        w.Farm.Do(new BuyLand("river"));
        Assert.False(w.Farm.Do(new BuildOnLot("river", "farmland")).Ok);
        foreach (var spot in WalkingFarm.Layout.ClutterSpots.Where(s => s.Lot == "river"))
            w.Farm.State.ClearedClutter.Add(spot.Id);
        w.World.Rebuild(w.Farm.State);

        var result = w.Farm.Do(new BuildOnLot("river", "farmland"));

        Assert.True(result.Ok, result.Reason);
        Assert.Equal(12, w.Farm.State.Fields["river"].Plots.Count);
        Assert.Equal(1, w.Farm.State.Fields["river"].FenceLevel);
        Assert.True(w.World.Gates.ContainsKey("river"));
    }
}
