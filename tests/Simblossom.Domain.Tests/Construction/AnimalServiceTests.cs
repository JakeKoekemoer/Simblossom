using Simblossom.Domain.Calendar;
using Simblossom.Domain.Construction;
using Simblossom.Domain.Content;
using Simblossom.Domain.Economy;
using Simblossom.Domain.Farming;
using Simblossom.Domain.Inventory;
using Simblossom.Domain.Rng;
using Simblossom.Domain.State;

namespace Simblossom.Domain.Tests.Construction;

public class AnimalServiceTests
{
    private static readonly GameContent Content = TestContent.Real;

    private static GameState NewState()
    {
        var state = new GameState
        {
            Seed = 1,
            Rng = RngStreams.FromSeed(1),
            Forecast = Forecast.Create(GameDate.Start, Content.Weather, Pcg32.Seeded(1, 1)),
            Player = new PlayerState { Stamina = new Domain.Player.Stamina(100, 100) },
            Inventory = new PlayerInventory(40, 500),
            Wallet = new Wallet(0),
        };
        foreach (string b in Buildings.All) state.BuildingLevels[b] = 1;
        return state;
    }

    private static GameState WithHens(int coop = 1)
    {
        var s = NewState();
        s.BuildingLevels["coop"] = coop;
        s.Flags["hens.arrived"] = 1;
        return s;
    }

    [Theory]
    [InlineData(1, 0, 1)]
    [InlineData(2, 0, 2)]
    [InlineData(3, 0, 4)]
    [InlineData(4, 0, 4)]
    [InlineData(5, 0, 4)]
    [InlineData(1, 2, 3)]
    [InlineData(3, 1, 5)]
    public void HenCapacity_FollowsTheCoopAndHutches(int coop, int hutches, int hens)
    {
        var s = WithHens(coop);
        s.Flags[AnimalService.Hutches] = hutches;

        Assert.Equal(hens, AnimalService.Hens(s));
    }

    [Fact]
    public void NoHens_UntilTheStoryBringsOne()
    {
        var s = NewState();

        Assert.Equal(0, AnimalService.HensPresent(s));
        Assert.StartsWith("There are no hens yet", AnimalService.CollectEggs(s, Content).Reason);
    }

    [Fact]
    public void ADucksArrive_AtCoopLevelFour()
    {
        Assert.Equal(0, AnimalService.Ducks(WithHens(3)));
        Assert.Equal(2, AnimalService.Ducks(WithHens(4)));
    }

    [Fact]
    public void AFedHen_LaysAnEgg_ADayWithoutAVisit_Lays_None()
    {
        var s = WithHens(2);

        AnimalService.Night(s, Content, Season.Spring);
        Assert.Equal(0, s.Flags.GetValueOrDefault(AnimalService.EggTray)); // never visited, so never fed

        var visit = AnimalService.CollectEggs(s, Content);
        Assert.True(visit.Ok);
        Assert.Equal("No eggs yet. The hens are fed.", visit.Note);

        var night = AnimalService.Night(s, Content, Season.Spring);
        Assert.Equal(2, night.Eggs);
        Assert.Equal(2, s.Flags[AnimalService.EggTray]);

        // A day without a visit: no egg tomorrow, and nothing else happens.
        AnimalService.Night(s, Content, Season.Spring);
        Assert.Equal(2, s.Flags[AnimalService.EggTray]);
    }

    [Fact]
    public void CollectingEggs_GivesThemToYou_AndFeedsTheHens()
    {
        var s = WithHens(4);
        AnimalService.CollectEggs(s, Content);
        AnimalService.Night(s, Content, Season.Spring);

        var result = AnimalService.CollectEggs(s, Content);

        Assert.True(result.Ok);
        Assert.Equal("Collected 4 eggs and 2 duck eggs.", result.Note.Replace(" The hens are fed.", ""));
        Assert.Equal(4, s.Inventory.CountEverywhere("egg"));
        Assert.Equal(2, s.Inventory.CountEverywhere("duck_egg"));
        Assert.Equal(0, s.Flags[AnimalService.EggTray]);
        Assert.Equal(1, s.Flags[AnimalService.CoopFed]);
    }

    [Fact]
    public void FullBags_RefuseTheCollection_AndKeepTheTray()
    {
        var s = WithHens(2);
        s.Flags[AnimalService.EggTray] = 2;
        s.Inventory.Satchel.Capacity = 0;
        s.Inventory.Storage.Capacity = 0;

        var result = AnimalService.CollectEggs(s, Content);

        Assert.False(result.Ok);
        Assert.Equal(2, s.Flags[AnimalService.EggTray]);
    }

    [Fact]
    public void Beehives_GiveAJarEveryFourNights_UpToThreeEach()
    {
        var s = NewState();
        s.Flags[AnimalService.Hives] = 2;

        for (int i = 0; i < 3; i++) AnimalService.Night(s, Content, Season.Spring);
        Assert.Equal(0, s.Flags.GetValueOrDefault(AnimalService.HoneyTray));
        var fourth = AnimalService.Night(s, Content, Season.Spring);
        Assert.Equal(2, fourth.Honey);

        for (int i = 0; i < 40; i++) AnimalService.Night(s, Content, Season.Spring);
        Assert.Equal(6, s.Flags[AnimalService.HoneyTray]); // 3 per hive, never more

        var collected = AnimalService.CollectHoney(s);
        Assert.Equal("Collected 6 jars of honey.", collected.Note);
        Assert.Equal(6, s.Inventory.CountEverywhere("honey"));
    }

    [Fact]
    public void TheOrchard_FillsToFiveApples_EveryThreeNightsInAutumnOnly()
    {
        var s = NewState();
        s.Flags[AnimalService.Orchards] = 1;

        for (int i = 0; i < 10; i++) AnimalService.Night(s, Content, Season.Summer);
        Assert.Equal(0, s.Flags.GetValueOrDefault(AnimalService.AppleTray));

        for (int i = 0; i < 2; i++) AnimalService.Night(s, Content, Season.Autumn);
        Assert.Equal(0, s.Flags.GetValueOrDefault(AnimalService.AppleTray));
        var third = AnimalService.Night(s, Content, Season.Autumn);
        Assert.Equal(5, third.Apples);

        for (int i = 0; i < 9; i++) AnimalService.Night(s, Content, Season.Autumn);
        Assert.Equal(5, s.Flags[AnimalService.AppleTray]); // max 5 waiting
        Assert.Equal("Picked 5 apples.", AnimalService.CollectApples(s).Note);
    }

    [Fact]
    public void FarmhouseLevelSix_AddsThreeAppleTrees_ByTheCottage()
    {
        var s = NewState();
        s.BuildingLevels["cottage"] = 6;

        for (int i = 0; i < 3; i++) AnimalService.Night(s, Content, Season.Autumn);

        Assert.Equal(3, s.Flags[AnimalService.HouseAppleTray]);
        Assert.Equal("Picked 3 apples.", AnimalService.CollectApples(s).Note);
        Assert.StartsWith("No apples waiting", AnimalService.CollectApples(s).Reason);
    }

    [Fact]
    public void TheFarmStand_HoldsEight_AndSellsFourAtWholesaleEachNight()
    {
        var s = NewState();
        s.Flags[AnimalService.StandBuilt] = 1;
        InventoryService.Add(s.Inventory, "lettuce", Quality.Standard, 10);

        Assert.True(AnimalService.Stock(s, Content, "lettuce", Quality.Standard, 10).Ok); // only 8 fit
        Assert.Equal(8, AnimalService.StandCount(s));
        Assert.Equal("The stand is full: it holds 8 items.", AnimalService.Stock(s, Content, "lettuce", Quality.Standard, 1).Reason);

        int each = PricingService.Wholesale(Content.Item("lettuce"), Quality.Standard, 1, Content);
        int coins = AnimalService.PassiveSales(s, Content, out var lines);

        Assert.Equal(4 * each, coins);
        Assert.Equal(4 * each, s.Wallet.Coins);
        Assert.Equal(4, AnimalService.StandCount(s));
        Assert.Contains("The farm stand sold 4 items", lines.Single());
    }

    [Fact]
    public void TheFarmStand_SellsAtTheCharmPrice_RoundedOncePerStackLine()
    {
        var s = NewState();
        s.Flags[AnimalService.StandBuilt] = 1;
        InventoryService.Add(s.Inventory, "lettuce", Quality.Standard, 4);
        Assert.True(AnimalService.Stock(s, Content, "lettuce", Quality.Standard, 4).Ok);

        int coins = AnimalService.PassiveSales(s, Content, out var lines, 920); // 4 x 11 x 0.92 = 40.48

        Assert.Equal(40, coins);
        Assert.Contains("for 40 coins", lines.Single());
    }

    [Fact]
    public void TheEggStand_SellsAtTheCharmPrice()
    {
        var s = WithHens(5);
        s.Flags[AnimalService.EggTray] = 6;
        int expected = PricingService.WholesaleTotal(Content.Item("egg"), Quality.Standard, 1, 6, 1200, Content);

        int coins = AnimalService.PassiveSales(s, Content, out _, 1200);

        Assert.Equal(expected, coins);
    }

    [Fact]
    public void TheStand_NeedsBuilding_AndWhatYouHave()
    {
        var s = NewState();
        InventoryService.Add(s.Inventory, "lettuce", Quality.Standard, 1);

        Assert.Equal("Build a farm stand on a lot first.", AnimalService.Stock(s, Content, "lettuce", Quality.Standard, 1).Reason);

        s.Flags[AnimalService.StandBuilt] = 1;
        Assert.Equal("You don't have that many.", AnimalService.Stock(s, Content, "lettuce", Quality.Standard, 3).Reason);
        Assert.Equal("The stand can't sell that.", AnimalService.Stock(s, Content, "compost", Quality.Standard, 1).Reason);
    }

    [Fact]
    public void TakeBack_ReturnsEverythingToTheShed()
    {
        var s = NewState();
        s.Flags[AnimalService.StandBuilt] = 1;
        InventoryService.Add(s.Inventory, "carrot", Quality.Fresh, 3);
        AnimalService.Stock(s, Content, "carrot", Quality.Fresh, 3);

        var result = AnimalService.TakeBack(s);

        Assert.True(result.Ok);
        Assert.Equal(0, AnimalService.StandCount(s));
        Assert.Equal(3, s.Inventory.Storage.Count("carrot", Quality.Fresh));
    }

    [Fact]
    public void TheEggStand_SellsTheWholeTrayAtWholesale_FromCoopLevelFive()
    {
        var s = WithHens(5);
        s.Flags[AnimalService.EggTray] = 4;
        s.Flags[AnimalService.DuckTray] = 2;
        int egg = PricingService.Wholesale(Content.Item("egg"), Quality.Standard, 1, Content);
        int duck = PricingService.Wholesale(Content.Item("duck_egg"), Quality.Standard, 1, Content);

        int coins = AnimalService.PassiveSales(s, Content, out var lines);

        Assert.Equal(4 * egg + 2 * duck, coins);
        Assert.Equal(0, s.Flags[AnimalService.EggTray]);
        Assert.Contains("egg stand sold 6 eggs", lines.Single());

        var lower = WithHens(4);
        lower.Flags[AnimalService.EggTray] = 4;
        Assert.Equal(0, AnimalService.PassiveSales(lower, Content, out _));
    }

    [Fact]
    public void TheFarmhand_WatersTheHomeField_FromFarmhouseLevelSeven()
    {
        var s = NewState();
        var home = new FieldState { Id = "field", Name = "Home field" };
        var dry = new Plot { Id = "A1", FieldId = "field", State = PlotState.Empty, Water = 0 };
        var weeds = new Plot { Id = "B1", FieldId = "field", State = PlotState.Overgrown, Water = 0 };
        home.Plots.Add(dry);
        home.Plots.Add(weeds);
        s.Fields["field"] = home;

        Assert.Equal(0, AnimalService.Farmhand(s, Content));
        Assert.Equal(0, dry.Water);

        s.BuildingLevels["cottage"] = 7;
        Assert.Equal(1, AnimalService.Farmhand(s, Content));
        Assert.Equal(100, dry.Water);
        Assert.Equal(0, weeds.Water);
    }
}
