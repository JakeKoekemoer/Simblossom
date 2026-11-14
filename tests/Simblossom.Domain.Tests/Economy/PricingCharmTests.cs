using Simblossom.Domain.Calendar;
using Simblossom.Domain.Content;
using Simblossom.Domain.Economy;
using Simblossom.Domain.Farming;
using Simblossom.Domain.Inventory;
using Simblossom.Domain.Market;
using Simblossom.Domain.Rng;
using Simblossom.Domain.State;

namespace Simblossom.Domain.Tests.Economy;

/// <summary>SB-20: the charm multiplier on every sale of produce (never on order slips or lease), rounded once per line.</summary>
public class PricingCharmTests
{
    private static readonly GameContent Content = TestContent.Real;
    private static ItemDef Lettuce => Content.Item("lettuce");

    [Fact]
    public void TheExampleFromTheTicket_SevenLettuceAtElevenTimesPointNineTwo_IsSeventyOne()
    {
        // 7 x 11 x 0.92 = 70.84: rounded once for the line, not 7 x 10.
        Assert.Equal(71, PricingService.WholesaleTotal(Lettuce, Quality.Standard, 1, 7, 920, Content));
    }

    [Theory]
    [InlineData(800, 88)]    // charm -100 or below: x0.80
    [InlineData(910, 100)]   // charm -45: 11 x 10 x 0.91 = 100.1
    [InlineData(1000, 110)]  // charm 0
    [InlineData(1060, 117)]  // charm +30: 116.6
    [InlineData(1200, 132)]  // charm +100 or above
    public void ATenLettuceStack_FollowsTheCharmMultiplier(int perMille, int expected) =>
        Assert.Equal(expected, PricingService.WholesaleTotal(Lettuce, Quality.Standard, 1, 10, perMille, Content));

    [Fact]
    public void WithNoCharmChange_AStackSellsAsBefore_ForWholeNumberPrices() =>
        Assert.Equal(PricingService.Wholesale(Lettuce, Quality.Standard, 1, Content) * 7, PricingService.WholesaleTotal(Lettuce, Quality.Standard, 1, 7, 1000, Content));

    [Fact]
    public void TheProduceAnnex_StacksWithCharm()
    {
        // Store level 3 adds the annex bonus; both multiply in one go.
        int level = Content.Pricing.AnnexStoreLevel;
        int plain = PricingService.WholesaleTotal(Lettuce, Quality.Standard, level, 10, 1000, Content);
        int charming = PricingService.WholesaleTotal(Lettuce, Quality.Standard, level, 10, 1200, Content);
        Assert.Equal(PricingService.RoundDivide((long)Lettuce.Wholesale * 10 * (100 + Content.Pricing.AnnexBonusPercent) * 1200, 100L * 1000), charming);
        Assert.True(charming > plain);
    }

    [Fact]
    public void TheMarketPrice_FollowsCharm()
    {
        int plain = PricingService.Market(Content.Item("strawberry"), Quality.Standard, PriceSetting.Fair, Content);
        int low = PricingService.Market(Content.Item("strawberry"), Quality.Standard, PriceSetting.Fair, Content, 800);
        int high = PricingService.Market(Content.Item("strawberry"), Quality.Standard, PriceSetting.Fair, Content, 1200);
        Assert.Equal(PricingService.RoundDivide(plain * 800L, 1000), low);
        Assert.Equal(PricingService.RoundDivide(plain * 1200L, 1000), high);
    }

    [Fact]
    public void SellingAtTheCounter_PaysTheCharmPrice_AndTheSaleValueShowsIt()
    {
        var inv = new PlayerInventory(40, 60);
        InventoryService.Add(inv, "lettuce", Quality.Standard, 7);
        var wallet = new Wallet(0);
        var date = GameDate.Start; // a weekday? the store buys on weekdays
        while (!date.IsStoreBuyingDay) date = date.Next();

        int shown = TransactionService.SaleValue(new ItemStack("lettuce", Quality.Standard, 7), 1, Content, 920);
        var outcome = TransactionService.SellStack(wallet, inv, "lettuce", Quality.Standard, date, 1, Content, 920);

        Assert.Equal(71, shown);
        Assert.Equal(71, outcome.Coins);
        Assert.Equal(71, wallet.Coins);
    }

    [Fact]
    public void TheMarketSimulator_PaysMore_AsCharmRises_ForTheSameCrowd()
    {
        var stalls = new[] { new StallStack("lettuce", Quality.Standard, 30), new StallStack("strawberry", Quality.Standard, 30) };
        int Takings(int perMille) => MarketSimulator.Run(
            new MarketInput(stalls, PriceSetting.Fair, new DayWeather(WeatherKind.Sunny, false), Weekday.Saturday, StallLevel: 3, CharmPerMille: perMille), Content, Pcg32.Seeded(5, 5)).Takings;

        int low = Takings(800), mid = Takings(1000), high = Takings(1200);

        Assert.True(low < mid, $"{low} < {mid}");
        Assert.True(mid < high, $"{mid} < {high}");
    }

    [Fact]
    public void TheMarketSimulator_AtNoCharm_IsUnchanged()
    {
        var stalls = new[] { new StallStack("lettuce", Quality.Standard, 30) };
        var a = MarketSimulator.Run(new MarketInput(stalls, PriceSetting.Fair, new DayWeather(WeatherKind.Sunny, false), Weekday.Saturday), Content, Pcg32.Seeded(9, 9));
        var b = MarketSimulator.Run(new MarketInput(stalls, PriceSetting.Fair, new DayWeather(WeatherKind.Sunny, false), Weekday.Saturday, CharmPerMille: 1000), Content, Pcg32.Seeded(9, 9));
        Assert.Equal(a.Takings, b.Takings);
        Assert.Equal(a.Sales, b.Sales);
    }
}
