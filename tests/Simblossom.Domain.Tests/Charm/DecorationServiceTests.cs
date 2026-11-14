using Simblossom.Domain.Charm;
using Simblossom.Domain.Content;
using Simblossom.Domain.Inventory;

namespace Simblossom.Domain.Tests.Charm;

/// <summary>SB-19: placing, moving and putting away decorations.</summary>
public class DecorationServiceTests
{
    private static readonly GameContent Content = TestContent.Real;
    private static DecorRules Rules => Content.Decor;

    private static PlayerInventory Inv(params (string Id, int N)[] items)
    {
        var inv = new PlayerInventory(40, 60);
        foreach (var (id, n) in items) InventoryService.Add(inv, id, Quality.Standard, n);
        return inv;
    }

    private static Dictionary<string, string> NoneYet() => new(StringComparer.Ordinal);

    [Fact]
    public void ThereAreElevenDecorations_EachAnItem()
    {
        Assert.Equal(11, Rules.Decorations.Count);
        Assert.All(Rules.Decorations.Keys, id => Assert.Equal(ItemKind.Decoration, Content.Items[id].Kind));
    }

    [Theory]
    [InlineData("planter_box", 6)]
    [InlineData("garden_bench", 8)]
    [InlineData("flower_bed", 6)]
    [InlineData("bird_bath", 8)]
    [InlineData("lantern_post", 5)]
    [InlineData("bunting", 4)]
    [InlineData("stepping_stones", 5)]
    [InlineData("wind_chime", 5)]
    [InlineData("scarecrow", 6)]
    [InlineData("framed_print", 10)]
    public void EachDecoration_HasItsCharm(string id, int charm) => Assert.Equal(charm, Rules.Decorations[id].Charm);

    [Fact]
    public void RailFence_IsOneCharmEach_AndFourMakeTheSetOfFour() => Assert.Equal(1, Rules.Decorations["rail_fence"].Charm);

    [Fact]
    public void Placing_TakesOneFromTheInventory_AndFillsTheSpot()
    {
        var inv = Inv(("bird_bath", 1));
        var placed = NoneYet();

        var result = DecorationService.Place(inv, placed, "door1", wallSpot: false, "bird_bath", Rules);

        Assert.True(result.Ok);
        Assert.Equal("bird_bath", placed["door1"]);
        Assert.Equal(0, inv.CountEverywhere("bird_bath"));
    }

    [Fact]
    public void YouCannotPlaceWhatYouDoNotOwn()
    {
        var result = DecorationService.Place(Inv(), NoneYet(), "door1", false, "bird_bath", Rules);
        Assert.False(result.Ok);
        Assert.Contains("don't have", result.Reason);
    }

    [Fact]
    public void OnlyOneDecorationPerSpot()
    {
        var inv = Inv(("bird_bath", 1), ("scarecrow", 1));
        var placed = NoneYet();
        Assert.True(DecorationService.Place(inv, placed, "door1", false, "bird_bath", Rules).Ok);

        var result = DecorationService.Place(inv, placed, "door1", false, "scarecrow", Rules);

        Assert.False(result.Ok);
        Assert.Equal(1, inv.CountEverywhere("scarecrow"));
        Assert.Equal("bird_bath", placed["door1"]);
    }

    [Fact]
    public void WallDecorationsGoOnTheWall_AndOthersDoNot()
    {
        var inv = Inv(("framed_print", 1), ("bird_bath", 1));
        var placed = NoneYet();

        Assert.False(DecorationService.Place(inv, placed, "door1", wallSpot: false, "framed_print", Rules).Ok);
        Assert.False(DecorationService.Place(inv, placed, "wall", wallSpot: true, "bird_bath", Rules).Ok);
        Assert.True(DecorationService.Place(inv, placed, "wall", wallSpot: true, "framed_print", Rules).Ok);
    }

    [Fact]
    public void Moving_TakesItToAnEmptySpot_ElseRefuses()
    {
        var inv = Inv(("bird_bath", 1), ("scarecrow", 1));
        var placed = NoneYet();
        DecorationService.Place(inv, placed, "door1", false, "bird_bath", Rules);
        DecorationService.Place(inv, placed, "door2", false, "scarecrow", Rules);

        Assert.False(DecorationService.Move(placed, "door1", "door2", false, Rules).Ok);
        Assert.True(DecorationService.Move(placed, "door1", "path1", false, Rules).Ok);
        Assert.False(placed.ContainsKey("door1"));
        Assert.Equal("bird_bath", placed["path1"]);
    }

    [Fact]
    public void AWallDecoration_CannotMoveToAnOrdinarySpot()
    {
        var inv = Inv(("framed_print", 1));
        var placed = NoneYet();
        DecorationService.Place(inv, placed, "wall", true, "framed_print", Rules);
        Assert.False(DecorationService.Move(placed, "wall", "door1", false, Rules).Ok);
    }

    [Fact]
    public void PuttingAway_ReturnsItToStorage_TakingOneSpace()
    {
        var inv = Inv(("bird_bath", 1));
        var placed = NoneYet();
        DecorationService.Place(inv, placed, "door1", false, "bird_bath", Rules);
        int usedBefore = inv.Storage.Used;

        var result = DecorationService.PutAway(inv, placed, "door1", Rules);

        Assert.True(result.Ok);
        Assert.False(placed.ContainsKey("door1"));
        Assert.Equal(1, inv.Storage.Count("bird_bath"));
        Assert.Equal(usedBefore + 1, inv.Storage.Used);
    }

    [Fact]
    public void PuttingAway_WithNoRoomAnywhere_KeepsItStanding()
    {
        var inv = new PlayerInventory(1, 1);
        InventoryService.Add(inv, "stone", Quality.Standard, 1);
        InventoryService.AddToStorageFirst(inv, "timber", Quality.Standard, 1);
        var placed = new Dictionary<string, string>(StringComparer.Ordinal) { ["door1"] = "bird_bath" };

        var result = DecorationService.PutAway(inv, placed, "door1", Rules);

        Assert.False(result.Ok);
        Assert.Equal("bird_bath", placed["door1"]);
    }

    [Fact]
    public void PuttingAwayAnEmptySpot_IsRefused() => Assert.False(DecorationService.PutAway(Inv(), NoneYet(), "door1", Rules).Ok);

    [Fact]
    public void TheValues_SplitOrdinaryFromSpecial()
    {
        var placed = new Dictionary<string, string>(StringComparer.Ordinal) { ["a"] = "bird_bath", ["b"] = "bunting", ["wall"] = "framed_print" };
        var (decor, special) = DecorationService.Values(placed, Rules);
        Assert.Equal(12, decor);
        Assert.Equal(10, special);
    }

    [Fact]
    public void AnUnknownPlacedId_CountsForNothing()
    {
        var placed = new Dictionary<string, string>(StringComparer.Ordinal) { ["a"] = "nonsense" };
        Assert.Equal((0, 0), DecorationService.Values(placed, Rules));
    }

    [Fact]
    public void EveryDecoration_HasARecipe_ExceptTheReward()
    {
        foreach (var id in Rules.Decorations.Keys.Where(k => k != "framed_print"))
            Assert.Contains(Content.Recipes.Values, r => r.Item == id && r.Place == "workshop");
        Assert.DoesNotContain(Content.Recipes.Values, r => r.Item == "framed_print");
    }

    [Theory]
    [InlineData("rail_fence", 1, 4, 4)]
    [InlineData("planter_box", 4, 1, 1)]
    [InlineData("garden_bench", 4, 1, 1)]
    [InlineData("bird_bath", 2, 1, 1)]
    [InlineData("bunting", 1, 1, 1)]
    public void TheRecipes_NeedTheListedWorkshopLevel(string id, int level, int quantity, int _)
    {
        var recipe = Content.Recipes.Values.Single(r => r.Item == id);
        Assert.Equal(level, recipe.MinLevel);
        Assert.Equal(quantity, recipe.Quantity);
        Assert.Equal(0, recipe.Nights);
    }

    [Fact]
    public void BuntingAndSteppingStones_CanBeBoughtFromStoreLevelTwo_AtTwiceTheirMaterials()
    {
        Assert.Equal(2, Content.Items["bunting"].StoreLevel);
        Assert.Equal(2 * (Content.Items["paint"].BuyPrice + 2 * Content.Items["wicker"].BuyPrice), Content.Items["bunting"].BuyPrice);
        Assert.Equal(2, Content.Items["stepping_stones"].StoreLevel);
        Assert.Equal(2 * 8 * Content.Items["stone"].BuyPrice, Content.Items["stepping_stones"].BuyPrice);
    }
}
