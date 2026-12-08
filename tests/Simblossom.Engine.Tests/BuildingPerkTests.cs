using Simblossom.Contracts;
using Simblossom.Domain.Calendar;
using Simblossom.Domain.Content;
using Simblossom.Domain.Inventory;
using Simblossom.Domain.State;

namespace Simblossom.Engine.Tests;

public class StoreAndDepotPerkTests
{
    private const string SignRow = "The co-op sign is up: one more heart with every neighbour.";

    [Theory]
    [InlineData(4, "shopkeeper", 20)]
    [InlineData(5, "shopkeeper", 40)]
    [InlineData(5, "cafe_owner", 20)] // outside the café, not at the store
    public void ChattingAtTheStore_CountsDouble_AtTheHeartOfTheVillage(int store, string resident, int points)
    {
        var farm = new Farm();
        farm.State.BuildingLevels[Buildings.Store] = store;

        farm.Do(new ChatWith(resident));

        Assert.Equal(points, farm.State.Resident(resident).Points);
    }

    [Fact]
    public void TheCoopSign_WarmsEveryNeighbour_Once()
    {
        var farm = new Farm();
        farm.State.BuildingLevels[Buildings.Depot] = 4;

        farm.Do(new Sleep());

        Assert.All(Farm.Content.Residents.Keys, id => Assert.Equal(100, farm.State.Resident(id).Points));
        Assert.Contains(farm.Session.LastMorningSummary!.Rows, r => r.Text == SignRow);

        farm.Do(new Sleep());

        Assert.Equal(100, farm.State.Resident("shopkeeper").Points);
        Assert.DoesNotContain(farm.Session.LastMorningSummary!.Rows, r => r.Text == SignRow);
    }

    private static Farm Hall(Weekday day, int depot, int ending)
    {
        var farm = new Farm();
        farm.State.Flags[GameSession.ChapterFlag] = 5;
        farm.State.Flags[GameSession.EndingFlag] = ending;
        farm.State.BuildingLevels[Buildings.Depot] = depot;
        while (farm.State.Date.Weekday != day) farm.State.Date = farm.State.Date.Next();
        return farm;
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void OnMeetingDay_EveryNeighbourIsAtTheCoopHall_AfterEitherEnding(int ending)
    {
        var farm = Hall(Weekday.Wednesday, depot: 5, ending);

        Assert.True(farm.Session.MeetingToday);
        Assert.All(farm.Session.BuildVillage().Residents, r => Assert.Equal("depot", r.PlaceKey));
    }

    [Theory]
    [InlineData(Weekday.Thursday, 5, 2)]
    [InlineData(Weekday.Wednesday, 4, 2)]
    [InlineData(Weekday.Wednesday, 5, 0)]
    public void NoMeeting_OnOtherDays_WithoutTheHall_OrBeforeAnEnding(Weekday day, int depot, int ending)
    {
        var farm = Hall(day, depot, ending);

        Assert.False(farm.Session.MeetingToday);
        Assert.Equal("store", farm.Session.BuildVillage().Residents.Single(r => r.Id == "shopkeeper").PlaceKey);
    }
}

/// <summary>The neighbours' produce beside yours (Appendix B18, C9).</summary>
public class NeighbourProduceTests
{
    private static (Farm Farm, MarketReport Report) Market(int stall, int chapter, int ending = 0)
    {
        var farm = new Farm();
        farm.State.BuildingLevels[Buildings.Stall] = stall;
        farm.State.Flags[GameSession.ChapterFlag] = chapter;
        farm.State.Flags[GameSession.EndingFlag] = ending;
        while (farm.State.Date.Weekday != Weekday.Saturday) farm.State.Date = farm.State.Date.Next();
        InventoryService.Add(farm.State.Inventory, "lettuce", Quality.Standard, 20);
        Assert.True(farm.Do(new StallPut("lettuce", QualityLevel.Standard, 20)).Ok);
        Assert.True(farm.Do(new OpenStall()).Ok);
        return (farm, farm.Last<MarketOpened>().Report);
    }

    [Theory]
    [InlineData(5, 3, 0)]
    [InlineData(1, 5, 2)] // the cooperative ending, whatever the stall
    public void NeighboursSellBesideYou_AndYouEarnACommission(int stall, int chapter, int ending)
    {
        var (farm, report) = Market(stall, chapter, ending);

        Assert.StartsWith("Neighbours' produce: sold ", report.Neighbours);
        Assert.True(report.Commission > 0);
        Assert.Equal(report.Rows.Sum(r => r.Coins) + report.Commission, report.Takings);
        Assert.Equal(150 + report.Takings, farm.State.Wallet.Coins);
        Assert.Single(report.Rows); // their goods are not yours: no stall space, nothing goes back to your shed
    }

    [Theory]
    [InlineData(4, 3, 0)]
    [InlineData(5, 2, 0)]
    [InlineData(1, 5, 1)]
    public void NoNeighbours_BeforeTheCoveredMarket_BeforeChapterThree_OrAfterTheCommercialEnding(int stall, int chapter, int ending)
    {
        var (_, report) = Market(stall, chapter, ending);

        Assert.Equal("", report.Neighbours);
        Assert.Equal(0, report.Commission);
    }

    [Fact]
    public void TheNeighbours_TakeNoneOfYourCustomers()
    {
        var (_, alone) = Market(1, 5);
        var (_, together) = Market(1, 5, ending: 2);

        Assert.Equal(alone.Visitors, together.Visitors);
        Assert.Equal(alone.Rows, together.Rows);
    }
}

/// <summary>What the upgrade screen promises, the farm does (Appendix B17).</summary>
public class FarmhousePerkTests
{
    private const string CompostRow = "The kitchen garden left you 1 compost.";
    private const string SupperRow = "Harvest supper at the farmhouse: one more heart with everyone you've met.";

    /// <summary>A farm on the evening before the next day that matches.</summary>
    private static Farm Before(Func<GameDate, bool> morning, int farmhouse)
    {
        var farm = new Farm();
        farm.State.BuildingLevels[Buildings.Farmhouse] = farmhouse;
        while (!morning(farm.State.Date.Next())) farm.State.Date = farm.State.Date.Next();
        return farm;
    }

    private static bool Said(Farm farm, string text) => farm.Session.LastMorningSummary!.Rows.Any(r => r.Text == text);

    [Fact]
    public void TheKitchenGarden_LeavesACompost_OnMondayMorning()
    {
        var farm = Before(d => d.Weekday == Weekday.Monday, farmhouse: 5);

        farm.Do(new Sleep());

        Assert.Equal(1, farm.State.Inventory.Storage.Count("compost", Quality.Standard));
        Assert.True(Said(farm, CompostRow));
    }

    [Theory]
    [InlineData(4, Weekday.Monday)]
    [InlineData(5, Weekday.Tuesday)]
    public void NoCompost_BeforeTheFarmstead_OrOnOtherDays(int farmhouse, Weekday day)
    {
        var farm = Before(d => d.Weekday == day, farmhouse);

        farm.Do(new Sleep());

        Assert.Equal(0, farm.State.Inventory.CountEverywhere("compost"));
        Assert.False(Said(farm, CompostRow));
    }

    [Fact]
    public void WithTheShedAndSatchelFull_TheCompostIsLeft_AndTheMorningSaysSo()
    {
        var farm = Before(d => d.Weekday == Weekday.Monday, farmhouse: 5);
        farm.State.Inventory.Storage.AddUpTo("stone", Quality.Standard, 10_000);
        farm.State.Inventory.Satchel.AddUpTo("stone", Quality.Standard, 10_000);

        farm.Do(new Sleep());

        Assert.Equal(0, farm.State.Inventory.CountEverywhere("compost"));
        Assert.True(Said(farm, "The kitchen garden has compost, but there is no room for it."));
    }

    [Fact]
    public void TheHarvestSupper_WarmsEveryoneMet_WhenASeasonBegins()
    {
        var farm = Before(d => d.IsFirstDayOfSeason, farmhouse: 9);
        farm.State.Resident("shopkeeper").Met = true;
        farm.State.Resident("shopkeeper").Points = 50;

        farm.Do(new Sleep());

        Assert.Equal(150, farm.State.Resident("shopkeeper").Points);
        Assert.Equal(0, farm.State.Resident("cafe_owner").Points);
        Assert.True(Said(farm, SupperRow));
    }

    [Theory]
    [InlineData(8, true)]
    [InlineData(9, false)]
    public void NoSupper_BeforeTheGrandFarmhouse_OrInsideASeason(int farmhouse, bool newSeason)
    {
        var farm = Before(d => d.IsFirstDayOfSeason == newSeason, farmhouse);
        farm.State.Resident("shopkeeper").Met = true;

        farm.Do(new Sleep());

        Assert.Equal(0, farm.State.Resident("shopkeeper").Points);
        Assert.False(Said(farm, SupperRow));
    }
}
