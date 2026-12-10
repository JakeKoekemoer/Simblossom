using Simblossom.Contracts;

namespace Simblossom.Engine.Tests;

/// <summary>32.3 and 32.5: the shape of a mine's cliff, drawn and walked from one definition.</summary>
public class PlaySpaceTests
{
    private static readonly CliffArc Cliff = new(500, 330, 420, 260, 70, 200, 340);

    [Fact]
    public void TheCrescentOutline_IsAClosedBand_BetweenTheTwoArcs()
    {
        var outline = Cliff.Outline(10);
        Assert.Equal(22, outline.Count);   // 11 points out, 11 back
        // The outer arc is further from the centre than the inner one, all the way along.
        for (int i = 0; i <= 10; i++)
        {
            double outer = Math.Sqrt(Math.Pow((outline[i].X - 500) / 420, 2) + Math.Pow((outline[i].Y - 330) / 260, 2));
            var inner = outline[21 - i];
            double inside = Math.Sqrt(Math.Pow((inner.X - 500) / 420, 2) + Math.Pow((inner.Y - 330) / 260, 2));
            Assert.True(inside < outer, $"step {i}: inner {inside} outer {outer}");
        }
    }

    [Fact]
    public void ItIsAHalfCrescent_OpeningToTheSouth()
    {
        var outline = Cliff.Outline(12);
        // Angles 200 to 340 degrees (y up on screen is negative): the whole band sits north of the centre.
        Assert.All(outline, p => Assert.True(p.Y <= 330 + 0.01f, $"{p} is south of the centre"));
    }

    [Fact]
    public void TheBlockers_FollowTheBand_WithNoGapForAFarmer()
    {
        var blockers = Cliff.Blockers("cliff", 28);
        Assert.Equal(29, blockers.Count);
        Assert.All(blockers, b => Assert.True(b.IsEllipse));
        // Neighbours overlap: the distance between centres is below the ellipse's width, so nothing can pass between them.
        for (int i = 1; i < blockers.Count; i++)
        {
            double gap = Math.Sqrt(Math.Pow(blockers[i].X - blockers[i - 1].X, 2) + Math.Pow(blockers[i].Y - blockers[i - 1].Y, 2));
            Assert.True(gap < blockers[i].W * 2, $"{gap} apart at {i}");
        }
    }

    [Fact]
    public void ANodeKnowsWhereItStandsAndWhatItLooksLike()
    {
        var space = new PlaySpace("forest", "The forest", null!, [new ResourceNode("tree1", ResourceNode.Tree, 100, 200, "props/oak")], null, "meadow");
        Assert.Equal("props/oak", space.Node("tree1")!.Art);
        Assert.Null(space.Node("nothing"));
    }
}
