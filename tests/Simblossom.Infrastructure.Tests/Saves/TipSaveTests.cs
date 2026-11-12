using Simblossom.Contracts;
using Simblossom.Domain.Tips;
using Simblossom.Engine;

namespace Simblossom.Infrastructure.Tests.Saves;

/// <summary>A tip that was read stays read after saving and loading the farm (so tips never repeat).</summary>
public class TipSaveTests
{
    [Fact]
    public void TipsThatWereSeen_StaySeen_AfterASaveAndALoad()
    {
        using var saves = new TempSaves();
        var session = TempSaves.PlayedFarm();
        Assert.True(session.Execute(new SeeTip("farm-basics")).Ok);
        saves.Repository.Save(1, session.State);

        var loaded = new GameSession(saves.Repository.Load(1).State!, TempSaves.Content);

        Assert.True(TipService.IsSeen(loaded.State.Flags, "farm-basics"));
        Assert.NotEqual("farm-basics", loaded.NextTip("farm")?.Id);
        Assert.True(loaded.GuideTopics().Single(t => t.Id == "farm-basics").Seen);
    }
}
