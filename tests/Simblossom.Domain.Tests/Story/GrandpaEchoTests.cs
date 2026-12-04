using Simblossom.Domain.Content;

namespace Simblossom.Domain.Tests.Story;

/// <summary>P19 (OWN G29 to G33): Grandpa is a memory only. The adult story echoes him once, in the arrival scene, and depends on him nowhere.</summary>
public class GrandpaEchoTests
{
    private static readonly GameContent Content = TestContent.Real;

    [Fact]
    public void TheArrivalLetter_IsFollowedByAThoughtOfGrandpa()
    {
        var lines = Content.Story.Scenes["p0_letter"].Lines;

        Assert.Equal("letter", lines[0].Speaker);
        Assert.Equal("farmer", lines[^1].Speaker);
        Assert.Contains("Grandpa", lines[^1].Text);
    }

    [Fact]
    public void NoOtherScene_MentionsGrandpa_SoTheLeaseStoryStandsOnItsOwn()
    {
        foreach (var (id, scene) in Content.Story.Scenes)
        {
            if (id == "p0_letter") continue;
            Assert.DoesNotContain(scene.Lines, l => l.Text.Contains("Grandpa", StringComparison.OrdinalIgnoreCase) || (l.Choices ?? []).Any(c => c.Text.Contains("Grandpa", StringComparison.OrdinalIgnoreCase)));
        }
    }
}
