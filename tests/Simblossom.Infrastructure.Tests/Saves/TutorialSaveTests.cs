using Simblossom.Contracts;
using Simblossom.Domain.Tips;
using Simblossom.Engine;

namespace Simblossom.Infrastructure.Tests.Saves;

/// <summary>Closing the app in the middle of the walkthrough carries on from the same step; a finished one stays finished.</summary>
public class TutorialSaveTests
{
    [Fact]
    public void TheStepSurvivesASaveAndALoad_AndTheScreenShowsTheSameOne()
    {
        using var saves = new TempSaves();
        var state = NewGame.Create(TempSaves.Content, new NewGameOptions(2026, StartChapter: 0));
        var session = new GameSession(state, TempSaves.Content);
        session.Signal("next");
        session.Signal("pan");
        Assert.Equal("zoom-in", session.TutorialStep?.Id);
        saves.Repository.Save(1, session.State);

        var loaded = new GameSession(saves.Repository.Load(1).State!, TempSaves.Content);

        Assert.Equal("zoom-in", loaded.TutorialStep?.Id);
        Assert.Equal(3, loaded.TutorialStep!.Number);
    }

    [Fact]
    public void ASkippedWalkthrough_StaysSkipped_AfterALoad()
    {
        using var saves = new TempSaves();
        var state = NewGame.Create(TempSaves.Content, new NewGameOptions(2026, StartChapter: 0));
        var session = new GameSession(state, TempSaves.Content);
        session.Execute(new TutorialSkip());
        saves.Repository.Save(1, session.State);

        var loaded = new GameSession(saves.Repository.Load(1).State!, TempSaves.Content);

        Assert.Null(loaded.TutorialStep);
        Assert.True(TutorialService.IsDone(loaded.State.Flags));
    }
}
