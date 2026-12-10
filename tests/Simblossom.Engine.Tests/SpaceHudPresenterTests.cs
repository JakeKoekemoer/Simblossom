using Simblossom.Contracts;

namespace Simblossom.Engine.Tests;

/// <summary>32.5: what the round action button offers in a play space.</summary>
public class SpaceHudPresenterTests
{
    private static readonly ResourceNode Tree = new("t", ResourceNode.Tree, 100, 100, "props/oak");
    private static readonly ResourceNode Rock = new("r", ResourceNode.Rock, 300, 100, "props/rock");
    private static readonly ResourceNode Ore = new("o", ResourceNode.Ore, 500, 100, "props/ore");

    [Fact]
    public void ByATree_ItIsChop_ByRockOrOre_ItIsMine()
    {
        Assert.Equal(("Chop", "ui/icons/axe"), (SpaceHudPresenter.For(Tree).Label, SpaceHudPresenter.For(Tree).Icon));
        Assert.Equal("Mine", SpaceHudPresenter.For(Rock).Label);
        Assert.Equal("ui/icons/pickaxe", SpaceHudPresenter.For(Ore).Icon);
    }

    [Fact]
    public void AwayFromEverything_ItIsLeave()
    {
        var action = SpaceHudPresenter.For(null);
        Assert.Equal("Leave", action.Label);
        Assert.True(action.IsLeave);
        Assert.Null(action.NodeId);
    }

    [Fact]
    public void Nearest_PicksTheCloserOne_WithinReach_AndNothingBeyond()
    {
        var nodes = new[] { Tree, Rock };
        // Standing where the farmer stands to use the rock.
        var near = SpaceHudPresenter.Nearest(nodes, Rock.X + 3, Rock.Y + ResourceNode.StandOffset, 24);
        Assert.Equal("r", near?.Id);
        Assert.Null(SpaceHudPresenter.Nearest(nodes, 700, 400, 24));
    }

    [Fact]
    public void TheStockLine_SaysWhatIsLeft_OrThatItComesBack()
    {
        Assert.Equal("9 of 12 timber left today", SpaceHudPresenter.StockText("Timber", 9, 12));
        Assert.Contains("comes back by morning", SpaceHudPresenter.StockText("Stone", 0, 8));
    }
}
