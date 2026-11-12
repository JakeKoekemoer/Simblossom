using Simblossom.Domain.Construction;
using Simblossom.Domain.Content;
using Simblossom.Domain.Economy;
using Simblossom.Domain.Inventory;
using Simblossom.Domain.Rng;
using Simblossom.Domain.State;
using Simblossom.Domain.Calendar;

namespace Simblossom.Domain.Tests.Construction;

public class ConstructionServiceTests
{
    private static readonly GameContent Content = TestContent.Real;

    private static GameState NewState(int coins = 0)
    {
        var state = new GameState
        {
            Seed = 1,
            Rng = RngStreams.FromSeed(1),
            Forecast = Forecast.Create(GameDate.Start, Content.Weather, Pcg32.Seeded(1, 1)),
            Player = new PlayerState { Name = "Sam", FarmName = "Farm", Pronouns = "they", Look = new FarmerLook(), Stamina = new Domain.Player.Stamina(100, 100) },
            Inventory = new PlayerInventory(40, 5000),
            Wallet = new Wallet(coins),
        };
        foreach (string b in Buildings.All) state.BuildingLevels[b] = 1;
        return state;
    }

    private static void Give(GameState s, string item, int n) => InventoryService.Add(s.Inventory, item, Quality.Standard, n);

    [Fact]
    public void EveryBuilding_HasLevelsFromTheAppendix()
    {
        Assert.Equal(10, Content.Building("cottage").MaxLevel);
        foreach (string id in new[] { "shed", "greenhouse", "stall", "coop", "store", "cafe", "workshop", "mill", "depot", "bus" })
            Assert.Equal(5, Content.Building(id).MaxLevel);
        var level2 = Content.Building("cottage").Level(2);
        Assert.Equal((250, 10), (level2.Coins, level2.Needs["timber"]));
        Assert.Equal(("Restoration", 600), ("Restoration", Content.Building("cafe").Level(2).Coins));
        Assert.Equal(2, Content.Building("cafe").Level(2).MinChapter);
        Assert.Equal(3, Content.Building("mill").Level(2).MinChapter);
        Assert.Equal(4, Content.Building("depot").Level(2).MinChapter);
    }

    [Fact]
    public void Book_TakesCoinsAndMaterials_AndStartsTheWork()
    {
        var s = NewState(1000);
        Give(s, "timber", 15);

        var result = ConstructionService.Book(s, Content, "cottage", chapter: 1);

        Assert.True(result.Ok);
        Assert.Equal(750, s.Wallet.Coins);
        Assert.Equal(5, s.Inventory.CountEverywhere("timber"));
        Assert.Equal(2, s.Constructing["cottage"]);
        Assert.Equal(1, s.Level("cottage")); // not yet
        Assert.Contains("ready in 2 days", result.Note);
        Assert.Equal("Ready in 2 days", ConstructionService.StatusWords(s, "cottage"));
    }

    [Fact]
    public void Book_RefusesAndTakesNothing_WhenSomethingIsMissing_AndSaysWhat()
    {
        var s = NewState(100);
        Give(s, "timber", 7);

        var result = ConstructionService.Book(s, Content, "cottage", chapter: 1);

        Assert.False(result.Ok);
        Assert.Equal("You need 150 more coins and 3 more timber.", result.Reason);
        Assert.Equal(100, s.Wallet.Coins);
        Assert.Equal(7, s.Inventory.CountEverywhere("timber"));
        Assert.Empty(s.Constructing);
    }

    [Fact]
    public void Book_UsesMaterialsFromTheSatchelThenTheShed()
    {
        var s = NewState(1000);
        s.Inventory.Satchel.AddUpTo("timber", Quality.Standard, 4);
        s.Inventory.Storage.AddUpTo("timber", Quality.Standard, 8);

        Assert.True(ConstructionService.Book(s, Content, "cottage", 1).Ok);

        Assert.Equal(0, s.Inventory.Satchel.Count("timber"));
        Assert.Equal(2, s.Inventory.Storage.Count("timber"));
    }

    [Fact]
    public void Book_IsOneJobPerBuilding_AndStopsAtTheTopLevel()
    {
        var s = NewState(5000);
        Give(s, "timber", 100);

        Assert.True(ConstructionService.Book(s, Content, "shed", 1).Ok);
        Assert.Equal(ConstructionService.AlreadyBuilding, ConstructionService.Book(s, Content, "shed", 1).Reason);
        Assert.True(ConstructionService.Book(s, Content, "cottage", 1).Ok); // another building is fine

        s.BuildingLevels["bus"] = 5;
        Assert.Equal(ConstructionService.BestLevel, ConstructionService.Book(s, Content, "bus", 1).Reason);
    }

    [Theory]
    [InlineData("cafe", 1, false)]
    [InlineData("cafe", 2, true)]
    [InlineData("mill", 2, false)]
    [InlineData("mill", 3, true)]
    [InlineData("depot", 3, false)]
    [InlineData("depot", 4, true)]
    public void StoryProjects_AreLockedUntilTheirChapter(string building, int chapter, bool open)
    {
        var s = NewState(20000);
        Give(s, "timber", 100);
        Give(s, "stone", 100);
        Give(s, "paint", 100);
        Give(s, "iron", 100);

        var result = ConstructionService.Book(s, Content, building, chapter);

        Assert.Equal(open, result.Ok);
        if (!open) Assert.StartsWith("This opens in Chapter", result.Reason);
    }

    [Fact]
    public void TheNight_CountsDown_AndFinishesAtZero()
    {
        var s = NewState(1000);
        Give(s, "timber", 10);
        ConstructionService.Book(s, Content, "cottage", 1);

        Assert.Empty(ConstructionService.Night(s, Content));
        Assert.Equal("Ready tomorrow", ConstructionService.StatusWords(s, "cottage"));
        Assert.Equal(["cottage"], ConstructionService.Night(s, Content));

        Assert.Equal(2, s.Level("cottage"));
        Assert.Empty(s.Constructing);
        Assert.Null(ConstructionService.StatusWords(s, "cottage"));
    }

    [Fact]
    public void BuildersYard_MakesItOneNight()
    {
        var s = NewState(1000);
        s.BuildingLevels["workshop"] = 5;
        Give(s, "timber", 10);

        var result = ConstructionService.Book(s, Content, "cottage", 1);

        Assert.Equal(1, s.Constructing["cottage"]);
        Assert.Contains("ready tomorrow", result.Note);
        Assert.Equal(["cottage"], ConstructionService.Night(s, Content));
    }

    [Fact]
    public void FarmhouseLevels_RaiseMaxStamina_KeepingWhatYouHave()
    {
        var s = NewState(1000);
        s.Player.Stamina.Current = 40;
        Give(s, "timber", 10);
        ConstructionService.Book(s, Content, "cottage", 1);
        ConstructionService.Night(s, Content);
        ConstructionService.Night(s, Content);

        Assert.Equal(110, s.Player.Stamina.Max);
        Assert.Equal(40, s.Player.Stamina.Current);
    }

    [Fact]
    public void ShedLevels_RaiseStorage()
    {
        var s = NewState(1000);
        Give(s, "timber", 10);
        ConstructionService.Book(s, Content, "shed", 1);
        ConstructionService.Night(s, Content);
        ConstructionService.Night(s, Content);

        Assert.Equal(120, s.Inventory.Storage.Capacity);
    }

    [Fact]
    public void SeveralFinishingTogether_AreReportedInAFixedOrder()
    {
        var s = NewState(5000);
        Give(s, "timber", 50);
        Give(s, "paint", 5);
        ConstructionService.Book(s, Content, "stall", 1);
        ConstructionService.Book(s, Content, "bus", 1);
        ConstructionService.Book(s, Content, "coop", 1);

        ConstructionService.Night(s, Content);
        Assert.Equal(["bus", "coop", "stall"], ConstructionService.Night(s, Content));
    }

    [Fact]
    public void Missing_ListsCoinsThenMaterials()
    {
        var s = NewState(0);
        var next = Content.Building("cottage").Level(3);

        var missing = ConstructionService.Missing(next, s.Wallet, s.Inventory);

        Assert.Equal([new Shortfall("coins", 600), new Shortfall("stone", 10), new Shortfall("timber", 20)], missing);
        Assert.Equal("You need 600 more coins, 10 more stone and 20 more timber.", ConstructionService.MissingWords(missing, Content));
    }
}
