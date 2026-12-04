using Simblossom.Contracts;

namespace Simblossom.Engine.Tests;

public class TagLayoutTests
{
    private static readonly TagRect View = new(0, 0, 900, 400);

    [Fact]
    public void ClearTags_DoNotMove()
    {
        var tags = new[] { new TagRect(100, 100, 90, 32), new TagRect(400, 200, 90, 32) };
        Assert.Equal(tags, TagLayout.Resolve(tags, [], View));
    }

    [Fact]
    public void TagsOnTopOfEachOther_AreSeparated()
    {
        var tags = new[] { new TagRect(100, 100, 90, 32), new TagRect(110, 108, 90, 32), new TagRect(95, 112, 90, 32) };
        var r = TagLayout.Resolve(tags, [], View);
        for (int i = 0; i < r.Count; i++)
            for (int j = i + 1; j < r.Count; j++) Assert.False(r[i].Overlaps(r[j]), $"{i} and {j}");
    }

    [Fact]
    public void TheHigherTagKeepsItsPlace()
    {
        var tags = new[] { new TagRect(100, 100, 90, 32), new TagRect(110, 108, 90, 32) };
        var r = TagLayout.Resolve(tags, [], View);
        Assert.Equal(tags[0], r[0]);
        Assert.True(r[1].Y > r[0].Bottom);
    }

    [Fact]
    public void ATagUnderTheHud_IsMovedClear()
    {
        var hud = new[] { new TagRect(0, 0, 900, 90) };
        var r = TagLayout.Resolve([new TagRect(300, 50, 90, 32)], hud, View);
        Assert.False(r[0].Overlaps(hud[0]));
    }

    [Fact]
    public void ATagNearTheBottomHud_GoesUp()
    {
        var hud = new[] { new TagRect(0, 300, 900, 100) };
        var r = TagLayout.Resolve([new TagRect(300, 310, 90, 32)], hud, View);
        Assert.False(r[0].Overlaps(hud[0]));
        Assert.True(r[0].Y < 300);
    }

    [Fact]
    public void TagsStayOnScreen()
    {
        var r = TagLayout.Resolve([new TagRect(-30, 390, 90, 32)], [], View);
        Assert.True(r[0].X >= 0 && r[0].Bottom <= 400);
    }

    [Fact]
    public void ResultKeepsTheInputOrder()
    {
        var tags = new[] { new TagRect(100, 300, 90, 32), new TagRect(100, 100, 90, 32) };
        var r = TagLayout.Resolve(tags, [], View);
        Assert.Equal(300, r[0].Y);
        Assert.Equal(100, r[1].Y);
    }
}
