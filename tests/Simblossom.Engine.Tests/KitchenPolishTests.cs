using Simblossom.Contracts;
using Simblossom.Domain.Content;
using Simblossom.Domain.Farming;
using Simblossom.Domain.Kitchen;
using Simblossom.Domain.State;
using Simblossom.Domain.Story;
using Simblossom.Domain.Tips;
using Simblossom.Engine.Tests.Movement;

namespace Simblossom.Engine.Tests;

/// <summary>Sounds' events, the new tips and Grandpa's cooking lesson (SPEC 23.19, Appendix D, C1b).</summary>
public class KitchenPolishTests
{
    private static (GameSession Session, List<IGameEvent> Heard) Cook()
    {
        var state = NewGame.Create(Farm.Content, new NewGameOptions(2026, "Rowan"));
        state.Flags[StoryService.ChapterFlag] = 3;
        state.Inventory.Satchel.Restore([]);
        state.Inventory.Satchel.AddUpTo("lettuce", Quality.Standard, 4);
        var session = new GameSession(state, Farm.Content);
        var heard = new List<IGameEvent>();
        session.EventRaised += heard.Add;
        return (session, heard);
    }

    [Fact]
    public void CookingADish_IsHeard()
    {
        var (session, heard) = Cook();

        Assert.True(session.Execute(new Craft("lettuce_salad")).Ok);

        Assert.Contains(heard, e => e is Cooked { RecipeId: "lettuce_salad" });
    }

    [Fact]
    public void SendingARequest_IsHeard()
    {
        var (session, heard) = Cook();
        NightRunner.Run(session);
        var request = KitchenRequestService.Waiting(session.State).First();
        session.State.Inventory.Storage.AddUpTo(Farm.Content.Recipe(request.Dish!).Item!, Quality.Standard, request.Quantity);

        Assert.True(session.Execute(new SendRequest(request.Id)).Ok);

        Assert.Contains(heard, e => e is RequestDelivered);
    }

    [Fact]
    public void SprinklersRunningAtDawn_AreHeard()
    {
        var walking = new WalkingFarm(); // sprinklers need the map to know which plots they reach
        var session = walking.Session;
        var heard = new List<IGameEvent>();
        session.EventRaised += heard.Add;
        var plot = session.State.Fields["field"].Plots[0];
        plot.State = PlotState.Empty;
        plot.Crop = null;
        session.State.Flags[SprinklerService.SpareKey(SprinklerService.Basic)] = 1;
        Assert.True(session.Execute(new PlaceSprinkler(plot.Id, SprinklerService.Basic)).Ok);

        NightRunner.Run(session);

        Assert.Contains(heard, e => e is SprinklersRan { Plots: > 0 });
    }

    private static TipDef Tip(string id) => Farm.Content.Tips.Single(t => t.Id == id);

    [Theory]
    [InlineData("cooking", "kitchen")]
    [InlineData("requests", "kitchen")]
    [InlineData("old-inn", "inn")]
    [InlineData("footbridge", "farm")]
    [InlineData("sprinklers", "farm")]
    public void EachNewPlace_HasItsTip(string id, string place) => Assert.Equal(place, Tip(id).Place);

    [Fact]
    public void TheBridgeTip_WaitsForTheNote_AndGoesOnceItIsMended()
    {
        var (session, _) = Cook();
        session.State.Flags[StoryService.ChapterFlag] = 1;
        Assert.False(TipService.Ready(session.State, Tip("footbridge")));

        session.State.Flags[StoryService.ChapterFlag] = 2;
        Assert.True(TipService.Ready(session.State, Tip("footbridge")));

        session.State.BuildingLevels[Buildings.Footbridge] = 2;
        Assert.False(TipService.Ready(session.State, Tip("footbridge")));
    }

    [Fact]
    public void TheSprinklerTip_WaitsUntilThereIsOneToPlace()
    {
        var (session, _) = Cook();
        foreach (var tip in Farm.Content.Tips.Where(t => t.Place == "farm" && t.Id != "sprinklers"))
            session.State.Flags[TipService.FlagFor(tip.Id)] = 1;
        Assert.Null(session.NextTip("farm"));

        session.State.Flags[SprinklerService.SpareKey(SprinklerService.Basic)] = 1;

        Assert.Equal("sprinklers", session.NextTip("farm")!.Id);
    }

    [Fact]
    public void GrandpasThreeCookingSteps_FollowTheHarvestAndSatchel()
    {
        var ids = Farm.Content.Tutorial.Steps.Select(s => s.Id).ToList();
        int satchel = ids.IndexOf("satchel");

        Assert.Equal(["cook-cottage", "cook-open", "cook-salad", "cook-back"], ids.Skip(satchel + 1).Take(4));
    }

    [Fact]
    public void ThePracticeKitchen_IsOpen_AndCookingTheSaladMovesTheLessonOn()
    {
        var farm = new Farm(PracticeFarm.Create(Farm.Content, NewGame.Create(Farm.Content, new NewGameOptions(1, "Rowan")).Player));
        farm.State.Flags[TutorialService.StepFlag] = Farm.Content.Tutorial.Steps.ToList().FindIndex(s => s.Id == "cook-salad") + 1;
        farm.State.Inventory.Satchel.Restore([]);
        farm.State.Inventory.Satchel.AddUpTo("lettuce", Quality.Standard, 2);

        Assert.True(farm.Session.KitchenOpen);
        Assert.True(farm.Do(new Craft("lettuce_salad")).Ok);

        Assert.Equal("cook-back", farm.Session.TutorialStep!.Id);
    }
}
