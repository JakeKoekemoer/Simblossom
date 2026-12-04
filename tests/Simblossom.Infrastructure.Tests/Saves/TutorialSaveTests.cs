using Simblossom.Contracts;
using Simblossom.Domain.Tips;
using Simblossom.Engine;

namespace Simblossom.Infrastructure.Tests.Saves;

/// <summary>
/// The real farm is saved when it is made, marked as still needing its practice; closing the app during the practice leaves it
/// that way, so Continue plays the practice first. The practice farm itself is never saved.
/// </summary>
public class TutorialSaveTests
{
    [Fact]
    public void ANewFarm_IsSavedWaitingForItsPractice_AndStaysThatWayAfterALoad()
    {
        using var saves = new TempSaves();
        var state = NewGame.Create(TempSaves.Content, new NewGameOptions(2026, "Rowan", StartChapter: 0));
        saves.Repository.Save(1, state);

        var loaded = saves.Repository.Load(1).State!;

        Assert.Equal(1, loaded.Flags[TutorialService.PendingFlag]);
        Assert.False(PracticeFarm.IsPractice(loaded.Flags));
    }

    [Fact]
    public void AfterThePractice_TheSavedFarmIsNoLongerWaiting_AndKnowsItIsDone()
    {
        using var saves = new TempSaves();
        var state = NewGame.Create(TempSaves.Content, new NewGameOptions(2026, "Rowan", StartChapter: 0));
        state.Flags.Remove(TutorialService.PendingFlag);
        state.Flags[TutorialService.DoneFlag] = 1;
        saves.Repository.Save(1, state);

        var loaded = saves.Repository.Load(1).State!;

        Assert.False(loaded.Flags.ContainsKey(TutorialService.PendingFlag));
        Assert.True(TutorialService.IsDone(loaded.Flags));
    }

    [Fact]
    public void ThePracticeFarmCarriesNothingBackToTheRealFarm()
    {
        var real = NewGame.Create(TempSaves.Content, new NewGameOptions(2026, "Rowan", StartChapter: 0));
        var practice = PracticeFarm.Create(TempSaves.Content, real.Player);

        practice.Wallet.Coins = 9999;
        practice.Flags["anything"] = 1;

        Assert.Equal(NewGame.StartingCoins, real.Wallet.Coins);
        Assert.False(real.Flags.ContainsKey("anything"));
        Assert.False(real.Flags.ContainsKey(PracticeFarm.Flag));
    }
}
