using Simblossom.Contracts;
using Simblossom.Domain.Tips;

namespace Simblossom.Engine.Tests;

/// <summary>The tutorial as the app uses it: ask for the next tip at a place, mark it seen, read the whole guide.</summary>
public class TipEngineTests
{
    [Fact]
    public void ANewFarm_OffersGettingAround_OnTheFarm_AndNothingForAnUnknownPlace()
    {
        var farm = new Farm();

        var tip = farm.Session.NextTip("farm");

        Assert.NotNull(tip);
        Assert.Equal("farm-basics", tip!.Id);
        Assert.False(string.IsNullOrWhiteSpace(tip.Title));
        Assert.False(string.IsNullOrWhiteSpace(tip.Text));
        Assert.Null(farm.Session.NextTip("not-a-place"));
    }

    [Fact]
    public void SeeingATip_MarksItInTheFarm_AndTheNextOneInTheChainComesUp()
    {
        var farm = new Farm();

        Assert.True(farm.Do(new SeeTip("farm-basics")).Ok);

        Assert.Equal(1, farm.State.Flags[TipService.FlagFor("farm-basics")]);
        Assert.NotEqual("farm-basics", farm.Session.NextTip("farm")?.Id);
    }

    [Fact]
    public void SeeingATipTwice_ChangesNothing_AndAnUnknownTipIsRefused()
    {
        var farm = new Farm();
        farm.Do(new SeeTip("farm-basics"));
        string before = NightRunner.Digest(farm.State);

        Assert.True(farm.Do(new SeeTip("farm-basics")).Ok);
        Assert.Equal(before, NightRunner.Digest(farm.State));
        Assert.False(farm.Do(new SeeTip("no-such-tip")).Ok);
    }

    [Fact]
    public void TheGuide_ListsEveryTopic_EvenOnesThatWereNeverTriggered_AndSaysWhichWereRead()
    {
        var farm = new Farm();
        farm.Do(new SeeTip("farm-basics"));

        var topics = farm.Session.GuideTopics();

        Assert.Equal(Farm.Content.Tips.Count, topics.Count);
        Assert.True(topics.Single(t => t.Id == "farm-basics").Seen);
        Assert.Contains(topics, t => !t.Seen);
        Assert.All(topics, t => Assert.False(string.IsNullOrWhiteSpace(t.Text)));
    }

    [Fact]
    public void Tips_ChangeNothingButTheirOwnFlags()
    {
        var a = new Farm(seed: 7);
        var b = new Farm(seed: 7);
        foreach (var tip in Farm.Content.Tips) a.Do(new SeeTip(tip.Id));

        Assert.Equal(b.State.Wallet.Coins, a.State.Wallet.Coins);
        Assert.Equal(b.State.Date, a.State.Date);
        Assert.Equal(b.State.Flags.Count + Farm.Content.Tips.Count, a.State.Flags.Count);
        Assert.All(a.State.Flags.Keys.Except(b.State.Flags.Keys), k => Assert.StartsWith("tip.", k));
    }
}
