using Simblossom.Domain.Calendar;
using Simblossom.Domain.Content;
using Simblossom.Domain.Economy;
using Simblossom.Domain.Gathering;
using Simblossom.Domain.Inventory;
using Simblossom.Domain.Rng;
using Simblossom.Domain.State;
using Simblossom.Domain.Story;

namespace Simblossom.Domain.Tests.Gathering;

/// <summary>P30.32: the forest, the old quarry and the iron mine give a limited amount a day for stamina.</summary>
public class GatheringServiceTests
{
    private static readonly GameContent Content = TestContent.Real;

    private static GameState NewState(int chapter = 3, int stamina = 100, Pace pace = Pace.Classic)
    {
        var state = new GameState
        {
            Seed = 1,
            Rng = RngStreams.FromSeed(1),
            Forecast = Forecast.Create(GameDate.Start, Content.Weather, Pcg32.Seeded(1, 1)),
            Player = new PlayerState { Stamina = new Domain.Player.Stamina(stamina, 100) },
            Inventory = new PlayerInventory(40, 5000),
            Wallet = new Wallet(0),
            Pace = pace,
        };
        foreach (string b in Buildings.All) state.BuildingLevels[b] = 1;
        state.Flags[StoryService.ChapterFlag] = chapter;
        state.Tools.AxeLevel = 1;        // 32.1: the places need a tool; these tests are about the stock, the stamina and the days
        state.Tools.PickaxeLevel = 1;
        InventoryService.Configure(state.Inventory, Content);
        return state;
    }

    private static GatherPlace Place(string id) => GatheringService.Find(Content, id)!;

    [Fact]
    public void TheThreePlaces_AreInTheContent()
    {
        Assert.Equal(["forest", "iron_mine", "quarry"], Content.Rules.GatherPlaces.Select(p => p.Id).Order(StringComparer.Ordinal));
        Assert.Equal(("timber", 12, 5, 1), (Place("forest").Item, Place("forest").PerDay, Place("forest").Stamina, Place("forest").OpensChapter));
        Assert.Equal(("stone", 8, 7, 2), (Place("quarry").Item, Place("quarry").PerDay, Place("quarry").Stamina, Place("quarry").OpensChapter));
        Assert.Equal(("iron", 3, 10, 3), (Place("iron_mine").Item, Place("iron_mine").PerDay, Place("iron_mine").Stamina, Place("iron_mine").OpensChapter));
    }

    [Fact]
    public void AGather_GivesTheItem_CostsStamina_AndUsesUpOneOfTheDay()
    {
        var s = NewState();
        var result = GatheringService.Gather(s, Content, Place("forest"));

        Assert.True(result.Ok);
        Assert.Equal(1, s.Inventory.CountEverywhere("timber"));
        Assert.Equal(95, s.Player.Stamina.Current);
        Assert.Equal(11, GatheringService.Left(s, Place("forest")));
        Assert.Contains("11 left today", result.Note);
    }

    [Fact]
    public void ARelaxedPace_PaysHalf_RoundedUp()
    {
        var s = NewState(pace: Pace.Relaxed);
        GatheringService.Gather(s, Content, Place("forest"));
        Assert.Equal(97, s.Player.Stamina.Current);   // 5 → 3
    }

    [Fact]
    public void WhenTheDaysStockIsGone_ItSaysSo_AndTakesNothing()
    {
        var s = NewState();
        for (int i = 0; i < 3; i++) Assert.True(GatheringService.Gather(s, Content, Place("iron_mine")).Ok);

        var result = GatheringService.Gather(s, Content, Place("iron_mine"));

        Assert.False(result.Ok);
        Assert.Contains("nothing left today", result.Reason);
        Assert.Equal(3, s.Inventory.CountEverywhere("iron"));
        Assert.Equal(70, s.Player.Stamina.Current);
    }

    [Fact]
    public void TheStock_RefillsEachMorning()
    {
        var s = NewState();
        for (int i = 0; i < 3; i++) GatheringService.Gather(s, Content, Place("iron_mine"));
        GatheringService.Refill(s);

        Assert.Equal(3, GatheringService.Left(s, Place("iron_mine")));
        Assert.True(GatheringService.Gather(s, Content, Place("iron_mine")).Ok);
    }

    [Fact]
    public void APlace_IsClosedUntilItsChapter()
    {
        var s = NewState(chapter: 1);
        var quarry = GatheringService.Gather(s, Content, Place("quarry"));
        var mine = GatheringService.Gather(s, Content, Place("iron_mine"));

        Assert.False(quarry.Ok);
        Assert.Contains("chapter 2", quarry.Reason, StringComparison.OrdinalIgnoreCase);
        Assert.False(mine.Ok);
        Assert.Contains("chapter 3", mine.Reason, StringComparison.OrdinalIgnoreCase);
        Assert.True(GatheringService.Gather(s, Content, Place("forest")).Ok);
    }

    [Fact]
    public void WornOut_RefusesWithTheWornOutWords()
    {
        var s = NewState(stamina: 0);
        var result = GatheringService.Gather(s, Content, Place("forest"));
        Assert.False(result.Ok);
        Assert.Equal(Content.Stamina.WornOutMessage, result.Reason);
        Assert.Equal(12, GatheringService.Left(s, Place("forest")));
    }

    [Fact]
    public void ANearlyEmptyTank_StillGathers_AndTakesWhatIsLeft()
    {
        var s = NewState(stamina: 2);
        Assert.True(GatheringService.Gather(s, Content, Place("forest")).Ok);
        Assert.Equal(0, s.Player.Stamina.Current);
    }

    [Fact]
    public void WithNoRoom_ItIsRefused_AndNothingIsSpent()
    {
        var s = NewState();
        s.Inventory.Satchel.Capacity = 0;
        s.Inventory.Storage.Capacity = 0;
        var result = GatheringService.Gather(s, Content, Place("forest"));

        Assert.False(result.Ok);
        Assert.Equal(InventoryService.BothFull, result.Reason);
        Assert.Equal(100, s.Player.Stamina.Current);
        Assert.Equal(12, GatheringService.Left(s, Place("forest")));
    }

    [Fact]
    public void TheContent_Validates() => Assert.Empty(ContentValidator.Validate(Content));
}
