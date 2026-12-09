using Simblossom.Contracts;
using Simblossom.Engine.Tests.Movement;

namespace Simblossom.Engine.Tests;

/// <summary>31.6: "Show the clutter" marks every bit of clutter left and every empty decor spot, and nothing else.</summary>
public class TidyMarksTests
{
    [Fact]
    public void ANewFarm_MarksItsTwelvePiecesOfClutter()
    {
        var w = new WalkingFarm();
        var marks = TidyMarks.Of(WalkingFarm.Layout, w.Farm.State);
        Assert.Equal(12, marks.Count(m => m.Kind == TidyMarkKind.Clutter));
    }

    [Fact]
    public void ClearedClutter_IsNoLongerMarked()
    {
        var w = new WalkingFarm();
        var spot = WalkingFarm.Layout.ClutterSpots.First(s => s.Lot is null);
        w.Farm.State.ClearedClutter.Add(spot.Id);

        var marks = TidyMarks.Of(WalkingFarm.Layout, w.Farm.State);

        Assert.Equal(11, marks.Count(m => m.Kind == TidyMarkKind.Clutter));
        Assert.DoesNotContain(marks, m => m.Kind == TidyMarkKind.Clutter && m.X == spot.X && m.Y == spot.Y);
    }

    [Fact]
    public void ClutterOnLandNotYetBought_IsNotMarked()
    {
        var w = new WalkingFarm();
        var parcel = WalkingFarm.Layout.ClutterSpots.First(s => s.Lot == "east");
        Assert.DoesNotContain(TidyMarks.Of(WalkingFarm.Layout, w.Farm.State), m => m.X == parcel.X && m.Y == parcel.Y);

        w.Farm.State.Flags["lot.owned.east"] = 1;
        Assert.Contains(TidyMarks.Of(WalkingFarm.Layout, w.Farm.State), m => m.Kind == TidyMarkKind.Clutter && m.X == parcel.X && m.Y == parcel.Y);
    }

    [Fact]
    public void AnEmptyDecorSpot_IsMarked_UntilSomethingStandsOnIt()
    {
        var w = new WalkingFarm();
        var spot = Simblossom.Engine.DecorField.Present(WalkingFarm.Layout, w.Farm.State).First();
        Assert.Contains(TidyMarks.Of(WalkingFarm.Layout, w.Farm.State), m => m.Kind == TidyMarkKind.EmptyDecor && m.X == spot.X && m.Y == spot.Y);

        w.Farm.State.PlacedDecor[spot.Id] = "bird_bath";

        Assert.DoesNotContain(TidyMarks.Of(WalkingFarm.Layout, w.Farm.State), m => m.Kind == TidyMarkKind.EmptyDecor && m.X == spot.X && m.Y == spot.Y);
    }

    [Fact]
    public void TheMarksSayWhichKindEachIs_SoTheDrawingNeverReliesOnColourAlone()
    {
        var w = new WalkingFarm();
        var marks = TidyMarks.Of(WalkingFarm.Layout, w.Farm.State);
        Assert.Contains(marks, m => m.Kind == TidyMarkKind.Clutter);
        Assert.Contains(marks, m => m.Kind == TidyMarkKind.EmptyDecor);
    }
}
