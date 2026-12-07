using Simblossom.Domain.Content;
using Simblossom.Domain.Kitchen;

namespace Simblossom.Domain.Tests.Kitchen;

/// <summary>The 23 dishes of Appendix B24 as content (SPEC 23.4).</summary>
public class DishContentTests
{
    private static readonly GameContent Content = TestContent.Real;

    private static IReadOnlyList<RecipeDef> Dishes => Content.Recipes.Values.Where(r => r.Place == KitchenService.Place).ToList();

    [Fact]
    public void ThereAre23Dishes_EachAPreserveWithItsOwnIcon()
    {
        Assert.Equal(23, Dishes.Count);
        foreach (var dish in Dishes)
        {
            var item = Content.Item(dish.Item!);
            Assert.Equal(dish.Id, dish.Item);
            Assert.Equal(MarketCategory.Preserves, item.Category);
            Assert.Equal($"dishes/{dish.Id}", item.Asset);
            Assert.NotNull(dish.Learn);
        }
    }

    [Theory]
    [InlineData(1, 12)]
    [InlineData(3, 6)]
    [InlineData(4, 3)]
    [InlineData(5, 2)]
    public void EachKitchenLevel_HasItsDishes(int level, int count)
    {
        Assert.Equal(count, Dishes.Count(d => d.MinLevel == level));
    }

    [Theory]
    [InlineData("lettuce_salad", 32, 38)]
    [InlineData("turnip_mash", 28, 34)]
    [InlineData("pickles", 55, 66)]
    [InlineData("flower_bundle", 130, 160)]
    [InlineData("mushroom_fry", 58, 70)]
    [InlineData("bread", 110, 130)]
    [InlineData("valley_feast", 460, 552)]
    public void Prices_AreThoseOfTheTable(string id, int wholesale, int market)
    {
        var item = Content.Item(id);

        Assert.Equal((wholesale, market), (item.Wholesale, item.Market));
    }

    [Fact]
    public void OnDayOne_OnlyTheSaladAndTheMashAreKnown()
    {
        Assert.Equal(["lettuce_salad", "turnip_mash"], Dishes.Where(d => d.Learn == "start").Select(d => d.Id).Order(StringComparer.Ordinal));
    }

    [Fact]
    public void TheMillAndFarmhouse_SayWhatTheyNowDo()
    {
        Assert.Equal("Mill & millstones", Content.Buildings["mill"].Levels[3].Name);
        Assert.Equal("Flour is ground at once.", Content.Buildings["mill"].Levels[3].Effect);
        Assert.Contains("Pantry", Content.Buildings["cottage"].Levels[3].Effect);
    }
}
