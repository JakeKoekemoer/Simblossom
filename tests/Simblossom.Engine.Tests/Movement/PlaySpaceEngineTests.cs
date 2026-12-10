using System.Numerics;
using Simblossom.Contracts;
using Simblossom.Domain.State;
using Simblossom.Domain.Story;
using Simblossom.Engine;

namespace Simblossom.Engine.Tests.Movement;

/// <summary>32.3 and 32.4: going into a play space and out again, where the farmer stands in each, and gathering from the nodes.</summary>
public class PlaySpaceEngineTests
{
    private sealed class Walk
    {
        public Walk(int chapter = 3, bool tools = true)
        {
            Farm = new Farm();
            Farm.State.Flags[StoryService.ChapterFlag] = chapter;
            if (tools) { Farm.State.Tools.AxeLevel = 1; Farm.State.Tools.PickaxeLevel = 1; }
            Farm.Session.AttachWorld(WalkingFarm.Layout);
            Farm.Session.AttachSpaces(SpaceLayoutTests.Spaces);
            Farm.Session.PlaceFarmer(WalkingFarm.Layout.Spawn.X, WalkingFarm.Layout.Spawn.Y);
            Farm.Events.Clear();
        }

        public Farm Farm { get; }
        public GameSession Session => Farm.Session;
        public GameState State => Farm.State;

        public void WalkUntilStopped()
        {
            for (float t = 0; Session.IsWalking && t < 90; t += 1 / 60f) Session.Tick(TimeSpan.FromSeconds(1 / 60.0));
        }
    }

    [Fact]
    public void Entering_PutsTheFarmerAtTheSpawn_InThatSpace()
    {
        var w = new Walk();

        var result = w.Farm.Do(new EnterSpace("forest"));

        Assert.True(result.Ok, result.Reason);
        Assert.Equal("forest", w.Session.CurrentSpace?.Id);
        Assert.Equal("forest", w.State.Player.Space);
        var spawn = SpaceLayoutTests.Spaces.Single(s => s.Id == "forest").Layout.Spawn;
        Assert.Equal((spawn.X, spawn.Y), (w.State.Player.X, w.State.Player.Y));
        Assert.Contains(new SpaceChanged("forest"), w.Farm.Events);
        Assert.Same(w.Session.CurrentSpace!.Layout, w.Session.World!.Layout);
    }

    [Fact]
    public void Leaving_BringsBackTheFarm_AndWhereTheFarmerStood()
    {
        var w = new Walk();
        w.Session.PlaceFarmer(300, 400);
        w.Farm.Do(new EnterSpace("quarry"));

        var result = w.Farm.Do(new LeaveSpace());

        Assert.True(result.Ok, result.Reason);
        Assert.Null(w.Session.CurrentSpace);
        Assert.Null(w.State.Player.Space);
        Assert.Equal((300f, 400f), (w.State.Player.X, w.State.Player.Y));
        Assert.Same(WalkingFarm.Layout, w.Session.World!.Layout);
        Assert.Contains(new SpaceChanged(null), w.Farm.Events);
    }

    [Fact]
    public void EachSpace_RemembersWhereTheFarmerLeftIt()
    {
        var w = new Walk();
        w.Farm.Do(new EnterSpace("forest"));
        w.Session.PlaceFarmer(321, 345);
        w.Farm.Do(new LeaveSpace());
        w.Farm.Do(new EnterSpace("quarry"));
        w.Session.PlaceFarmer(411, 352);
        w.Farm.Do(new LeaveSpace());

        w.Farm.Do(new EnterSpace("forest"));
        Assert.Equal((321f, 345f), (w.State.Player.X, w.State.Player.Y));
        w.Farm.Do(new LeaveSpace());
        w.Farm.Do(new EnterSpace("quarry"));
        Assert.Equal((411f, 352f), (w.State.Player.X, w.State.Player.Y));
    }

    [Fact]
    public void ASpaceYouHaveNotBeenTo_StartsAtItsSpawn_EvenAfterVisitingAnother()
    {
        var w = new Walk();
        w.Farm.Do(new EnterSpace("forest"));
        w.Session.PlaceFarmer(321, 345);
        w.Farm.Do(new LeaveSpace());

        w.Farm.Do(new EnterSpace("iron_mine"));

        var spawn = SpaceLayoutTests.Spaces.Single(s => s.Id == "iron_mine").Layout.Spawn;
        Assert.Equal((spawn.X, spawn.Y), (w.State.Player.X, w.State.Player.Y));
    }

    [Fact]
    public void ASpaceStillClosed_CannotBeEntered()
    {
        var w = new Walk(chapter: 1);

        var result = w.Farm.Do(new EnterSpace("iron_mine"));

        Assert.False(result.Ok);
        Assert.Contains("chapter 3", result.Reason);
        Assert.Null(w.Session.CurrentSpace);
    }

    [Fact]
    public void AnUnknownSpace_IsRefused()
    {
        var w = new Walk();
        Assert.False(w.Farm.Do(new EnterSpace("moon")).Ok);
    }

    [Fact]
    public void LeavingWithoutBeingIn_DoesNothing_AndIsNotAnError()
    {
        var w = new Walk();
        Assert.True(w.Farm.Do(new LeaveSpace()).Ok);
        Assert.Null(w.Session.CurrentSpace);
    }

    [Fact]
    public void TheFarmerCannotBeInTwoSpacesAtOnce_EnteringFromASpaceMovesOn()
    {
        var w = new Walk();
        w.Farm.Do(new EnterSpace("forest"));
        w.Farm.Do(new EnterSpace("quarry"));
        Assert.Equal("quarry", w.Session.CurrentSpace?.Id);
        w.Farm.Do(new LeaveSpace());
        Assert.Null(w.Session.CurrentSpace);
        Assert.Same(WalkingFarm.Layout, w.Session.World!.Layout);
    }

    [Fact]
    public void ThePracticeFarm_CannotEnterAnySpace()
    {
        var w = new Walk();
        w.State.Flags[PracticeFarm.Flag] = 1;

        var result = w.Farm.Do(new EnterSpace("forest"));

        Assert.False(result.Ok);
        Assert.Null(w.Session.CurrentSpace);
    }

    [Fact]
    public void ASavedGameInASpace_ComesBackInThatSpace()
    {
        var w = new Walk();
        w.Farm.Do(new EnterSpace("quarry"));
        w.Session.PlaceFarmer(250, 300);

        // A new session over the same state, as after loading a save.
        var loaded = new GameSession(w.State, Farm.Content);
        loaded.AttachWorld(WalkingFarm.Layout);
        loaded.AttachSpaces(SpaceLayoutTests.Spaces);

        Assert.Equal("quarry", loaded.CurrentSpace?.Id);
        Assert.Equal((250f, 300f), (w.State.Player.X, w.State.Player.Y));
        Assert.Same(loaded.CurrentSpace!.Layout, loaded.World!.Layout);
    }

    // A place's layout can change between versions: a remembered spot may now be in the rock, or behind it.
    [Theory]
    [InlineData(480, 200)]   // in the rock face
    [InlineData(40, 60)]     // behind it, where there is no way back
    public void ARememberedSpotThatCanNoLongerBeStoodOn_StartsAtTheSpawn(float x, float y)
    {
        var w = new Walk();
        w.State.Player.Places["quarry"] = new SavedPlace(x, y);

        w.Farm.Do(new EnterSpace("quarry"));

        var spawn = SpaceLayoutTests.Spaces.Single(s => s.Id == "quarry").Layout.Spawn;
        Assert.Equal((spawn.X, spawn.Y), (w.State.Player.X, w.State.Player.Y));
    }

    [Fact]
    public void ASaveStandingWhereTheRockNowIs_ComesBackAtTheSpawn()
    {
        var w = new Walk();
        w.Farm.Do(new EnterSpace("quarry"));
        w.Session.PlaceFarmer(480, 200);

        var loaded = new GameSession(w.State, Farm.Content);
        loaded.AttachWorld(WalkingFarm.Layout);
        loaded.AttachSpaces(SpaceLayoutTests.Spaces);

        var spawn = SpaceLayoutTests.Spaces.Single(s => s.Id == "quarry").Layout.Spawn;
        Assert.Equal("quarry", loaded.CurrentSpace?.Id);
        Assert.Equal((spawn.X, spawn.Y), (w.State.Player.X, w.State.Player.Y));
    }

    [Fact]
    public void ASaveNamingASpaceThatIsGone_ComesBackOnTheFarm()
    {
        var w = new Walk();
        w.State.Player.Space = "moon";
        w.State.Player.Places["farm"] = new SavedPlace(210, 330);
        w.State.Player.X = 5; w.State.Player.Y = 5;

        var loaded = new GameSession(w.State, Farm.Content);
        loaded.AttachWorld(WalkingFarm.Layout);
        loaded.AttachSpaces(SpaceLayoutTests.Spaces);

        Assert.Null(loaded.CurrentSpace);
        Assert.Null(w.State.Player.Space);
        Assert.Equal((210f, 330f), (w.State.Player.X, w.State.Player.Y));
    }

    [Fact]
    public void InASpace_TheTargetsAreItsNodes_NotTheFarm()
    {
        var w = new Walk();
        w.Farm.Do(new EnterSpace("forest"));

        var targets = w.Session.Targets;

        Assert.All(targets, t => Assert.Equal(TargetId.Resource, t.Id.Kind));
        Assert.Equal(SpaceLayoutTests.Spaces.Single(s => s.Id == "forest").Resources.Count, targets.Count);
        var node = SpaceLayoutTests.Spaces.Single(s => s.Id == "forest").Resources[0];
        Assert.Equal(node.Id, w.Session.TargetAt(node.X, node.Y - 10)!.Id.Key);
    }

    // ---- 32.4: gathering from a node ----

    private static ResourceNode NodeOf(string space, string kind) =>
        SpaceLayoutTests.Spaces.Single(s => s.Id == space).Resources.First(r => r.Kind == kind);

    [Fact]
    public void ATappedNode_IsWalkedTo_ThenGathered()
    {
        var w = new Walk();
        w.Farm.Do(new EnterSpace("forest"));
        var tree = NodeOf("forest", ResourceNode.Tree);
        int stamina = w.State.Player.Stamina.Current;

        var started = w.Farm.Do(new GatherNode(tree.Id));
        Assert.True(started.Ok, started.Reason);
        Assert.True(w.Session.IsWalking);
        Assert.Equal(0, w.State.Inventory.CountEverywhere("timber"));

        w.WalkUntilStopped();

        Assert.Equal(1, w.State.Inventory.CountEverywhere("timber"));
        Assert.True(w.State.Player.Stamina.Current < stamina);
    }

    [Fact]
    public void StandingAtTheNode_GathersAtOnce()
    {
        var w = new Walk();
        w.Farm.Do(new EnterSpace("quarry"));
        var rock = NodeOf("quarry", ResourceNode.Rock);
        var stand = w.Session.World!.StandPoint(new TargetId(TargetId.Resource, rock.Id), w.State)!.Value;
        w.Session.PlaceFarmer(stand.X, stand.Y);

        var result = w.Farm.Do(new GatherNode(rock.Id));

        Assert.True(result.Ok, result.Reason);
        Assert.Contains(w.Farm.Events, e => e is NodeGathered g && g.NodeId == rock.Id && g.SpaceId == "quarry" && g.Note.Contains("stone"));
        Assert.False(w.Session.IsWalking);
        Assert.Equal(1, w.State.Inventory.CountEverywhere("stone"));
    }

    [Fact]
    public void WithoutTheTool_TheNodeSaysSo_AndNothingIsTaken()
    {
        var w = new Walk(tools: false);
        w.Farm.Do(new EnterSpace("forest"));
        var tree = NodeOf("forest", ResourceNode.Tree);
        var stand = w.Session.World!.StandPoint(new TargetId(TargetId.Resource, tree.Id), w.State)!.Value;
        w.Session.PlaceFarmer(stand.X, stand.Y);

        var result = w.Farm.Do(new GatherNode(tree.Id));

        Assert.False(result.Ok);
        Assert.Contains("axe", result.Reason, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(0, w.State.Inventory.CountEverywhere("timber"));
    }

    [Fact]
    public void WithoutTheTool_NoWalkStartsEither()
    {
        var w = new Walk(tools: false);
        w.Farm.Do(new EnterSpace("forest"));

        var result = w.Farm.Do(new GatherNode(NodeOf("forest", ResourceNode.Tree).Id));

        Assert.False(result.Ok);
        Assert.False(w.Session.IsWalking);
    }

    [Fact]
    public void WhenTheDaysStockIsGone_NodesStopGiving_AndTheNextMorningRefillsThem()
    {
        var w = new Walk();
        w.Farm.Do(new EnterSpace("forest"));
        var tree = NodeOf("forest", ResourceNode.Tree);
        var stand = w.Session.World!.StandPoint(new TargetId(TargetId.Resource, tree.Id), w.State)!.Value;
        w.Session.PlaceFarmer(stand.X, stand.Y);
        w.State.Player.Stamina.Current = w.State.Player.Stamina.Max;
        int perDay = w.Farm.Do(new Gather("forest")).Ok ? 1 : 0;   // take one the village way too: the stock is the place's, not the node's
        for (int i = 0; i < 40 && w.Farm.Do(new GatherNode(tree.Id)).Ok; i++) { w.State.Player.Stamina.Current = w.State.Player.Stamina.Max; perDay++; }

        Assert.Equal(Farm.Content.Rules.GatherPlaces.Single(p => p.Id == "forest").PerDay, perDay);
        var refused = w.Farm.Do(new GatherNode(tree.Id));
        Assert.False(refused.Ok);
        Assert.Equal(0, w.Session.NodeStock("forest"));

        Simblossom.Domain.Gathering.GatheringService.Refill(w.State);
        Assert.True(w.Session.NodeStock("forest") > 0);
    }

    [Fact]
    public void ANodeFromAnotherSpace_IsNotThere()
    {
        var w = new Walk();
        w.Farm.Do(new EnterSpace("forest"));
        Assert.False(w.Farm.Do(new GatherNode(NodeOf("quarry", ResourceNode.Rock).Id)).Ok);
    }

    [Fact]
    public void InASpace_ThereIsNoBenchToSit_AndNoBedToSleepIn()
    {
        var w = new Walk();
        w.Farm.Do(new EnterSpace("forest"));

        Assert.False(w.Farm.Do(new Sit()).Ok);
        Assert.False(w.Farm.Do(new Sleep()).Ok);
        Assert.False(w.State.Player.Sitting);
    }

    [Fact]
    public void OnTheFarm_NoNodeCanBeGathered()
    {
        var w = new Walk();
        Assert.False(w.Farm.Do(new GatherNode("tree1")).Ok);
    }
}
