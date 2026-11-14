using Simblossom.Contracts;
using Simblossom.Domain.Calendar;
using Simblossom.Domain.Fishing;
using Simblossom.Domain.Story;

namespace Simblossom.Engine.Tests.Fishing;

/// <summary>SB-13: the Catch card, the almanac, the village hearing of a golden carp, and the framed print.</summary>
public class CatchAndAlmanacTests
{
    private static Farm Landed(string species, ulong seed = 2026)
    {
        var farm = new Farm(seed);
        Assert.True(farm.Session.DebugCatch(species));
        return farm;
    }

    [Fact]
    public void ALandedFish_WaitsOnTheCard_WithWordsForLengthAndPrice()
    {
        var farm = Landed("perch");
        var card = farm.Session.CatchCard;

        Assert.NotNull(card);
        Assert.Equal("Perch", card!.Fish.Name);
        Assert.Equal(FishTierName.Uncommon, card.Tier);
        Assert.Contains(" cm — ", card.LengthWords);
        Assert.StartsWith("About ", card.PriceWords);
        Assert.EndsWith(" at the store", card.PriceWords);
        Assert.Null(card.SpecialLine);
        Assert.Empty(farm.State.Inventory.Fish); // nothing is kept until the player says so
    }

    [Fact]
    public void TheLegendaryCard_CarriesTheLineFromTheTicket()
    {
        var card = Landed("blossom").Session.CatchCard!;
        Assert.Equal(FishTierName.Legendary, card.Tier);
        Assert.Equal("A Golden Blossom Carp. The shopkeeper will not believe you.", card.SpecialLine);
        Assert.True(card.Fish.FixedColours);
    }

    [Fact]
    public void Keep_AddsTheFish_CountsItInTheAlmanac_AndClearsTheCard()
    {
        var farm = Landed("perch");
        Assert.True(farm.Session.Execute(new KeepCatch()).Ok);

        Assert.Single(farm.State.Inventory.Fish);
        Assert.Null(farm.Session.CatchCard);
        var slot = farm.Session.BuildAlmanac().Slots.Single(s => s.SpeciesId == "perch");
        Assert.True(slot.Caught);
        Assert.Equal(1, slot.TimesCaught);
        Assert.True(slot.BestLengthCm > 0);
    }

    [Fact]
    public void Release_GivesNoReward_ButStillCountsAsASighting()
    {
        var farm = Landed("trout");
        Assert.True(farm.Session.Execute(new ReleaseCatch()).Ok);

        Assert.Empty(farm.State.Inventory.Fish);
        var slot = farm.Session.BuildAlmanac().Slots.Single(s => s.SpeciesId == "trout");
        Assert.True(slot.Seen);
        Assert.False(slot.Caught);
        Assert.Equal(0, slot.TimesCaught);
    }

    [Fact]
    public void ABiggerSecondFish_IsTheBiggestYet()
    {
        var farm = Landed("pike");
        farm.Session.Execute(new KeepCatch());
        bool sawRecord = false;
        for (int i = 0; i < 40 && !sawRecord; i++)
        {
            farm.Session.DebugCatch("pike");
            sawRecord = farm.Session.CatchCard!.NewRecord;
            if (sawRecord) Assert.EndsWith("the biggest yet!", farm.Session.CatchCard!.LengthWords);
            farm.Session.Execute(new KeepCatch());
        }
        Assert.True(sawRecord);
    }

    [Fact]
    public void TheAlmanac_HasFourteenSlots_UncaughtOnesShowAHint()
    {
        var almanac = new Farm().Session.BuildAlmanac();
        Assert.Equal(14, almanac.Slots.Count);
        Assert.Equal((0, 14, "0 of 14 fish caught"), (almanac.CaughtCount, almanac.Total, almanac.Summary));
        Assert.Equal("Autumn and Winter · Likes grey skies", almanac.Slots.Single(s => s.SpeciesId == "pike").Hint);
        Assert.Equal("Any season", almanac.Slots.Single(s => s.SpeciesId == "minnow").Hint.Split(" · ")[0]);
        Assert.All(almanac.Slots, s => Assert.False(s.Caught));
    }

    [Fact]
    public void ALegendary_IsNewsInTheMorning_FriendshipForEveryoneMet_AndAShopkeeperLine()
    {
        var farm = Landed("blossom");
        farm.Session.Execute(new KeepCatch());
        farm.State.Resident("shopkeeper").Met = true;
        int before = farm.State.Resident("shopkeeper").Points;
        int strangerBefore = farm.State.Resident("cafe_owner").Points;

        farm.Session.Execute(new Sleep());

        var morning = farm.Events.OfType<DayEnded>().Single().Summary;
        Assert.Contains(morning.Rows, r => r.Text == "Word of your golden carp has reached the village");
        Assert.Equal(before + 40, farm.State.Resident("shopkeeper").Points);
        Assert.Equal(strangerBefore, farm.State.Resident("cafe_owner").Points);
        Assert.Contains("golden_carp", StoryService.Pending(farm.State));

        // Told once only.
        farm.Events.Clear();
        farm.Session.Execute(new Sleep());
        Assert.DoesNotContain(farm.Events.OfType<DayEnded>().Single().Summary.Rows, r => r.Text.StartsWith("Word of your golden carp"));
    }

    [Fact]
    public void KeepingAllFourteen_BringsTheFramedPrint_OnceInTheMorning()
    {
        var farm = new Farm();
        foreach (var species in Farm.Content.Fish.Species.Select(s => s.Id).ToList())
        {
            farm.Session.DebugCatch(species);
            farm.Session.Execute(new KeepCatch());
        }
        Assert.Equal(14, farm.Session.BuildAlmanac().CaughtCount);
        Assert.Equal(0, farm.State.Inventory.CountEverywhere("framed_print"));

        farm.Session.Execute(new Sleep());

        Assert.Contains(farm.Events.OfType<DayEnded>().Single().Summary.Rows, r => r.Text == "The shopkeeper framed a print of your catches");
        Assert.Equal(1, farm.State.Inventory.CountEverywhere("framed_print"));

        farm.Session.DebugCatch("minnow");
        farm.Session.Execute(new KeepCatch());
        farm.Session.Execute(new Sleep());
        Assert.Equal(1, farm.State.Inventory.CountEverywhere("framed_print"));
    }

    [Fact]
    public void ALegendaryLanding_TakesTheSeason_SoNoSecondOneBitesUntilItChanges()
    {
        var farm = Landed("blossom");
        Assert.True(farm.State.FishRecords.LegendaryResting(farm.State.Date));
        Assert.True(farm.Session.BuildAlmanac().Slots.Single(s => s.SpeciesId == "blossom").Resting);
        Assert.True(farm.State.FishRecords.Luck(farm.State.Date).LegendaryTaken);
    }
}
