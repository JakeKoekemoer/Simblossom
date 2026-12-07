using Simblossom.Domain.Calendar;
using Simblossom.Domain.Construction;
using Simblossom.Domain.Content;
using Simblossom.Domain.Economy;
using Simblossom.Domain.Inventory;
using Simblossom.Domain.Kitchen;
using Simblossom.Domain.Rng;
using Simblossom.Domain.State;
using Simblossom.Domain.Story;

namespace Simblossom.Domain.Tests.Kitchen;

/// <summary>The kitchen from day one (SPEC 23.3, Appendix B24): levels, where ingredients come from, batches, quality, learning.</summary>
public class KitchenServiceTests
{
    private static readonly GameContent Content = TestContent.Real;

    private static GameState Farm(int kitchen = 1, int farmhouse = 1, int chapter = 1)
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
        state.BuildingLevels[Buildings.Kitchen] = kitchen;
        state.BuildingLevels[Buildings.Farmhouse] = farmhouse;
        state.Flags[StoryService.ChapterFlag] = chapter;
        foreach (string dish in new[] { "jam_strawberry", "pickles", "flower_bundle" }) Domain.Kitchen.KitchenService.Learn(state, dish);   // taught by the neighbours
        return state;
    }

    private static void Satchel(GameState s, string item, int n, Quality q = Quality.Standard) => s.Inventory.Satchel.AddUpTo(item, q, n);
    private static void Shed(GameState s, string item, int n, Quality q = Quality.Standard) => s.Inventory.Storage.AddUpTo(item, q, n);

    // ---- Levels -------------------------------------------------------------------------------------------------

    [Theory]
    [InlineData(1, 1, 1)]
    [InlineData(1, 3, 1)]
    [InlineData(1, 4, 2)] // Pantry comes free with Farmhouse Lv4
    [InlineData(3, 1, 3)] // the Oven can be bought without it, and includes the Pantry
    [InlineData(5, 10, 5)]
    public void TheLevel_IsWhatWasBought_OrThePantryThatComesWithTheFarmhouse(int bought, int farmhouse, int expected)
    {
        Assert.Equal(expected, KitchenService.Level(Farm(bought, farmhouse), Content));
    }

    [Fact]
    public void TheKitchen_IsShut_UntilTheCottageHasBeenOpenedUp()
    {
        var s = Farm(chapter: 0);
        Satchel(s, "lettuce", 2);

        Assert.False(KitchenService.IsOpen(s, Content));
        Assert.False(CraftingService.Start(s, Content, "jam_strawberry", 0).Ok);

        s.Notes[StoryService.DoneNote] = "p1";
        Assert.True(KitchenService.IsOpen(s, Content));
        Assert.True(KitchenService.IsOpen(Farm(chapter: 1), Content));
    }

    // ---- Where the ingredients come from ------------------------------------------------------------------------

    [Fact]
    public void TheHearth_CooksFromTheSatchelOnly_AndSaysSo()
    {
        var s = Farm();
        Shed(s, "strawberry", 3);

        var result = CraftingService.Start(s, Content, "jam_strawberry", 1);

        Assert.False(result.Ok);
        Assert.Contains("satchel", result.Reason);
        Assert.Equal(3, s.Inventory.Storage.Count("strawberry"));
    }

    [Fact]
    public void ThePantry_CooksFromTheShedToo()
    {
        var s = Farm(farmhouse: 4);
        Satchel(s, "strawberry", 1);
        Shed(s, "strawberry", 2);

        Assert.True(CraftingService.Start(s, Content, "jam_strawberry", 1).Ok);
        Assert.Equal(0, s.Inventory.CountEverywhere("strawberry"));
    }

    [Fact]
    public void ADish_GoesToTheSatchelFirst_ThenTheShed()
    {
        var s = Farm(farmhouse: 4);
        Shed(s, "strawberry", 6);

        CraftingService.Start(s, Content, "jam_strawberry", 1);
        Assert.Equal(1, s.Inventory.Satchel.Count("jam_strawberry"));

        s.Inventory.Satchel.Capacity = s.Inventory.Satchel.Used;
        CraftingService.Start(s, Content, "jam_strawberry", 1);
        Assert.Equal(1, s.Inventory.Storage.Count("jam_strawberry"));
    }

    // ---- Batches ------------------------------------------------------------------------------------------------

    [Fact]
    public void TheHearth_CooksOneDishPerTap()
    {
        var s = Farm();
        Satchel(s, "strawberry", 9);

        CraftingService.Start(s, Content, "jam_strawberry", 1, count: 5);

        Assert.Equal(1, s.Inventory.CountEverywhere("jam_strawberry"));
        Assert.Equal([1], KitchenService.Batches(s, Content));
    }

    [Theory]
    [InlineData(5, 5)]
    [InlineData(0, 7)] // 0 means all
    public void ThePantry_CooksBatches(int count, int dishes)
    {
        var s = Farm(farmhouse: 4);
        Shed(s, "strawberry", 22);

        var result = CraftingService.Start(s, Content, "jam_strawberry", 1, count: count);

        Assert.True(result.Ok);
        Assert.Equal(dishes, s.Inventory.CountEverywhere("jam_strawberry"));
        Assert.Equal(22 - dishes * 3, s.Inventory.CountEverywhere("strawberry"));
        Assert.Equal($"Made {dishes} strawberry jam.", result.Note);
        Assert.Equal([1, 5, 0], KitchenService.Batches(s, Content));
    }

    [Fact]
    public void ABatchBiggerThanTheIngredients_MakesWhatItCan()
    {
        var s = Farm(farmhouse: 4);
        Shed(s, "strawberry", 7);

        Assert.True(CraftingService.Start(s, Content, "jam_strawberry", 1, count: 5).Ok);
        Assert.Equal(2, s.Inventory.CountEverywhere("jam_strawberry"));
    }

    // ---- Quality ------------------------------------------------------------------------------------------------

    [Theory]
    [InlineData(2, Quality.Exceptional, Quality.Exceptional, Quality.Exceptional)]
    [InlineData(2, Quality.Exceptional, Quality.Fresh, Quality.Fresh)]
    [InlineData(2, Quality.Fresh, Quality.Fresh, Quality.Fresh)]
    [InlineData(2, Quality.Fresh, Quality.Standard, Quality.Standard)]
    [InlineData(5, Quality.Fresh, Quality.Fresh, Quality.Exceptional)]
    [InlineData(5, Quality.Fresh, Quality.Standard, Quality.Standard)]
    public void ADishsQuality_FollowsItsIngredients(int kitchen, Quality first, Quality rest, Quality expected)
    {
        var s = Farm(kitchen);
        Shed(s, "strawberry", 1, first);
        Shed(s, "strawberry", 2, rest);

        Assert.True(CraftingService.Start(s, Content, "jam_strawberry", 1).Ok);

        Assert.Equal(1, s.Inventory.Satchel.Count("jam_strawberry", expected));
    }

    // ---- Learning and counting ----------------------------------------------------------------------------------

    [Fact]
    public void CookingADish_IsRemembered_ForTheCookbook()
    {
        var s = Farm(farmhouse: 4);
        Shed(s, "strawberry", 6);

        CraftingService.Start(s, Content, "jam_strawberry", 1, count: 0);

        Assert.Equal(2, KitchenService.TimesCooked(s, "jam_strawberry"));
    }

    [Fact]
    public void ALearnedFlag_UnlocksADish_ThatMustBeTaught()
    {
        var s = Farm();
        var taught = Content.Recipe("jam_blueberry") with { Learn = "k3" };

        Assert.False(KitchenService.IsLearned(s, Content, taught));
        Assert.True(KitchenService.Learn(s, taught.Id));
        Assert.True(KitchenService.IsLearned(s, Content, taught));
        Assert.False(KitchenService.Learn(s, taught.Id)); // already known
    }

    [Fact]
    public void ADishThatComesWithALevel_IsKnownOnceTheKitchenIsThatGood()
    {
        var recipe = Content.Recipe("lettuce_salad") with { Learn = "level", MinLevel = 3 }; // one the fixture has not taught

        Assert.False(KitchenService.IsLearned(Farm(1), Content, recipe));
        Assert.True(KitchenService.IsLearned(Farm(3), Content, recipe));
    }
}
