using Simblossom.Domain.Calendar;
using Simblossom.Domain.Content;
using Simblossom.Domain.Economy;
using Simblossom.Domain.Gathering;
using Simblossom.Domain.Inventory;
using Simblossom.Domain.Rng;
using Simblossom.Domain.State;
using Simblossom.Domain.Story;

namespace Simblossom.Domain.Tests.Gathering;

/// <summary>32.1: timber needs an axe, stone and iron need a pickaxe. The Foreman sells both from the first day.</summary>
public class ToolShopTests
{
    private static readonly GameContent Content = TestContent.Real;

    private static GameState NewState(int coins = 500, int chapter = 3)
    {
        var state = new GameState
        {
            Seed = 1,
            Rng = RngStreams.FromSeed(1),
            Forecast = Forecast.Create(GameDate.Start, Content.Weather, Pcg32.Seeded(1, 1)),
            Player = new PlayerState { Stamina = new Domain.Player.Stamina(100, 100) },
            Inventory = new PlayerInventory(40, 5000),
            Wallet = new Wallet(coins),
        };
        foreach (string b in Buildings.All) state.BuildingLevels[b] = 1;
        state.Flags[StoryService.ChapterFlag] = chapter;
        InventoryService.Configure(state.Inventory, Content);
        return state;
    }

    [Fact]
    public void TheShopSellsAnAxeAndAPickaxe_FromTheFirstDay()
    {
        Assert.Equal(["axe", "pickaxe"], Content.Rules.ToolShopItems.Select(t => t.Id).Order(StringComparer.Ordinal));
        foreach (var tool in Content.Rules.ToolShopItems) Assert.True(tool.Price > 0 && tool.Price <= 250, $"{tool.Id} costs {tool.Price}");
        // Day one of a new farm starts with 150 coins; the axe must be within reach of a first week's earnings.
        Assert.True(ToolService.Find(Content, "axe")!.Price <= 150);
    }

    [Fact]
    public void EveryPlace_NamesATool_ThatTheShopSells()
    {
        foreach (var place in Content.Rules.GatherPlaces)
        {
            Assert.NotNull(place.Tool);
            Assert.NotNull(ToolService.Find(Content, place.Tool!));
        }
        Assert.Equal("axe", GatheringService.Find(Content, "forest")!.Tool);
        Assert.Equal("pickaxe", GatheringService.Find(Content, "quarry")!.Tool);
        Assert.Equal("pickaxe", GatheringService.Find(Content, "iron_mine")!.Tool);
    }

    [Fact]
    public void Buying_TakesTheCoins_AndGivesTheTool()
    {
        var s = NewState(500);
        int price = ToolService.Find(Content, "axe")!.Price;

        var result = ToolService.Buy(s, Content, "axe");

        Assert.True(result.Ok);
        Assert.Equal(500 - price, s.Wallet.Coins);
        Assert.True(ToolService.Has(s, "axe"));
        Assert.False(ToolService.Has(s, "pickaxe"));
        Assert.Equal(1, s.Tools.AxeLevel);
    }

    [Fact]
    public void TheShortOfCoins_AreToldTheCost_AndNothingChanges()
    {
        var s = NewState(5);
        var result = ToolService.Buy(s, Content, "pickaxe");
        Assert.False(result.Ok);
        Assert.Contains(ToolService.Find(Content, "pickaxe")!.Price.ToString(), result.Reason);
        Assert.Equal(5, s.Wallet.Coins);
        Assert.False(ToolService.Has(s, "pickaxe"));
    }

    [Fact]
    public void AToolIsBoughtOnce()
    {
        var s = NewState();
        Assert.True(ToolService.Buy(s, Content, "axe").Ok);
        int coins = s.Wallet.Coins;
        var again = ToolService.Buy(s, Content, "axe");
        Assert.False(again.Ok);
        Assert.Contains("already", again.Reason);
        Assert.Equal(coins, s.Wallet.Coins);
    }

    [Fact]
    public void AnUnknownTool_IsRefused() =>
        Assert.False(ToolService.Buy(NewState(), Content, "sword").Ok);

    [Theory]
    [InlineData("forest", "axe")]
    [InlineData("quarry", "pickaxe")]
    [InlineData("iron_mine", "pickaxe")]
    public void WithoutTheTool_NothingIsGathered_AndTheRefusalNamesIt(string place, string tool)
    {
        var s = NewState();
        var result = GatheringService.Gather(s, Content, GatheringService.Find(Content, place)!);
        Assert.False(result.Ok);
        Assert.Contains(ToolService.Find(Content, tool)!.Name.ToLowerInvariant(), result.Reason!.ToLowerInvariant());
        Assert.Equal(100, s.Player.Stamina.Current);
        Assert.Equal(0, GatheringService.Taken(s, place));
    }

    [Fact]
    public void TheWrongTool_DoesNotDo()
    {
        var s = NewState();
        ToolService.Buy(s, Content, "axe");
        Assert.False(GatheringService.Gather(s, Content, GatheringService.Find(Content, "quarry")!).Ok);
        Assert.True(GatheringService.Gather(s, Content, GatheringService.Find(Content, "forest")!).Ok);
    }

    [Fact]
    public void ARelaxedPace_DoesNotMakeTheToolFree()
    {
        var s = NewState(500);
        s.Pace = Pace.Relaxed;
        int price = ToolService.Find(Content, "axe")!.Price;
        ToolService.Buy(s, Content, "axe");
        Assert.Equal(500 - price, s.Wallet.Coins);
    }
}
