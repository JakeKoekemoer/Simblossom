using Simblossom.Domain.Calendar;
using Simblossom.Domain.Content;
using Simblossom.Domain.Economy;
using Simblossom.Domain.Inventory;
using Simblossom.Domain.Rng;
using Simblossom.Domain.State;
using Simblossom.Domain.Story;

namespace Simblossom.Domain.Tests.Story;

public class SlipServiceTests
{
    private static readonly GameContent Content = TestContent.Real;

    private static GameState NewState(int chapter = 1)
    {
        var state = new GameState
        {
            Seed = 1,
            Rng = RngStreams.FromSeed(1),
            Forecast = Forecast.Create(GameDate.Start, Content.Weather, Pcg32.Seeded(1, 1)),
            Player = new PlayerState { Stamina = new Domain.Player.Stamina(100, 100) },
            Inventory = new PlayerInventory(200, 500),
            Wallet = new Wallet(0),
        };
        foreach (string b in Buildings.All) state.BuildingLevels[b] = 1;
        state.Date = GameDate.Start.AddDays(2); // a Tuesday: weekly slips only come on Sunday nights
        state.Flags[StoryService.ChapterFlag] = chapter;
        return state;
    }

    private static void Give(GameState s, string item, int n, Quality q = Quality.Standard) => InventoryService.Add(s.Inventory, item, q, n);

    private static StoryUpdate Completed(string objective)
    {
        var u = new StoryUpdate();
        u.Completed.Add(Content.Story.Chapters.SelectMany(c => c.Objectives).Single(o => o.Id == objective));
        return u;
    }

    private static void ArriveStory(GameState s, int slip, string objective)
    {
        SlipService.QueueStorySlips(s, Content, Completed(objective));
        SlipService.Night(s, Content, 1, s.Rng.Get(RngStreams.Orders));
        Assert.NotNull(SlipService.Find(s, slip));
    }

    [Fact]
    public void ASlipArrivesTheNightAfterItsObjective_NotBefore()
    {
        var s = NewState();
        SlipService.QueueStorySlips(s, Content, Completed("c1c"));
        Assert.Empty(SlipService.Waiting(s)); // not until the night

        var arrived = SlipService.Night(s, Content, 1, s.Rng.Get(RngStreams.Orders));

        Assert.Equal([13], arrived.Select(x => x.Id));
        var slip = SlipService.Find(s, 13)!;
        Assert.Equal("The first slip. Signed only \"the kitchen\".", slip.Note);
        Assert.Equal(180, slip.RewardCoins);
        Assert.Equal([("lettuce", 8), ("potato", 6)], slip.Lines.Select(l => (l.Item, l.Quantity)));
    }

    [Fact]
    public void ASlipDoesNotArriveTwice_OnceDelivered()
    {
        var s = NewState();
        s.Flags[Stats.SlipDelivered(13)] = 1;

        SlipService.QueueStorySlips(s, Content, Completed("c1c"));
        SlipService.Night(s, Content, 1, s.Rng.Get(RngStreams.Orders));

        Assert.Empty(SlipService.Waiting(s));
    }

    [Fact]
    public void SlipFourteen_ArrivesWhenChapterTwoStarts_WithThreeAddresses()
    {
        var s = NewState(2);
        var update = new StoryUpdate();
        update.ChaptersCompleted.Add(Content.Story.Chapter(1)!);

        SlipService.QueueStorySlips(s, Content, update);
        SlipService.Night(s, Content, 2, s.Rng.Get(RngStreams.Orders));

        var slip = SlipService.Find(s, 14)!;
        Assert.Equal(["cafe_owner", "school_cook", "care_worker"], slip.Addresses);
        Assert.Equal(210, slip.RewardCoins);
        Assert.Contains("same paper", slip.Clue);
    }

    [Fact]
    public void PackingACrate_NeedsItsLines_AndSaysWhatIsMissing()
    {
        var s = NewState();
        ArriveStory(s, 13, "c1c");
        Give(s, "lettuce", 8);
        Give(s, "potato", 2);

        var short1 = SlipService.TogglePack(s, Content, 13, "school_cook");

        Assert.False(short1.Ok);
        Assert.Equal("This crate still needs 4 more potato.", short1.Reason);
        Assert.False(SlipService.IsPacked(s, 13, "school_cook"));

        Give(s, "potato", 4);
        Assert.True(SlipService.TogglePack(s, Content, 13, "school_cook").Ok);
        Assert.True(SlipService.IsPacked(s, 13, "school_cook"));

        var unpack = SlipService.TogglePack(s, Content, 13, "school_cook");
        Assert.Equal("Crate unpacked.", unpack.Note);
        Assert.False(SlipService.IsPacked(s, 13, "school_cook"));
    }

    [Fact]
    public void SettingOff_NeedsEveryCrate_ThenPaysTakesItemsAndAddsFriendship()
    {
        var s = NewState();
        ArriveStory(s, 13, "c1c");
        Give(s, "lettuce", 9);
        Give(s, "potato", 6);

        var early = SlipService.Deliver(s, Content, 13, out _);
        Assert.Equal("Pack every crate first: 0 of 1 are ready.", early.Reason);

        SlipService.TogglePack(s, Content, 13, "school_cook");
        var result = SlipService.Deliver(s, Content, 13, out var delivery);

        Assert.True(result.Ok);
        Assert.Equal(180, s.Wallet.Coins);
        Assert.Equal(1, s.Inventory.CountEverywhere("lettuce"));
        Assert.Equal(0, s.Inventory.CountEverywhere("potato"));
        Assert.Equal(30, s.Resident("school_cook").Points);
        Assert.Equal(["School cook"], delivery.Residents);
        Assert.Equal(1, s.Flags[Stats.SlipDelivered(13)]);
        Assert.Null(SlipService.Find(s, 13));
        Assert.Equal(1, SlipService.DeliveredCount(s));
    }

    [Fact]
    public void SlipFourteen_PaysEveryAddresseeThirty_AndShowsItsClue()
    {
        var s = NewState(2);
        var update = new StoryUpdate();
        update.ChaptersCompleted.Add(Content.Story.Chapter(1)!);
        SlipService.QueueStorySlips(s, Content, update);
        SlipService.Night(s, Content, 2, s.Rng.Get(RngStreams.Orders));
        Give(s, "lettuce", 6);
        Give(s, "potato", 10);
        Give(s, "strawberry", 2);

        foreach (string a in new[] { "cafe_owner", "school_cook", "care_worker" }) Assert.True(SlipService.TogglePack(s, Content, 14, a).Ok);
        var result = SlipService.Deliver(s, Content, 14, out var delivery);

        Assert.True(result.Ok);
        Assert.Equal(210, delivery.Coins);
        Assert.All(new[] { "cafe_owner", "school_cook", "care_worker" }, who => Assert.Equal(30, s.Resident(who).Points));
        Assert.Contains("same paper", delivery.Clue);
    }

    [Fact]
    public void TwoCratesCannotShareTheSameItems()
    {
        var s = NewState(2);
        var update = new StoryUpdate();
        update.ChaptersCompleted.Add(Content.Story.Chapter(1)!);
        SlipService.QueueStorySlips(s, Content, update);
        SlipService.Night(s, Content, 2, s.Rng.Get(RngStreams.Orders));
        ArriveStory(s, 13, "c1c");
        Give(s, "lettuce", 8);   // enough for slip 13's 8 or slip 14's 6, not both
        Give(s, "potato", 6);

        Assert.True(SlipService.TogglePack(s, Content, 13, "school_cook").Ok);
        var second = SlipService.TogglePack(s, Content, 14, "cafe_owner");

        Assert.False(second.Ok);
        Assert.StartsWith("This crate still needs", second.Reason);
    }

    [Fact]
    public void Delivery_UsesTheLowestQualityFirst_KeepingTheBestForSelling()
    {
        var s = NewState();
        ArriveStory(s, 13, "c1c");
        Give(s, "lettuce", 4, Quality.Exceptional);
        Give(s, "lettuce", 8, Quality.Standard);
        Give(s, "potato", 6);
        SlipService.TogglePack(s, Content, 13, "school_cook");

        SlipService.Deliver(s, Content, 13, out _);

        Assert.Equal(4, s.Inventory.Satchel.Count("lettuce", Quality.Exceptional) + s.Inventory.Storage.Count("lettuce", Quality.Exceptional));
        Assert.Equal(0, s.Inventory.Satchel.Count("lettuce", Quality.Standard) + s.Inventory.Storage.Count("lettuce", Quality.Standard));
    }

    // ---- weekly slips ----

    [Fact]
    public void OpenBuyers_GrowWithTheStory()
    {
        var s = NewState(1);
        Assert.Empty(SlipService.OpenBuyers(s, 1)); // weekly slips start in Chapter 2
        Assert.Equal(["school_cook", "care_worker"], SlipService.OpenBuyers(s, 2));
        s.BuildingLevels["cafe"] = 2;
        Assert.Equal(["cafe_owner", "school_cook", "care_worker"], SlipService.OpenBuyers(s, 2));
        Assert.Equal(["cafe_owner", "school_cook", "care_worker", "shopkeeper"], SlipService.OpenBuyers(s, 3));
    }

    [Fact]
    public void ARolledSlip_HasFourToTenItems_FromTheBuyersLikes_AndAReward()
    {
        for (ulong seed = 0; seed < 60; seed++)
        {
            var s = NewState(2);
            var slip = SlipService.Roll(s, Content, "cafe_owner", Pcg32.Seeded(seed, 4))!;

            Assert.InRange(slip.Lines.Sum(l => l.Quantity), 4, 10);
            Assert.All(slip.Lines, l => Assert.Equal("cafe_owner", l.Address));
            Assert.All(slip.Lines, l => Assert.Contains(l.Item, new[] { "lettuce", "strawberry" }));
            Assert.True(slip.Recurring);
            Assert.True(slip.RewardCoins > 0);
            Assert.Equal(30, slip.Friendship["cafe_owner"]);
        }
    }

    [Fact]
    public void RewardIsWholesaleTimesOnePointFour_AndMoreWithTheDepotHub()
    {
        var s = NewState();
        SlipLineDef[] lines = [new("lettuce", 10, "cafe_owner")];
        int wholesale = Content.Item("lettuce").Wholesale * 10;

        Assert.Equal(PricingService.RoundDivide(wholesale * 140L, 100), SlipService.Reward(s, Content, lines));

        s.BuildingLevels["depot"] = 3;
        Assert.Equal(PricingService.RoundDivide(wholesale * 140L * 120, 100 * 100), SlipService.Reward(s, Content, lines));
    }

    [Fact]
    public void OnSundayNight_EachOpenBuyerSendsOne_AndOtherNightsNone()
    {
        var s = NewState(2);
        s.BuildingLevels["cafe"] = 2;
        s.Date = GameDate.Start.AddDays(1); // Monday
        Assert.Empty(SlipService.Night(s, Content, 2, Pcg32.Seeded(1, 1)));

        s.Date = GameDate.Start.AddDays(7); // Sunday
        var arrived = SlipService.Night(s, Content, 2, Pcg32.Seeded(1, 1));

        Assert.Equal(3, arrived.Count);
        Assert.All(arrived, a => Assert.True(a.Recurring));
        Assert.Equal(3, arrived.Select(a => a.Id).Distinct().Count());
        Assert.Equal(3, SlipService.Waiting(s).Count);
    }

    [Fact]
    public void NoMoreThanSixWait_NewWeeklyOnesSkip()
    {
        var s = NewState(3);
        s.BuildingLevels["cafe"] = 2;
        s.Date = GameDate.Start.AddDays(7);
        for (int week = 0; week < 9; week++) { SlipService.Night(s, Content, 3, Pcg32.Seeded((ulong)week, 1)); s.Date = s.Date.AddDays(7); }

        Assert.Equal(6, SlipService.Waiting(s).Count);
    }

    [Fact]
    public void Slips_AreSavedInTheNotes_AndReadBackTheSame()
    {
        var s = NewState(2);
        s.BuildingLevels["cafe"] = 2;
        s.Date = GameDate.Start.AddDays(7);
        SlipService.Night(s, Content, 2, Pcg32.Seeded(3, 3));
        var before = SlipService.Waiting(s).Select(x => (x.Id, x.Recurring, x.Note, x.RewardCoins, string.Join(";", x.Lines.Select(l => $"{l.Item}:{l.Quantity}:{l.Address}")), string.Join(";", x.Friendship.Select(p => $"{p.Key}:{p.Value}")))).ToList();

        s.Notes[SlipService.ListNote] = s.Notes[SlipService.ListNote]; // saved text only: the next read decodes it again
        var after = SlipService.Waiting(s).Select(x => (x.Id, x.Recurring, x.Note, x.RewardCoins, string.Join(";", x.Lines.Select(l => $"{l.Item}:{l.Quantity}:{l.Address}")), string.Join(";", x.Friendship.Select(p => $"{p.Key}:{p.Value}")))).ToList();

        Assert.Equal(before, after);
        Assert.Equal(3, after.Count);
        Assert.Contains(SlipService.ListNote, s.Notes.Keys);
    }
}

public class PooledSlipTests
{
    private static readonly GameContent Content = TestContent.Real;

    private static GameState NewState()
    {
        var state = new GameState
        {
            Seed = 1,
            Rng = RngStreams.FromSeed(1),
            Forecast = Forecast.Create(GameDate.Start, Content.Weather, Pcg32.Seeded(1, 1)),
            Player = new PlayerState { Stamina = new Domain.Player.Stamina(100, 100) },
            Inventory = new PlayerInventory(40, 500),
            Wallet = new Wallet(0),
        };
        foreach (string b in Buildings.All) state.BuildingLevels[b] = 1;
        state.BuildingLevels["cafe"] = 2;
        state.Date = GameDate.Start.AddDays(7); // Sunday
        return state;
    }

    [Fact]
    public void FromChapterThree_TheVillagePoolsItsOrders_IntoOneSlipWithTwoToFourAddresses()
    {
        for (ulong seed = 0; seed < 40; seed++)
        {
            var s = NewState();
            var arrived = SlipService.Night(s, Content, 3, Pcg32.Seeded(seed, 6));

            var slip = arrived.Single();
            Assert.InRange(slip.Addresses.Count, 2, 4);
            Assert.True(slip.Recurring);
            Assert.All(slip.Lines, l => Assert.InRange(l.Quantity, 2, 8));
            Assert.All(slip.Addresses, a => Assert.Equal(30, slip.Friendship[a]));
        }
    }

    [Fact]
    public void ThePooledNotes_TurnWeekByWeek_AndAreTheCluesOfTheStory()
    {
        var notes = new List<string>();
        for (int week = 0; week < 4; week++)
        {
            var s = NewState();
            s.Date = GameDate.Start.AddDays(7 * (week + 1));
            notes.Add(SlipService.Night(s, Content, 3, Pcg32.Seeded(1, 1)).Single().Note);
        }

        Assert.Equal(4, notes.Distinct().Count());
        Assert.Contains(notes, n => n.Contains("consolidated order"));
        Assert.Contains(notes, n => n.Contains("Two potatoes"));
    }

    [Fact]
    public void BeforeChapterThree_SlipsStayPerBuyer()
    {
        var s = NewState();

        var arrived = SlipService.Night(s, Content, 2, Pcg32.Seeded(1, 1));

        Assert.Equal(3, arrived.Count);
        Assert.All(arrived, a => Assert.Single(a.Addresses));
    }
}

/// <summary>What the café's upper levels add to the order box (Appendix B17).</summary>
public class CafeOrderTests
{
    private static readonly GameContent Content = TestContent.Real;

    private static GameState NewState(int cafe, int chapter = 2)
    {
        var state = new GameState
        {
            Seed = 1,
            Rng = RngStreams.FromSeed(1),
            Forecast = Forecast.Create(GameDate.Start, Content.Weather, Pcg32.Seeded(1, 1)),
            Player = new PlayerState { Stamina = new Domain.Player.Stamina(100, 100) },
            Inventory = new PlayerInventory(200, 500),
            Wallet = new Wallet(0),
        };
        foreach (string b in Buildings.All) state.BuildingLevels[b] = 1;
        state.BuildingLevels[Buildings.Cafe] = cafe;
        state.Date = GameDate.Start;
        while (state.Date.Weekday != Weekday.Sunday) state.Date = state.Date.Next();
        state.Flags[StoryService.ChapterFlag] = chapter;
        return state;
    }

    private static IReadOnlyList<SlipInstance> Sunday(GameState s) =>
        SlipService.Night(s, Content, s.Flags[StoryService.ChapterFlag], s.Rng.Get(RngStreams.Orders));

    [Theory]
    [InlineData("cafe_owner", 150)]
    [InlineData("school_cook", 100)]
    public void TheGardenTerrace_MakesTheCafesOrderHalfAsBigAgain(string buyer, int percent)
    {
        var plain = SlipService.Roll(NewState(2), Content, buyer, Pcg32.Seeded(7, 1))!;
        var terrace = SlipService.Roll(NewState(3), Content, buyer, Pcg32.Seeded(7, 1))!;

        Assert.Equal(plain.Lines.Select(l => (l.Item, (l.Quantity * percent + 99) / 100)), terrace.Lines.Select(l => (l.Item, l.Quantity)));
        Assert.Equal(SlipService.Reward(NewState(3), Content, terrace.Lines), terrace.RewardCoins);
    }

    [Fact]
    public void TheGardenTerrace_AlsoGrowsTheCafesShareOfAPooledSlip()
    {
        var plain = SlipService.RollPooled(NewState(2, 3), Content, ["cafe_owner"], Pcg32.Seeded(7, 1))!;
        var terrace = SlipService.RollPooled(NewState(3, 3), Content, ["cafe_owner"], Pcg32.Seeded(7, 1))!;

        Assert.Equal((plain.Lines[0].Quantity * 150 + 99) / 100, terrace.Lines[0].Quantity);
    }

    [Theory]
    [InlineData(3, 0)]
    [InlineData(4, 1)]
    public void TheTeaRoom_OrdersFourSunflowersAWeek(int cafe, int slips)
    {
        var s = NewState(cafe);
        var arrived = Sunday(s).Where(x => x.Note == SlipService.TeaRoomNote).ToList();

        Assert.Equal(slips, arrived.Count);
        Assert.All(arrived, x =>
        {
            Assert.Equal([("sunflower", 4, "cafe_owner")], x.Lines.Select(l => (l.Item, l.Quantity, l.Address)));
            Assert.Equal(PricingService.RoundDivide(Content.Item("sunflower").Wholesale * 4 * 140L, 100), x.RewardCoins);
        });
    }

    [Theory]
    [InlineData(1, 270)]
    [InlineData(3, 324)] // the co-op depot's bonus still applies
    public void TheConservatory_OrdersTwoJarsOfJam_AtOneAndAHalfTimesWholesale(int depot, int reward)
    {
        var s = NewState(5);
        s.BuildingLevels[Buildings.Depot] = depot;

        var jam = Assert.Single(Sunday(s), x => x.Note == SlipService.ConservatoryNote);

        var line = Assert.Single(jam.Lines);
        Assert.Contains(line.Item, new[] { "jam_strawberry", "jam_blueberry" });
        Assert.Equal(2, line.Quantity);
        Assert.Equal(reward, jam.RewardCoins);
    }

    [Fact]
    public void AnUnfilledSpecialOrder_IsNotSentAgain_UntilItHasGone()
    {
        var s = NewState(5);

        Sunday(s);
        Sunday(s);

        Assert.Single(SlipService.Waiting(s), x => x.Note == SlipService.TeaRoomNote);
        Assert.Single(SlipService.Waiting(s), x => x.Note == SlipService.ConservatoryNote);
    }

    [Fact]
    public void ABoxThatIsFull_TakesNoSpecialOrders()
    {
        var s = NewState(5);
        for (int week = 0; week < 10; week++) Sunday(s);

        Assert.True(SlipService.Waiting(s).Count <= Content.Rules.SlipWaitingCap);
    }
}

/// <summary>The mill estate's flour wagon (Appendix B17): no packing, no cart trip.</summary>
public class FlourWagonTests
{
    private static readonly GameContent Content = TestContent.Real;

    private static GameState NewState(int mill)
    {
        var state = new GameState
        {
            Seed = 1,
            Rng = RngStreams.FromSeed(1),
            Forecast = Forecast.Create(GameDate.Start, Content.Weather, Pcg32.Seeded(1, 1)),
            Player = new PlayerState { Stamina = new Domain.Player.Stamina(100, 100) },
            Inventory = new PlayerInventory(200, 500),
            Wallet = new Wallet(0),
        };
        foreach (string b in Buildings.All) state.BuildingLevels[b] = 1;
        state.BuildingLevels[Buildings.Mill] = mill;
        return state;
    }

    /// <summary>Slip #13: 8 lettuce and 6 potatoes.</summary>
    private static GameState WithSlip(int mill, int lettuce = 8, int potatoes = 6)
    {
        var s = NewState(mill);
        var update = new StoryUpdate();
        update.Completed.Add(Content.Story.Chapters.SelectMany(c => c.Objectives).Single(o => o.Id == "c1c"));
        SlipService.QueueStorySlips(s, Content, update);
        SlipService.Night(s, Content, 1, s.Rng.Get(RngStreams.Orders));
        if (lettuce > 0) InventoryService.Add(s.Inventory, "lettuce", Quality.Standard, lettuce);
        if (potatoes > 0) InventoryService.Add(s.Inventory, "potato", Quality.Standard, potatoes);
        return s;
    }

    [Fact]
    public void TheWagon_DeliversWithoutAnyPacking()
    {
        var s = WithSlip(mill: 5);

        Assert.True(SlipService.CanSend(s, Content, SlipService.Find(s, 13)!));
        Assert.True(SlipService.Deliver(s, Content, 13, out var delivery).Ok);

        Assert.Equal(180, delivery.Coins);
        Assert.Equal(0, s.Inventory.CountEverywhere("lettuce"));
        Assert.Empty(SlipService.Waiting(s));
    }

    [Fact]
    public void WithoutTheMillEstate_TheCratesStillHaveToBePacked()
    {
        var s = WithSlip(mill: 4);

        Assert.False(SlipService.CanSend(s, Content, SlipService.Find(s, 13)!));
        Assert.StartsWith("Pack every crate first", SlipService.Deliver(s, Content, 13, out _).Reason);
    }

    [Fact]
    public void TheWagon_SaysWhatIsStillMissing()
    {
        var s = WithSlip(mill: 5, lettuce: 5);

        var result = SlipService.Deliver(s, Content, 13, out _);

        Assert.False(result.Ok);
        Assert.Equal("The wagon still needs 3 more lettuce.", result.Reason);
        Assert.False(SlipService.CanSend(s, Content, SlipService.Find(s, 13)!));
        Assert.Equal(5, s.Inventory.CountEverywhere("lettuce"));
    }

    [Fact]
    public void TheWagon_LeavesWhatIsPackedForAnotherSlip()
    {
        var s = WithSlip(mill: 5);
        var other = SlipService.Roll(s, Content, "school_cook", Pcg32.Seeded(3, 1))!;
        s.Notes[SlipService.ListNote] += "\n" + $"{other.Id}\tR\t10\tAnother\t\tschool_cook:30\tlettuce:2:school_cook";
        Assert.True(SlipService.TogglePack(s, Content, other.Id, "school_cook").Ok);

        var result = SlipService.Deliver(s, Content, 13, out _);

        Assert.Equal("The wagon still needs 2 more lettuce.", result.Reason);
    }
}
