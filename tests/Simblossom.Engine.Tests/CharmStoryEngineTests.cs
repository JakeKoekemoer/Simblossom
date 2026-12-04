using Simblossom.Contracts;
using Simblossom.Domain.Story;
using Simblossom.Engine.Tests.Movement;

namespace Simblossom.Engine.Tests;

/// <summary>SB-22: tidying in the story: the optional task, the toast, the journal, the Morning summary row and the market regular.</summary>
public class CharmStoryEngineTests
{
    private static IEnumerable<ClutterSpot> Start => WalkingFarm.Layout.ClutterSpots.Where(s => s.Lot is null);

    [Fact]
    public void ClearingClutter_CountsTowardsTheYardTask()
    {
        var w = new WalkingFarm();
        w.Farm.State.Notes[StoryService.DoneNote] = "p1";
        w.Farm.Do(new ClearClutter(Start.First(s => s.Kind == "rubbish").Id));
        w.WalkUntilStopped();

        Assert.Equal(1, w.Farm.State.Flags.GetValueOrDefault(Stats.Clutter));
    }

    [Fact]
    public void ClearingAllTwelve_FinishesTheTask_WithTheToast_AndTheShopkeepersThanks()
    {
        var w = new WalkingFarm();
        w.Farm.State.Notes[StoryService.DoneNote] = "p1";
        w.Farm.State.Wallet.Coins = 0;
        foreach (var spot in Start)
        {
            w.Farm.Do(new ClearClutter(spot.Id));
            w.WalkUntilStopped();
            w.Farm.State.Player.Stamina.Current = 100; // the walk and the clearing cost a little each time
        }

        Assert.True(StoryService.IsDone(w.Farm.State, "x_tidy"));
        Assert.Contains(w.Farm.Events, e => e is ToastEvent t && t.Text == "The yard looks like someone lives here.");
        Assert.Equal(20, w.Farm.State.Resident("shopkeeper").Points);
        Assert.Equal(12, w.Farm.State.ClearedClutter.Count);
    }

    [Fact]
    public void TheJournal_ListsTheOptionalTask_OnceTheCottageIsOpen_AndMarksItOptional()
    {
        var farm = new Farm();
        Assert.DoesNotContain(farm.Session.BuildJournal().Chapters[0].Objectives, o => o.Id == "x_tidy");

        farm.State.Notes[StoryService.DoneNote] = "p1";
        var row = farm.Session.BuildJournal().Chapters[0].Objectives.Single(o => o.Id == "x_tidy");

        Assert.True(row.Optional);
        Assert.Equal(12, row.Target);
        Assert.False(row.Done);
    }

    [Fact]
    public void TheTaskChip_NeverAsksForTheOptionalTask()
    {
        var farm = new Farm();
        farm.State.Notes[StoryService.DoneNote] = "p1,p2,p3,p4";
        Assert.DoesNotContain("Tidy", farm.Session.StoryTaskText());
    }

    [Fact]
    public void WhenTheLabelChangedOvernight_TheMorningSummaryHasARow_WithAShortcutToTheCharmSheet()
    {
        var farm = new Farm();
        _ = farm.Session.Snapshot;
        farm.Do(new Sleep()); // the first morning only remembers how the farm looks
        farm.State.BuildingLevels["cottage"] = 10;
        farm.State.BuildingLevels["shed"] = 10;
        farm.State.BuildingLevels["coop"] = 10;
        farm.Session.Touch();

        farm.Do(new Sleep());

        var rows = farm.Last<DayEnded>().Summary.Rows;
        var row = rows.Single(r => r.Text.StartsWith("Your farm now looks", StringComparison.Ordinal));
        Assert.Equal("charm", row.Shortcut);
        Assert.Contains("prices", row.Text);
    }

    [Fact]
    public void WhenTheLabelDidNotChange_ThereIsNoCharmRow()
    {
        var farm = new Farm();
        farm.Do(new Sleep());
        farm.Do(new Sleep());
        Assert.DoesNotContain(farm.Last<DayEnded>().Summary.Rows, r => r.Text.StartsWith("Your farm now looks", StringComparison.Ordinal));
    }

    [Fact]
    public void TheMarketRegular_SaysTheBuntingLine_OnlyWhileBuntingStands()
    {
        var farm = new Farm();
        farm.State.Flags[StoryService.ChapterFlag] = 3;
        farm.State.Flags[GameSession.BuntingFlag] = 1;
        var regular = Farm.Content.Resident("market_regular");
        // Three everyday lines for chapter 3, then the bunting line.
        var lines = Simblossom.Domain.Village.FriendshipService.LinesFor(regular, 3, bunting: true);
        Assert.Equal("Walked past your place. The bunting's a nice touch.", lines[^1]);
        Assert.DoesNotContain(Simblossom.Domain.Village.FriendshipService.LinesFor(regular, 3), l => l.Contains("bunting"));
    }
}
