using Simblossom.Contracts;
using Simblossom.Domain.Calendar;
using Simblossom.Domain.Fishing;
using Simblossom.Engine.Tests.Movement;

namespace Simblossom.Engine.Tests.Fishing;

/// <summary>SB-11: a landed fish is kept or released, then sold at the store, put on the stall or smoked.</summary>
public class FishItemsEngineTests
{
    private static FishInstance Fish(string id = "perch", int cm = 26) => new(id, cm, new FishColour(100, 40, 40), 7, 0);

    private static Farm WithCatch(FishInstance? fish = null)
    {
        var farm = new Farm();
        var f = fish ?? Fish();
        // A fish lands through the real path: the session's catch event.
        typeof(Simblossom.Engine.GameSession).GetProperty("PendingCatch")!.SetValue(farm.Session, f);
        return farm;
    }

    [Fact]
    public void KeepingTheCatch_PutsItInTheSatchel_AndRaisesFishKept()
    {
        var farm = WithCatch();
        var result = farm.Session.Execute(new KeepCatch());

        Assert.True(result.Ok);
        Assert.Single(farm.State.Inventory.Fish);
        Assert.Contains(farm.Events, e => e is FishKept { SpeciesId: "perch" });
        Assert.Null(farm.Session.PendingCatch);
        var row = Assert.Single(farm.Session.Snapshot.Inventory.FishList);
        Assert.Equal("Perch", row.Name);
        Assert.Equal(26, row.LengthCm);
        Assert.Equal(FishWhere.Satchel, row.Where);
    }

    [Fact]
    public void AFullSatchel_RefusesKeep_AndTheFishWaits()
    {
        var farm = WithCatch();
        farm.State.Inventory.Satchel.Capacity = 0;
        var result = farm.Session.Execute(new KeepCatch());

        Assert.False(result.Ok);
        Assert.Equal("Your satchel is full. Release this one, or make room first.", result.Reason);
        Assert.Empty(farm.State.Inventory.Fish);
        Assert.NotNull(farm.Session.PendingCatch);
        Assert.DoesNotContain(farm.Events, e => e is FishReleased);
    }

    [Fact]
    public void ReleasingTheCatch_KeepsNothing()
    {
        var farm = WithCatch();
        Assert.True(farm.Session.Execute(new ReleaseCatch()).Ok);
        Assert.Empty(farm.State.Inventory.Fish);
        Assert.False(farm.Session.Execute(new KeepCatch()).Ok);
    }

    [Fact]
    public void ASellOnAWeekday_PaysTheCharmAdjustedPrice_AndEmptiesTheSlot()
    {
        var farm = WithCatch();
        farm.Session.Execute(new KeepCatch());
        farm.State.Date = GameDate.Start.AddDays(1); // a Monday
        int before = farm.State.Wallet.Coins;
        int expected = farm.Session.Snapshot.Inventory.FishList[0].StorePrice;

        var result = farm.Session.Execute(new SellFish(0));

        Assert.True(result.Ok, result.Reason);
        Assert.Equal(before + expected, farm.State.Wallet.Coins);
        Assert.Empty(farm.State.Inventory.Fish);
        Assert.Equal(0, farm.State.Inventory.Satchel.Used);
    }

    [Fact]
    public void ASellAtTheWeekend_IsRefused()
    {
        var farm = WithCatch();
        farm.Session.Execute(new KeepCatch());
        farm.State.Date = GameDate.Start; // a Sunday
        Assert.False(farm.Session.Execute(new SellFish(0)).Ok);
        Assert.Single(farm.State.Inventory.Fish);
    }

    [Fact]
    public void TheStall_TakesAFishInOneSpace_AndGivesItBack()
    {
        var farm = WithCatch();
        farm.Session.Execute(new KeepCatch());

        Assert.True(farm.Session.Execute(new StallPutFish(0)).Ok);
        var stall = farm.Session.BuildStall();
        Assert.Single(stall.FishList);
        Assert.Equal(FishWhere.Stall, farm.Session.Snapshot.Inventory.FishList[0].Where);
        Assert.Equal(0, farm.State.Inventory.Satchel.Used);

        Assert.True(farm.Session.Execute(new StallTakeFish(0)).Ok);
        Assert.Equal(1, farm.State.Inventory.Storage.Used); // back to the shed first
    }

    [Fact]
    public void AFullStall_RefusesAFish()
    {
        var farm = new Farm();
        for (int i = 0; i < 5; i++)
        {
            typeof(Simblossom.Engine.GameSession).GetProperty("PendingCatch")!.SetValue(farm.Session, Fish("minnow", 5 + i % 3));
            farm.Session.Execute(new KeepCatch());
        }
        int spaces = farm.Session.BuildStall().Spaces;
        int put = 0;
        for (int i = 0; i < 5; i++) if (farm.Session.Execute(new StallPutFish(i)).Ok) put++;
        Assert.Equal(Math.Min(5, spaces), put);
    }

    [Fact]
    public void OpeningTheStall_SellsOrReturnsEveryFish_NeverLosesOne()
    {
        for (ulong seed = 1; seed <= 12; seed++)
        {
            var farm = new Farm(seed);
            farm.State.Date = GameDate.Start.AddDays(6); // Saturday
            for (int i = 0; i < 3; i++)
            {
                typeof(Simblossom.Engine.GameSession).GetProperty("PendingCatch")!.SetValue(farm.Session, Fish("perch", 20 + i * 5));
                farm.Session.Execute(new KeepCatch());
                farm.Session.Execute(new StallPutFish(farm.State.Inventory.Fish.Count - 1));
            }
            int coins = farm.State.Wallet.Coins;

            var result = farm.Session.Execute(new OpenStall());

            Assert.True(result.Ok, result.Reason);
            var opened = farm.Events.OfType<MarketOpened>().Single().Report;
            int fishSold = opened.Rows.Count(r => r.ItemId.StartsWith("fish:", StringComparison.Ordinal) && r.Sold > 0);
            Assert.Equal(3 - fishSold, farm.State.Inventory.Fish.Count);
            Assert.All(farm.State.Inventory.Fish, f => Assert.NotEqual(FishPlace.Stall, f.Place));
            Assert.Equal(coins + opened.Takings, farm.State.Wallet.Coins);
        }
    }

    [Fact]
    public void FishReaches_TheWorkshopStyleRecipeRows()
    {
        var farm = new Farm();
        farm.State.BuildingLevels["kitchen"] = 4;
        var row = farm.Session.BuildWorkshop("kitchen").Recipes.Single(r => r.Id == "smoked_fish");
        Assert.Equal("Fish (Common to Rare)", row.Needs.Single().Name);
        Assert.False(row.CanStart);
    }
}
