using Simblossom.Contracts;
using Simblossom.Domain.Calendar;
using Simblossom.Domain.Content;
using Simblossom.Domain.Inventory;
using Simblossom.Domain.Story;

namespace Simblossom.Engine.Tests;

public class SlipEngineTests
{
    private static Farm ChapterOne()
    {
        var farm = new Farm();
        farm.State.Flags[StoryService.ChapterFlag] = 1;
        farm.State.Date = GameDate.Start.AddDays(2); // Tuesday
        farm.State.Inventory.Storage.Capacity = 500;
        return farm;
    }

    [Fact]
    public void FirstSale_BringsSlipThirteen_TheNextMorning()
    {
        var farm = ChapterOne();
        InventoryService.Add(farm.State.Inventory, "lettuce", Quality.Standard, 2);

        farm.Do(new SellStack("lettuce", QualityLevel.Standard));
        Assert.Empty(farm.Session.BuildSlips().Waiting);

        farm.Do(new Sleep());

        var slips = farm.Session.BuildSlips().Waiting;
        Assert.Equal(13, slips.Single().Id);
        Assert.Equal("No deadline.", slips[0].NoDeadline);
        Assert.Contains(farm.Session.LastMorningSummary!.Rows, r => r.Text == "Order slip #13 was in the box." && r.Shortcut == "journal:slips");
    }

    [Fact]
    public void SlipThirteen_IsPackedAndDelivered_ForTheFixedReward()
    {
        var farm = ChapterOne();
        farm.State.Flags[Stats.Sold] = 1;
        farm.Do(new Sleep());
        InventoryService.Add(farm.State.Inventory, "lettuce", Quality.Fresh, 8);
        InventoryService.Add(farm.State.Inventory, "potato", Quality.Standard, 6);
        int coins = farm.State.Wallet.Coins;

        Assert.False(farm.Do(new SetOffCart(13)).Ok);
        Assert.True(farm.Do(new PackCrate(13, "school_cook")).Ok);
        Assert.True(farm.Session.BuildSlips().Waiting.Single().AllPacked);
        var result = farm.Do(new SetOffCart(13));

        Assert.True(result.Ok);
        Assert.Equal(coins + 180, farm.State.Wallet.Coins);
        Assert.Equal(30, farm.State.Resident("school_cook").Points);
        Assert.True(StoryService.IsDone(farm.State, "c1f"));
        Assert.Contains(farm.Events.OfType<SlipDelivered>(), d => d is { SlipId: 13, Coins: 180 });
        Assert.Empty(farm.Session.BuildSlips().Waiting);
        Assert.Equal(1, farm.Session.BuildSlips().Delivered);
    }

    [Fact]
    public void SlipFourteen_ShowsItsClueCard_AndBringsTheHen()
    {
        var farm = new Farm();
        farm.State.Flags[StoryService.ChapterFlag] = 2;
        farm.State.Date = GameDate.Start.AddDays(2);
        farm.State.Inventory.Storage.Capacity = 500;
        farm.State.Flags[Stats.SlipDelivered(13)] = 1;
        var update = new StoryUpdate();
        update.ChaptersCompleted.Add(farm.Session.Content.Story.Chapter(1)!);
        SlipService.QueueStorySlips(farm.State, farm.Session.Content, update);
        farm.Do(new Sleep());
        Assert.Equal(14, farm.Session.BuildSlips().Waiting.Single(s => !s.Recurring).Id);

        InventoryService.Add(farm.State.Inventory, "lettuce", Quality.Standard, 6);
        InventoryService.Add(farm.State.Inventory, "potato", Quality.Standard, 10);
        InventoryService.Add(farm.State.Inventory, "strawberry", Quality.Standard, 2);
        foreach (string a in new[] { "cafe_owner", "school_cook", "care_worker" }) farm.Do(new PackCrate(14, a));
        Assert.True(farm.Do(new SetOffCart(14)).Ok);

        Assert.True(StoryService.IsDone(farm.State, "c2b"));
        Assert.Contains("ch2_slip14_clue", StoryService.Pending(farm.State));
        Assert.Contains("ch2_hen", StoryService.Pending(farm.State));

        farm.Do(new FinishScene("ch2_hen"));
        Assert.Equal(1, farm.State.Flags["hens.arrived"]);
    }

    [Fact]
    public void AWeeklySlip_ArrivesOnSundayNight_FromChapterTwo()
    {
        var farm = ChapterOne();
        farm.State.Flags[StoryService.ChapterFlag] = 2;
        farm.State.Date = GameDate.Start.AddDays(7); // Sunday

        farm.Do(new Sleep());

        var slips = farm.Session.BuildSlips().Waiting;
        Assert.Equal(2, slips.Count);
        Assert.All(slips, w => Assert.True(w.Recurring));
        Assert.Equal(["Care worker", "School cook"], slips.Select(w => w.Addresses.Single().Name).Order());
        Assert.All(slips, w => Assert.InRange(w.Addresses.Single().Lines.Sum(l => l.Need), 4, 10));
    }

    [Fact]
    public void DeliveringAWeeklySlip_CountsTowardRecurringDeliveries()
    {
        var farm = ChapterOne();
        farm.State.Flags[StoryService.ChapterFlag] = 2;
        farm.State.Date = GameDate.Start.AddDays(7);
        farm.Do(new Sleep());
        var slip = farm.Session.BuildSlips().Waiting.First(s => s.Addresses.Single().ResidentId == "school_cook");
        foreach (var line in slip.Addresses.Single().Lines) InventoryService.Add(farm.State.Inventory, line.ItemId, Quality.Standard, line.Need);

        farm.Do(new PackCrate(slip.Id, slip.Addresses.Single().ResidentId));
        Assert.True(farm.Do(new SetOffCart(slip.Id)).Ok);

        Assert.Equal(1, farm.State.Flags[Stats.Recurring]);
    }

    [Fact]
    public void ThePackedCrates_AndTheBox_AreSavedWithTheFarm()
    {
        var farm = ChapterOne();
        farm.State.Flags[Stats.Sold] = 1;
        farm.Do(new Sleep());
        InventoryService.Add(farm.State.Inventory, "lettuce", Quality.Standard, 8);
        InventoryService.Add(farm.State.Inventory, "potato", Quality.Standard, 6);
        farm.Do(new PackCrate(13, "school_cook"));

        Assert.Contains(SlipService.ListNote, farm.State.Notes.Keys);
        Assert.Contains(SlipService.PackedNote, farm.State.Notes.Keys);
        Assert.Contains("n.slips.list", NightRunner.Digest(farm.State));
    }
}
