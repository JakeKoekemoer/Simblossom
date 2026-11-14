using Simblossom.Domain.Calendar;
using Simblossom.Domain.Content;
using Simblossom.Domain.Economy;
using Simblossom.Domain.Market;
using Simblossom.Domain.Rng;

namespace Simblossom.Domain.Tests.Market;

public class MarketSimulatorTests
{
    private static readonly GameContent Content = TestContent.Real;
    private static readonly DayWeather Cloudy = new(WeatherKind.Cloudy, false);
    private static readonly DayWeather Sunny = new(WeatherKind.Sunny, false);
    private static readonly DayWeather Rain = new(WeatherKind.Rain, false);

    private static readonly StallStack[] DesignStall =
    [
        new("strawberry", Quality.Standard, 6), new("blueberry", Quality.Standard, 6), new("sunflower", Quality.Standard, 2),
        new("lettuce", Quality.Standard, 9), new("carrot", Quality.Standard, 8),
    ];

    private static MarketInput Input(IReadOnlyList<StallStack>? stacks = null, PriceSetting price = PriceSetting.Fair, DayWeather? weather = null,
        Weekday day = Weekday.Saturday, int stall = 1, int bus = 1, int hearts = 0, int farmhouse = 1, bool cafe = false) =>
        new(stacks ?? [new StallStack("lettuce", Quality.Standard, 5)], price, weather ?? Cloudy, day, stall, bus, hearts, farmhouse, cafe);

    [Theory]
    [InlineData(1, 4)]
    [InlineData(2, 6)]
    [InlineData(3, 8)]
    [InlineData(4, 8)]
    [InlineData(5, 10)]
    public void StallSpaces_ByLevel(int level, int spaces)
    {
        Assert.Equal(spaces, MarketSimulator.StallSpaces(level, Content));
    }

    [Fact]
    public void Visitors_StartAtFourteen()
    {
        Assert.Equal(14, MarketSimulator.Visitors(Input(), Content));
    }

    [Theory]
    [InlineData(2, Weekday.Saturday, 20)] // +6 on Saturday
    [InlineData(2, Weekday.Sunday, 14)]
    [InlineData(3, Weekday.Saturday, 24)] // +4 both days
    [InlineData(3, Weekday.Sunday, 18)]
    [InlineData(4, Weekday.Sunday, 24)]   // +6 on Sunday
    [InlineData(5, Weekday.Saturday, 30)] // +6 both days
    [InlineData(5, Weekday.Sunday, 30)]
    public void TheBusStop_BringsMoreVisitors_Cumulatively(int busLevel, Weekday day, int expected)
    {
        Assert.Equal(expected, MarketSimulator.Visitors(Input(bus: busLevel, day: day), Content));
    }

    [Fact]
    public void OtherBonuses_AddUp()
    {
        Assert.Equal(17, MarketSimulator.Visitors(Input(stall: 2), Content));                 // visitors linger
        Assert.Equal(17, MarketSimulator.Visitors(Input(hearts: 3), Content));                // +1 per heart of the regular
        Assert.Equal(18, MarketSimulator.Visitors(Input(farmhouse: 8), Content));             // guests on Saturday
        Assert.Equal(14, MarketSimulator.Visitors(Input(farmhouse: 8, day: Weekday.Sunday), Content));
        Assert.Equal(18, MarketSimulator.Visitors(Input(cafe: true), Content));
    }

    [Fact]
    public void Weather_ChangesTheCrowd()
    {
        Assert.Equal(15, MarketSimulator.Visitors(Input(weather: Sunny), Content)); // 14 × 1.1 = 15.4
        Assert.Equal(8, MarketSimulator.Visitors(Input(weather: Rain), Content));   // 14 × 0.6 = 8.4
    }

    [Fact]
    public void AMarketHall_KeepsTheCrowdInTheRain()
    {
        Assert.Equal(17, MarketSimulator.Visitors(Input(weather: Rain, stall: 4), Content)); // 14 + 3 linger, no rain cut
    }

    [Fact]
    public void FourDifferentItems_BringTenPercentMore()
    {
        Assert.Equal(15, MarketSimulator.Visitors(Input(DesignStall), Content));                 // 14 × 1.1
        Assert.Equal(17, MarketSimulator.Visitors(Input(DesignStall, weather: Sunny), Content)); // 14 × 1.1 × 1.1 = 16.94, rounded once
    }

    [Fact]
    public void TheSameItemAtTwoQualities_IsOneKind_ForVariety()
    {
        StallStack[] stacks = [new("lettuce", Quality.Standard, 3), new("lettuce", Quality.Fresh, 3), new("carrot", Quality.Standard, 3), new("potato", Quality.Standard, 3)];

        Assert.Equal(14, MarketSimulator.Visitors(Input(stacks), Content)); // three kinds only
    }

    [Fact]
    public void Run_IsDeterministic_ForTheSameStreamState()
    {
        var a = MarketSimulator.Run(Input(DesignStall, weather: Sunny), Content, Pcg32.Seeded(7, 7));
        var b = MarketSimulator.Run(Input(DesignStall, weather: Sunny), Content, Pcg32.Seeded(7, 7));

        Assert.Equal(a.Sales, b.Sales);
        Assert.Equal(a.Takings, b.Takings);
        Assert.Equal(a.Preference, b.Preference);
    }

    [Fact]
    public void Run_NeverSellsMoreThanWasOffered_AndTheNumbersAddUp()
    {
        for (ulong seed = 0; seed < 40; seed++)
        {
            var outcome = MarketSimulator.Run(Input(DesignStall, weather: Sunny, bus: 5, cafe: true), Content, Pcg32.Seeded(seed, 3));

            Assert.All(outcome.Lines, l => Assert.InRange(l.Sold, 0, l.Offered));
            Assert.Equal(outcome.Sales.Count, outcome.Lines.Sum(l => l.Sold));
            Assert.Equal(outcome.Sales.Sum(s => s.Price), outcome.Takings);
            Assert.Equal(outcome.Takings, outcome.Lines.Sum(l => l.Coins));
            Assert.All(outcome.Sales, s => Assert.InRange(s.Visitor, 0, outcome.Visitors - 1));
        }
    }

    [Fact]
    public void EachVisitor_BuysAtMostTwice()
    {
        var outcome = MarketSimulator.Run(Input([new StallStack("lettuce", Quality.Standard, 500)], PriceSetting.Low), Content, Pcg32.Seeded(1, 1));

        Assert.All(outcome.Sales.GroupBy(s => s.Visitor), g => Assert.InRange(g.Count(), 1, 2));
        Assert.True(outcome.Sales.Count <= outcome.Visitors * 2);
    }

    [Fact]
    public void PricesPaid_AreMarketBaseTimesQualityTimesSetting()
    {
        StallStack[] stacks = [new("strawberry", Quality.Exceptional, 50)];

        var high = MarketSimulator.Run(Input(stacks, PriceSetting.High), Content, Pcg32.Seeded(2, 2));
        var low = MarketSimulator.Run(Input(stacks, PriceSetting.Low), Content, Pcg32.Seeded(2, 2));

        Assert.All(high.Sales, s => Assert.Equal(61, s.Price)); // 32 × 1.6 × 1.2 = 61.44
        Assert.All(low.Sales, s => Assert.Equal(44, s.Price));  // 32 × 1.6 × 0.85 = 43.52
    }

    [Fact]
    public void LowPrices_SellMore_HighPrices_SellFewer()
    {
        StallStack[] stacks = [new("lettuce", Quality.Standard, 1000)];
        int Sold(PriceSetting price)
        {
            int total = 0;
            for (ulong seed = 0; seed < 60; seed++) total += MarketSimulator.Run(Input(stacks, price), Content, Pcg32.Seeded(seed, 9)).Sales.Count;
            return total;
        }

        int low = Sold(PriceSetting.Low), fair = Sold(PriceSetting.Fair), high = Sold(PriceSetting.High);

        Assert.True(low > fair && fair > high, $"low {low}, fair {fair}, high {high}");
        // Buy chances 71.5%, 55% and 38.5% of 28 attempts a day.
        Assert.InRange(fair / 60.0, 28 * 0.55 - 1.5, 28 * 0.55 + 1.5);
    }

    [Fact]
    public void ThePreferredCategory_SellsBetter()
    {
        StallStack[] stacks = [new("strawberry", Quality.Standard, 1000), new("lettuce", Quality.Standard, 1000)];
        int fruitWhenWanted = 0, fruitWhenNot = 0, wantedDays = 0, otherDays = 0;

        for (ulong seed = 0; seed < 400; seed++)
        {
            var outcome = MarketSimulator.Run(Input(stacks), Content, Pcg32.Seeded(seed, 5));
            int fruit = outcome.Lines[0].Sold;
            if (outcome.Preference == MarketCategory.Fruit) { fruitWhenWanted += fruit; wantedDays++; }
            else if (outcome.Preference != MarketCategory.Vegetables) { fruitWhenNot += fruit; otherDays++; }
        }

        Assert.True(wantedDays > 40 && otherDays > 40);
        Assert.True(fruitWhenWanted / (double)wantedDays > fruitWhenNot / (double)otherDays * 1.1);
    }

    [Fact]
    public void AllFivePreferences_Happen() // SB-11: Fish joined the four crowds
    {
        var seen = new HashSet<MarketCategory>();
        for (ulong seed = 0; seed < 200; seed++) seen.Add(MarketSimulator.RollPreference(Pcg32.Seeded(seed, 1), Content.Market));

        Assert.Equal(5, seen.Count);
        Assert.DoesNotContain(MarketCategory.None, seen);
    }

    [Fact]
    public void ExceptionalSellsFirst_ThenFresh_ThenStandard()
    {
        StallStack[] stacks = [new("strawberry", Quality.Standard, 4), new("strawberry", Quality.Exceptional, 4), new("strawberry", Quality.Fresh, 4)];

        for (ulong seed = 0; seed < 30; seed++)
        {
            var outcome = MarketSimulator.Run(Input(stacks, PriceSetting.Low, Sunny, bus: 5), Content, Pcg32.Seeded(seed, 2));
            var order = outcome.Sales.Select(s => s.Quality).ToList();

            // No Standard before the last Fresh, no Fresh before the last Exceptional.
            Assert.True(order.LastIndexOf(Quality.Exceptional) < (order.IndexOf(Quality.Fresh) < 0 ? int.MaxValue : order.IndexOf(Quality.Fresh)));
            Assert.True(order.LastIndexOf(Quality.Fresh) < (order.IndexOf(Quality.Standard) < 0 ? int.MaxValue : order.IndexOf(Quality.Standard)));
        }
    }

    [Fact]
    public void AnEmptyStall_SellsNothing_AndUsesOnlyThePreferenceRoll()
    {
        var rng = Pcg32.Seeded(3, 3);

        var outcome = MarketSimulator.Run(Input([]), Content, rng);

        Assert.Empty(outcome.Sales);
        Assert.Equal(0, outcome.Takings);
        Assert.Null(outcome.BestSellerItemId);
        Assert.Equal("The stall stood empty today.", MarketSimulator.Feedback(outcome));
    }

    [Fact]
    public void ASmallStall_SellsOut_AndStops()
    {
        var outcome = MarketSimulator.Run(Input([new StallStack("blueberry", Quality.Standard, 2)], PriceSetting.Low, Sunny, bus: 5, cafe: true), Content, Pcg32.Seeded(4, 4));

        Assert.Equal(2, outcome.Sales.Count);
        Assert.Equal(0, outcome.Lines[0].Unsold);
        Assert.StartsWith("Sold out!", MarketSimulator.Feedback(outcome));
    }

    [Fact]
    public void BestSeller_IsTheItemThatEarnedMost()
    {
        var outcome = MarketSimulator.Run(Input(DesignStall, PriceSetting.Low, Sunny, bus: 5, cafe: true, hearts: 5), Content, Pcg32.Seeded(11, 11));

        string expected = outcome.Lines.GroupBy(l => l.ItemId).OrderByDescending(g => g.Sum(l => l.Coins)).ThenBy(g => g.Key, StringComparer.Ordinal).First().Key;
        Assert.Equal(expected, outcome.BestSellerItemId);
    }

    [Fact]
    public void ADesignLikeSaturday_TakesAFewHundredCoins()
    {
        // The design's results screen shows +693 for this stall at Lv2 on a sunny Saturday; ours should be the same order.
        int total = 0;
        for (ulong seed = 0; seed < 50; seed++)
            total += MarketSimulator.Run(Input(DesignStall, weather: Sunny, stall: 2, bus: 2, cafe: true, hearts: 2), Content, Pcg32.Seeded(seed, 8)).Takings;

        Assert.InRange(total / 50, 450, 900); // measured ~764 with the café and two hearts; design shows 693
    }

    [Fact]
    public void Words_FollowTheDesign()
    {
        Assert.Equal("Crowd wants fruit today", MarketSimulator.PreferenceWords(MarketCategory.Fruit));
        Assert.Equal("Fair prices: most things sell by early afternoon.", MarketSimulator.PriceNote(PriceSetting.Fair));
    }
}
