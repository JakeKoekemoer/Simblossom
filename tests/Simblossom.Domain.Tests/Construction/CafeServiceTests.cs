using Simblossom.Domain.Calendar;
using Simblossom.Domain.Construction;
using Simblossom.Domain.Content;
using Simblossom.Domain.Economy;
using Simblossom.Domain.Inventory;
using Simblossom.Domain.Rng;
using Simblossom.Domain.State;

namespace Simblossom.Domain.Tests.Construction;

public class CafeServiceTests
{
    private static readonly GameContent Content = TestContent.Real;

    private static GameState NewState(int coins = 0)
    {
        var state = new GameState
        {
            Seed = 1,
            Rng = RngStreams.FromSeed(1),
            Forecast = Forecast.Create(GameDate.Start, Content.Weather, Pcg32.Seeded(1, 1)),
            Player = new PlayerState { Stamina = new Domain.Player.Stamina(100, 100) },
            Inventory = new PlayerInventory(40, 500),
            Wallet = new Wallet(coins),
        };
        foreach (string b in Buildings.All) state.BuildingLevels[b] = 1;
        return state;
    }

    [Fact]
    public void TheRestoration_NeedsTimberStonePaintAndCoins_FromTheAppendix()
    {
        var needs = CafeService.Needs(NewState(), Content);

        Assert.Equal(
            [("coins", 600), ("paint", 6), ("stone", 20), ("timber", 40)],
            needs.OrderBy(n => n.Item, StringComparer.Ordinal).Select(n => (n.Item, n.Needed)));
        Assert.All(needs, n => Assert.Equal(0, n.Given));
    }

    [Fact]
    public void Giving_MovesWhatYouHoldUpToWhatIsNeeded_AFewAtATime()
    {
        var s = NewState(250);
        InventoryService.Add(s.Inventory, "timber", Quality.Standard, 25);

        Assert.Equal("Gave 25 timber.", CafeService.Give(s, Content, "timber", 2).Note);
        Assert.Equal(0, s.Inventory.CountEverywhere("timber"));
        Assert.Equal("You have no timber to give.", CafeService.Give(s, Content, "timber", 2).Reason);

        InventoryService.Add(s.Inventory, "timber", Quality.Standard, 30);
        Assert.Equal("Gave 15 timber.", CafeService.Give(s, Content, "timber", 2).Note); // only 15 more are needed
        Assert.Equal(15, s.Inventory.CountEverywhere("timber"));
        Assert.Equal("The café has all the timber it needs.", CafeService.Give(s, Content, "timber", 2).Reason);

        Assert.Equal("Gave 250 coins.", CafeService.Give(s, Content, "coins", 2).Note);
        Assert.Equal(0, s.Wallet.Coins);
        Assert.Equal(250, CafeService.Needs(s, Content).Single(n => n.Item == "coins").Given);
    }

    [Fact]
    public void ItCannotBeStartedBeforeChapterTwo()
    {
        var s = NewState(1000);

        Assert.Equal("This opens in Chapter 2.", CafeService.Give(s, Content, "coins", 1).Reason);
        Assert.Equal("This opens in Chapter 2.", CafeService.Reopen(s, Content, 1).Reason);
    }

    [Fact]
    public void Reopen_NeedsEveryBarFull_ThenOpensTheCafeAtOnce()
    {
        var s = NewState(600);
        foreach (var (item, n) in new[] { ("timber", 40), ("stone", 20), ("paint", 6) })
            InventoryService.Add(s.Inventory, item, Quality.Standard, n);

        CafeService.Give(s, Content, "timber", 2);
        var early = CafeService.Reopen(s, Content, 2);
        Assert.False(early.Ok);
        Assert.Equal("Still needed: 6 paint, 20 stone, 600 coins.", early.Reason);

        foreach (string item in new[] { "stone", "paint", "coins" }) CafeService.Give(s, Content, item, 2);
        Assert.True(CafeService.AllFull(s, Content));

        var result = CafeService.Reopen(s, Content, 2);

        Assert.True(result.Ok);
        Assert.True(CafeService.IsOpen(s));
        Assert.Equal(2, s.Level("cafe"));
        Assert.Equal("The café is already open.", CafeService.Reopen(s, Content, 2).Reason);
    }

    [Fact]
    public void TheCafe_CannotBeBookedAsAnOrdinaryUpgrade()
    {
        var s = NewState(5000);
        InventoryService.Add(s.Inventory, "timber", Quality.Standard, 40);

        var result = ConstructionService.Book(s, Content, "cafe", chapter: 2);

        Assert.False(result.Ok);
        Assert.Contains("restoration screen", result.Reason);
    }
}
