using System.Numerics;
using System.Text.Json;
using Simblossom.Contracts;
using Simblossom.Engine.Movement;

namespace Simblossom.Engine.Tests.Movement;

/// <summary>The approved mine designs (10 Dec 2026) as the old quarry and the iron mine wear them: one ore each, and nothing to walk through.</summary>
public class MineArtTests
{
    private static PlaySpace Space(string id) => SpaceLayoutTests.Spaces.Single(s => s.Id == id);

    private static HashSet<string> ManifestKeys()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "assets", "asset-manifest.json"))) dir = dir.Parent;
        using var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(dir!.FullName, "assets", "asset-manifest.json")).TrimStart('﻿'));
        return doc.RootElement.GetProperty("assets").EnumerateArray().Select(a => a.GetProperty("key").GetString()!).ToHashSet(StringComparer.Ordinal);
    }

    [Theory]
    [InlineData("quarry", "scenes/mine_quarry_backdrop", "stone")]
    [InlineData("iron_mine", "scenes/mine_iron_backdrop", "iron")]
    public void AMine_HasItsBackdrop_AndOnlyItsOwnOre(string id, string backdrop, string ore)
    {
        var space = Space(id);
        Assert.Equal(backdrop, space.Backdrop);
        Assert.All(space.Resources, n => Assert.Equal(($"props/seam_{ore}", $"props/seam_{ore}_spent"), (n.Art, n.SpentArt)));
        Assert.Contains(space.Scenery, p => p.Art == $"props/mine_cart_{ore}");
        Assert.Contains(space.Scenery, p => p.Art == $"props/mine_sign_{ore}");
    }

    [Theory]
    [InlineData("quarry", 0)]    // the whole clearing and its rock face in view on entering
    [InlineData("iron_mine", 0)]
    [InlineData("forest", 2)]    // as before
    public void APlace_OpensAtItsOwnZoom(string id, int step)
    {
        Assert.Equal(step, Space(id).StartZoom);
        Assert.InRange(step, 0, Space(id).Layout.ZoomSteps.Count - 1);
    }

    [Fact]
    public void TheForest_StaysAsItWas()
    {
        var forest = Space("forest");
        Assert.Null(forest.Backdrop);
        Assert.Empty(forest.Scenery);
    }

    [Fact]
    public void EveryPictureAPlaceNames_IsInTheManifest()
    {
        var keys = ManifestKeys();
        foreach (var space in SpaceLayoutTests.Spaces)
        {
            var named = space.Resources.SelectMany(n => new[] { n.Art, n.SpentArt }).Concat(space.Scenery.Select(p => p.Art)).Append(space.Backdrop).OfType<string>();
            Assert.All(named, key => Assert.True(keys.Contains(key), $"{space.Id}: {key}"));
        }
    }

    [Theory]
    [InlineData("quarry")]
    [InlineData("iron_mine")]
    public void TheThingsStandingInAMine_CannotBeWalkedThrough(string id)
    {
        var space = Space(id);
        var world = new FarmWorld(space.Layout, new Farm().State);
        Assert.NotEmpty(space.Scenery);
        foreach (var piece in space.Scenery) Assert.False(world.Grid.IsFreeAt(piece.X, piece.Y), $"{piece.Art} at {piece.X},{piece.Y} can be walked through");
    }

    [Theory]
    [InlineData("quarry", 676, 240)]   // behind the stone hoist
    [InlineData("iron_mine", 660, 240)] // inside the tunnel mouth
    public void TheHoistAndTheTunnel_CannotBeWalkedInto(string id, float x, float y)
    {
        var world = new FarmWorld(Space(id).Layout, new Farm().State);
        Assert.False(world.Grid.IsFreeAt(x, y));
    }

    [Theory]
    [InlineData("quarry")]
    [InlineData("iron_mine")]
    public void TheEndsOfTheRockFace_AreClosedToTheEdgeOfTheMap(string id)
    {
        var space = Space(id);
        var world = new FarmWorld(space.Layout, new Farm().State);
        var spawn = new Vector2(space.Layout.Spawn.X, space.Layout.Spawn.Y);
        // The grass outside the crescent, level with its upper half: no way round either end.
        foreach (float x in new[] { 40f, space.Layout.Width - 40 })
        {
            var cell = world.Grid.NearestFree(x, 300);
            if (cell is null) continue;
            var there = world.Grid.Centre(cell.Value.Col, cell.Value.Row);
            if (there.Y < 400) Assert.Null(world.FindPath(spawn, there));
        }
    }

    // ---- which picture a node shows ----

    private static readonly ResourceNode Seam = new("n", ResourceNode.Ore, 0, 0, "props/seam_iron", "props/seam_iron_spent");

    [Fact]
    public void ASeam_ShowsItsOre_AndItsWorkedOutPicture_AtTheSizeDrawn()
    {
        Assert.Equal(("props/seam_iron", 1f), NodePictures.For(Seam, spent: false));
        Assert.Equal(("props/seam_iron_spent", 1f), NodePictures.For(Seam, spent: true));
    }

    [Fact]
    public void ATree_LeavesAStump_AndARockWithoutASpentPicture_Shrinks()
    {
        var tree = new ResourceNode("t", ResourceNode.Tree, 0, 0, "props/oak");
        Assert.Equal(("props/oak", NodePictures.TreeScale), NodePictures.For(tree, spent: false));
        Assert.Equal(("props/stump", NodePictures.StumpScale), NodePictures.For(tree, spent: true));
        var rock = new ResourceNode("r", ResourceNode.Rock, 0, 0, "props/rock");
        Assert.Equal(("props/rock", NodePictures.RockScale), NodePictures.For(rock, spent: false));
        Assert.Equal(("props/rock", NodePictures.SpentRockScale), NodePictures.For(rock, spent: true));
    }
}
