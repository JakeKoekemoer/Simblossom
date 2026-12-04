using Simblossom.Domain.Content;
using Simblossom.Domain.Village;

namespace Simblossom.Domain.Tests.Village;

public class ResidentLinesTests
{
    private static readonly GameContent Content = TestContent.Real;

    [Fact]
    public void EveryResident_HasThreeLinesForEachLaterChapterAndAfterAnEnding()
    {
        foreach (var r in Content.Residents.Values)
        {
            foreach (string chapter in new[] { "ch3", "ch4", "ch5", "ch6" })
            {
                Assert.True(r.Lines.TryGetValue(chapter, out var lines), $"{r.Id} has no {chapter} lines");
                Assert.Equal(3, lines!.Count);
                Assert.All(lines, l => Assert.False(string.IsNullOrWhiteSpace(l)));
            }
        }
    }

    [Fact]
    public void TheChaptersOwnLines_AreChosenByTheChapter_AndAfterAnEndingThePostGameOnes()
    {
        var shopkeeper = Content.Resident("shopkeeper");

        Assert.Equal(shopkeeper.Lines["ch1"], FriendshipService.LinesFor(shopkeeper, 1));
        Assert.Equal(shopkeeper.Lines["ch3"], FriendshipService.LinesFor(shopkeeper, 3));
        Assert.Equal(shopkeeper.Lines["ch4"], FriendshipService.LinesFor(shopkeeper, 4));
        Assert.Equal(shopkeeper.Lines["ch5"], FriendshipService.LinesFor(shopkeeper, 5));
        Assert.Equal(shopkeeper.Lines["ch6"], FriendshipService.LinesFor(shopkeeper, 6));
        Assert.NotEqual(shopkeeper.Lines["ch1"][0], shopkeeper.Lines["ch6"][0]);
    }

    [Fact]
    public void NoLine_ContainsAClockOrACountdown()
    {
        foreach (var line in Content.Residents.Values.SelectMany(r => r.Lines.Values).SelectMany(l => l))
        {
            Assert.DoesNotContain("deadline", line, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("hurry up", line, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public void ThePooledSlipNotes_AndTheReveal_StayOnTheClueMap()
    {
        var reveal = string.Join(' ', Content.Story.Scene("ch5_reveal")!.Lines.Select(l => l.Text));

        Assert.Contains("Slip #20", reveal);
        Assert.Contains("consolidated order", reveal);
        Assert.Contains("Habit from a job I didn't like much", reveal);
        Assert.Contains("the school cook", reveal, StringComparison.OrdinalIgnoreCase);
    }
}
