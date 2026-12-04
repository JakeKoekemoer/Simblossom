using Simblossom.Contracts;
using Simblossom.Domain.Economy;

namespace Simblossom.Engine.Tests;

/// <summary>SB-32: at the weekend the store does not buy, and the words say where fish and produce go instead.</summary>
public class StoreCounterPresenterTests
{
    [Fact]
    public void OnAWeekday_TheHintSaysTheStorePaysWholesale() =>
        Assert.Equal("The store pays the wholesale price. The market pays more on weekends.", StoreCounterPresenter.SellHint(weekday: true));

    [Fact]
    public void AtTheWeekend_TheHintSaysTheMarketStallWillTakeFishAndProduce() =>
        Assert.Equal("The store buys produce and fish on weekdays. Today the market stall will take them.", StoreCounterPresenter.SellHint(weekday: false));

    [Fact]
    public void AtTheWeekend_TheStallButtonIsTheMainAction_OnAWeekdayItIsAnOption()
    {
        Assert.True(StoreCounterPresenter.StallIsMainAction(weekday: false));
        Assert.False(StoreCounterPresenter.StallIsMainAction(weekday: true));
    }

    [Fact]
    public void TheRefusal_TheCounterToastsIsTheSameWordsTheEngineGives()
    {
        Assert.Equal(TransactionService.WeekendSelling, StoreCounterPresenter.WeekendRefusal);
        Assert.Contains("market stall", TransactionService.WeekendSelling);
        Assert.Contains("fish", TransactionService.WeekendSelling);
    }
}
