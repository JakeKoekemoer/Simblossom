using Simblossom.Contracts;
using Simblossom.Domain.Calendar;
using Simblossom.Domain.Content;
using Simblossom.Domain.State;

namespace Simblossom.Engine.Tests;

/// <summary>Picked produce of out-of-season crops at the store (SPEC 23.20, Appendix B9).</summary>
public class OffSeasonProduceTests
{
    private static GameSession Shop(Season season, int storeLevel = 1)
    {
        var state = NewGame.Create(Farm.Content, new NewGameOptions(2026, "Rowan"));
        state.Date = GameDate.Start.AddDays((int)season * GameDate.DaysPerSeason);
        state.BuildingLevels[Buildings.Store] = storeLevel;
        state.Wallet.Coins = 10000;
        state.Inventory.Satchel.Restore([]);
        return new GameSession(state, Farm.Content);
    }

    private static string[] Offered(GameSession s) => s.BuildProduceShelf().Select(i => i.Id).Order(StringComparer.Ordinal).ToArray();

    private static string[] OutOfSeason(Season season, int storeLevel) => Farm.Content.Crops.Values
        .Where(c => !c.InSeason(season) && c.StoreLevel <= storeLevel).Select(c => c.Id).Order(StringComparer.Ordinal).ToArray();

    [Fact]
    public void TheShopSellsWhatIsOutOfSeason_FromItsUsualRange()
    {
        Assert.Equal(["carrot", "lettuce", "potato", "turnip"], Offered(Shop(Season.Summer)));
        var wide = Shop(Season.Winter, storeLevel: 2);
        Assert.Equal(OutOfSeason(Season.Winter, 2), Offered(wide));
        Assert.Equal(10, Farm.Content.Crops.Count);
    }

    [Fact]
    public void ItCostsTwiceWhatTheStorePays_AndArrivesStandard()
    {
        var s = Shop(Season.Summer);
        int price = Farm.Content.Crop("lettuce").Wholesale * 2;
        Assert.Equal(price, s.BuildProduceShelf().Single(i => i.Id == "lettuce").Price);

        var result = s.Execute(new BuyItems([new BasketEntry("lettuce", false, 3)]));

        Assert.True(result.Ok, result.Reason);
        Assert.Equal(10000 - 3 * price, s.State.Wallet.Coins);
        Assert.Equal(3, s.State.Inventory.Satchel.Count("lettuce", Quality.Standard));
    }

    [Fact]
    public void ACropInSeason_IsNotSoldPicked()
    {
        var s = Shop(Season.Spring);

        Assert.DoesNotContain("lettuce", Offered(s));
        Assert.False(s.Execute(new BuyItems([new BasketEntry("lettuce", false, 1)])).Ok);
    }
}
