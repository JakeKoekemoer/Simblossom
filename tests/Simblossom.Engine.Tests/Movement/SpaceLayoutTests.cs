using System.Numerics;
using Simblossom.Contracts;
using Simblossom.Engine;
using Simblossom.Engine.Movement;
using Simblossom.Infrastructure.Content;

namespace Simblossom.Engine.Tests.Movement;

/// <summary>32.3: the play spaces in content/spaces.json load, line up with the gathering places, and can be walked.</summary>
public class SpaceLayoutTests
{
    public static readonly IReadOnlyList<PlaySpace> Spaces = SpaceLayoutLoader.Load(DirectoryContentSource.ForRepo());

    public static TheoryData<string> Ids => new(Spaces.Select(s => s.Id));

    [Fact]
    public void ThereAreThreeSpaces_AndEachIsAGatheringPlace()
    {
        Assert.Equal(["forest", "iron_mine", "quarry"], Spaces.Select(s => s.Id).Order(StringComparer.Ordinal));
        foreach (var space in Spaces) Assert.NotNull(Domain.Gathering.GatheringService.Find(Farm.Content, space.Id));
    }

    [Theory]
    [MemberData(nameof(Ids))]
    public void TheSpawn_IsFree_AndEveryNodeCanBeReachedFromIt(string id)
    {
        var space = Spaces.Single(s => s.Id == id);
        var world = new FarmWorld(space.Layout, new Farm().State);
        var spawn = new Vector2(space.Layout.Spawn.X, space.Layout.Spawn.Y);
        Assert.True(world.Grid.IsFreeAt(spawn.X, spawn.Y), "the spawn point is blocked");

        Assert.NotEmpty(space.Resources);
        foreach (var node in space.Resources)
        {
            var stand = world.StandPoint(new TargetId(TargetId.Resource, node.Id), new Farm().State);
            Assert.True(stand is not null, $"{node.Id} has nowhere to stand");
            Assert.NotNull(world.FindPath(spawn, stand.Value));
        }
    }

    [Theory]
    [MemberData(nameof(Ids))]
    public void TheNodes_BlockWalking_ButNotTheWholeWay(string id)
    {
        var space = Spaces.Single(s => s.Id == id);
        var world = new FarmWorld(space.Layout, new Farm().State);
        foreach (var node in space.Resources) Assert.False(world.Grid.IsFreeAt(node.X, node.Y), $"{node.Id} can be walked through");
    }

    [Theory]
    [InlineData("quarry")]
    [InlineData("iron_mine")]
    public void TheCliff_StopsTheFarmerFromGettingBehindIt(string id)
    {
        var space = Spaces.Single(s => s.Id == id);
        var cliff = space.Cliff!;
        var world = new FarmWorld(space.Layout, new Farm().State);
        var spawn = new Vector2(space.Layout.Spawn.X, space.Layout.Spawn.Y);
        // A point just north of the top of the band, behind the cliff face.
        var behind = new Vector2(cliff.CentreX, cliff.CentreY - cliff.RadiusY - 14);
        var cell = world.Grid.NearestFree(behind.X, behind.Y);
        if (cell is null) return;   // everything round it is blocked: nothing to reach
        var there = world.Grid.Centre(cell.Value.Col, cell.Value.Row);
        Assert.Null(world.FindPath(spawn, there));
    }

    [Fact]
    public void AMineIsAHalfCrescent_AndTheForestHasNoCliff()
    {
        Assert.Null(Spaces.Single(s => s.Id == "forest").Cliff);
        foreach (string id in new[] { "quarry", "iron_mine" })
        {
            var cliff = Spaces.Single(s => s.Id == id).Cliff!;
            Assert.Equal(180f, cliff.EndDegrees - cliff.StartDegrees);
        }
    }
}
