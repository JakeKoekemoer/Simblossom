using Simblossom.Contracts;

namespace Simblossom.Engine.Tests;

/// <summary>
/// 31.7 (play-test): what the cards used to offer as text buttons now lives on the round action button. The main button is the current task;
/// when there is more than one, smaller icons round it change the task.
/// </summary>
public class ActionButtonPresenterTests
{
    private static ActionChoice Choice(string id, bool main = false) => new(id, id, "ui/icons/hoe", main);

    [Fact]
    public void WithOneAction_ThereAreNoSatellites()
    {
        var layout = ActionButtonPresenter.Arrange([Choice("a", main: true)], null)!;
        Assert.Equal("a", layout.Current.Id);
        Assert.Empty(layout.Others);
    }

    [Fact]
    public void NoActions_ArrangeNothing() =>
        Assert.Null(ActionButtonPresenter.Arrange([], null));

    [Fact]
    public void TheCurrentTask_IsTheFirstMainOne_WhenNothingWasChosen()
    {
        var layout = ActionButtonPresenter.Arrange([Choice("upgrades"), Choice("bed", main: true), Choice("cook")], null)!;
        Assert.Equal("bed", layout.Current.Id);
        Assert.Equal(["upgrades", "cook"], layout.Others.Select(o => o.Id));
    }

    [Fact]
    public void ChoosingASatellite_MakesItTheCurrentTask_AndTheOldOneAnother()
    {
        var all = new[] { Choice("bed", main: true), Choice("cook"), Choice("upgrades") };
        var layout = ActionButtonPresenter.Arrange(all, "cook")!;
        Assert.Equal("cook", layout.Current.Id);
        Assert.Equal(["bed", "upgrades"], layout.Others.Select(o => o.Id));   // the order of the rest never shuffles
    }

    [Fact]
    public void AChoiceThatIsNoLongerOffered_FallsBackToTheDefault()
    {
        var layout = ActionButtonPresenter.Arrange([Choice("bed", main: true), Choice("cook")], "gone")!;
        Assert.Equal("bed", layout.Current.Id);
    }

    [Fact]
    public void NoMainTask_TheFirstIsCurrent() =>
        Assert.Equal("x", ActionButtonPresenter.Arrange([Choice("x"), Choice("y")], null)!.Current.Id);

    [Fact]
    public void NoMoreThanFourSatellitesAreShown()
    {
        var all = Enumerable.Range(0, 9).Select(i => Choice($"a{i}", main: i == 0)).ToList();
        Assert.Equal(ActionButtonPresenter.MaxSatellites, ActionButtonPresenter.Arrange(all, null)!.Others.Count);
    }

    [Theory]
    [InlineData("farm.card.bed", "Sleep")]
    [InlineData("farm.card.kitchen", "Cook")]
    [InlineData("farm.card.upgrades", "Upgrades")]
    [InlineData("farm.card.eggs", "Eggs")]
    [InlineData("farm.plotcard.details", "Details")]
    [InlineData("farm.decor.putaway", "Put away")]
    public void EachTask_HasAShortLabelThatFitsTheButton(string id, string label) =>
        Assert.Equal(label, ActionButtonPresenter.LabelFor(id, "whatever the card said"));

    [Fact]
    public void TheDigUpConfirmation_ReadsAsAQuestion_NotAColour()
    {
        Assert.Equal("Dig up", ActionButtonPresenter.LabelFor("farm.plotcard.digup", "Dig up"));
        Assert.Equal("Sure?", ActionButtonPresenter.LabelFor("farm.plotcard.digup", "Tap again to dig up"));
    }

    [Fact]
    public void ASprinklerCount_IsDroppedFromTheShortLabel() =>
        Assert.Equal("Sprinkler", ActionButtonPresenter.LabelFor("farm.plotcard.sprinkler", "Sprinkler (2)"));

    [Fact]
    public void AnUnknownTask_UsesItsOwnWords_Trimmed() =>
        Assert.Equal("A very lon…", ActionButtonPresenter.LabelFor("farm.card.new", "A very long label indeed"));

    [Fact]
    public void EveryKnownTask_HasAnIconThatExists()
    {
        string[] ids = ["farm.card.bed", "farm.card.kitchen", "farm.card.upgrades", "farm.card.storage", "farm.card.waterbeds", "farm.card.eggs",
            "farm.card.stock", "farm.card.honey", "farm.card.apples", "farm.card.beds", "farm.card.clearlot", "farm.plotcard.sprinkler", "farm.plotcard.sprinkler_quality",
            "farm.plotcard.pickup", "farm.plotcard.digup", "farm.plotcard.details", "farm.decor.sit", "farm.decor.move", "farm.decor.putaway", "farm.pond.almanac"];
        string root = AppContext.BaseDirectory;
        while (!File.Exists(Path.Combine(root, "Simblossom.sln"))) root = Directory.GetParent(root)!.FullName;
        var manifest = System.Text.Json.JsonDocument.Parse(File.ReadAllText(Path.Combine(root, "assets", "asset-manifest.json")));
        var keys = manifest.RootElement.GetProperty("assets").EnumerateArray().Select(a => a.GetProperty("key").GetString()).ToHashSet();
        foreach (string id in ids)
            Assert.Contains(ActionButtonPresenter.IconFor(id), keys);
    }

    // ---- where the satellites sit ----

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public void TheSatellites_StayOnScreen_ClearOfTheButtonAndEachOther_AndOfTheMoon(int count)
    {
        foreach (bool left in new[] { false, true })
        {
            var rects = ActionButtonPresenter.SatelliteRects(count, left);
            Assert.Equal(count, rects.Count);
            var button = new TagRect(left ? 29 : 806, 316, 80, 80);
            var moon = new TagRect(left ? 119 : 752, 350, 44, 44);
            for (int i = 0; i < rects.Count; i++)
            {
                var r = rects[i];
                Assert.True(r.X >= 0 && r.Y >= 0 && r.Right <= TapGuard.DesignWidth && r.Bottom <= TapGuard.DesignHeight, $"{r} is off screen");
                Assert.False(Overlaps(r, button), $"{r} covers the button");
                Assert.False(Overlaps(r, moon), $"{r} covers the moon");
                for (int j = i + 1; j < rects.Count; j++) Assert.False(Overlaps(r, rects[j]), $"{r} overlaps {rects[j]}");
            }
        }
    }

    [Fact]
    public void LeftHanded_MirrorsTheArc()
    {
        var right = ActionButtonPresenter.SatelliteRects(3, false);
        var left = ActionButtonPresenter.SatelliteRects(3, true);
        for (int i = 0; i < 3; i++)
        {
            // The button itself mirrors from x = 806 to x = 29, i.e. about its own centre: 846 <-> 69.
            double expected = 69 - (right[i].X + right[i].W / 2 - 846);
            Assert.Equal(expected, left[i].X + left[i].W / 2, 3);
            Assert.Equal(right[i].Y, left[i].Y, 3);
        }
    }

    [Fact]
    public void ASatelliteIsAtLeast_FortyEightUnits_ForAFinger()
    {
        // Touch targets are at least 48 design units, or have the room to be tapped reliably: the satellite is drawn 38 across, tapped across 48.
        Assert.True(ActionButtonPresenter.SatelliteSize >= 38);
        Assert.True(ActionButtonPresenter.SatelliteTap >= 48);
    }

    private static bool Overlaps(TagRect a, TagRect b) => a.X < b.Right && b.X < a.Right && a.Y < b.Bottom && b.Y < a.Bottom;
}

public class ActionButtonTapGuardTests
{
    [Fact]
    public void TheSatellites_AreGuarded_WhenShown_AndNotWhenAbsent()
    {
        // A tap on the first satellite's centre: guarded only while that satellite exists.
        var r = ActionButtonPresenter.SatelliteRects(1, false)[0];
        double x = r.X + r.W / 2, y = r.Y + r.H / 2;
        Assert.True(TapGuard.IsGuarded(x, y, TapGuard.DesignWidth, TapGuard.DesignHeight, false, satellites: 1));
        Assert.False(TapGuard.IsGuarded(x, y, TapGuard.DesignWidth, TapGuard.DesignHeight, false, satellites: 0));
    }

    [Fact]
    public void LeftHanded_GuardsTheMirroredSatellite()
    {
        var r = ActionButtonPresenter.SatelliteRects(2, true)[1];
        Assert.True(TapGuard.IsGuarded(r.X + r.W / 2, r.Y + r.H / 2, TapGuard.DesignWidth, TapGuard.DesignHeight, true, satellites: 2));
    }
}
