#if DEBUG
using Simblossom.Domain.Construction;
using Simblossom.Domain.Content;
using Simblossom.Domain.Gathering;
using Simblossom.Domain.State;
using Simblossom.Domain.Story;
using Simblossom.Domain.Village;

namespace Simblossom.Engine.Tests;

/// <summary>The Debug menu's set-up calls (Debug builds only): each changes one thing and says what changed.</summary>
public sealed class DebugToolsTests
{
    private readonly Farm _farm = new();
    private GameSession Session => _farm.Session;
    private GameState State => _farm.State;

    [Fact]
    public void Coins_are_added_removed_and_set_and_never_go_below_nothing()
    {
        State.Wallet.Coins = 120;
        Assert.Equal("Gold 120 → 620 (+500).", Session.DebugAddCoins(500));
        Assert.Equal(620, State.Wallet.Coins);
        Assert.Equal("Gold 620 → 0 (−620).", Session.DebugAddCoins(-1000));
        Assert.Equal(0, State.Wallet.Coins);
        Assert.Equal("Gold 0 → 75.", Session.DebugSetCoins(75));
        Assert.Equal(75, State.Wallet.Coins);
    }

    [Fact]
    public void Seeds_are_added_and_removed_by_crop()
    {
        var crop = Farm.Content.Crops.Values.First();
        State.Inventory.Seeds.Remove(crop.Id);
        Assert.Equal($"{crop.SeedLabel} 0 → 10.", Session.DebugSeeds(crop.Id, 10));
        Assert.Equal(10, State.Inventory.SeedCount(crop.Id));
        Session.DebugSeeds(crop.Id, -50);
        Assert.Equal(0, State.Inventory.SeedCount(crop.Id));
        Assert.False(State.Inventory.Seeds.ContainsKey(crop.Id));
    }

    [Fact]
    public void Items_are_added_at_a_quality_and_removed_up_to_what_is_there()
    {
        var crop = Farm.Content.Crops.Values.First();
        int before = State.Inventory.CountAt(crop.Id, Quality.Exceptional);
        string added = Session.DebugItem(crop.Id, Quality.Exceptional, 3);
        Assert.Equal(before + 3, State.Inventory.CountAt(crop.Id, Quality.Exceptional));
        Assert.Contains($"{before} → {before + 3}", added);
        Assert.Contains("exceptional", added);

        Session.DebugItem(crop.Id, Quality.Exceptional, -99);
        Assert.Equal(0, State.Inventory.CountAt(crop.Id, Quality.Exceptional));
    }

    [Fact]
    public void Adding_more_items_than_fit_adds_what_fits_and_says_so()
    {
        State.Inventory.Satchel.Capacity = 1;
        State.Inventory.Storage.Capacity = 0;
        State.Inventory.Crops.Capacity = 0;
        string result = Session.DebugItem("timber", Quality.Standard, 5000);
        Assert.Contains("room", result);
        Assert.True(State.Inventory.CountEverywhere("timber") < 5000);
    }

    [Fact]
    public void Spaces_are_set_for_each_container()
    {
        Assert.Contains("→ 30", Session.DebugCapacity(DebugContainer.Satchel, 30));
        Assert.Equal(30, State.Inventory.Satchel.Capacity);
        Session.DebugCapacity(DebugContainer.Shed, 80);
        Assert.Equal(80, State.Inventory.Storage.Capacity);
        Session.DebugCapacity(DebugContainer.CropStore, 40);
        Assert.Equal(40, State.Inventory.Crops.Capacity);
    }

    [Fact]
    public void Friendship_goes_up_and_down_and_hearts_set_the_points()
    {
        var resident = Farm.Content.Residents.Values.First();
        int perHeart = Farm.Content.Friendship.PointsPerHeart;
        Session.DebugFriendship(resident.Id, 250);
        Assert.Equal(250, State.Resident(resident.Id).Points);
        Assert.True(State.Resident(resident.Id).Met);
        Session.DebugFriendship(resident.Id, -100);
        Assert.Equal(150, State.Resident(resident.Id).Points);
        Session.DebugFriendship(resident.Id, -9999);
        Assert.Equal(0, State.Resident(resident.Id).Points);

        string hearts = Session.DebugSetHearts(resident.Id, 4);
        Assert.Equal(4 * perHeart, State.Resident(resident.Id).Points);
        Assert.Contains("4 of 5 hearts", hearts);
        Session.DebugSetPoints(resident.Id, 99999);
        Assert.Equal(Farm.Content.Friendship.MaxPoints, State.Resident(resident.Id).Points);
    }

    [Fact]
    public void A_fresh_day_lets_the_player_chat_and_gift_again()
    {
        var resident = Farm.Content.Residents.Values.First();
        var r = State.Resident(resident.Id);
        r.LastChatDay = State.Date.DayIndex;
        r.LastGiftWeek = FriendshipService.WeekIndex(State.Date);
        Session.DebugFreshDay(resident.Id);
        Assert.False(FriendshipService.ChattedToday(r, State.Date));
        Assert.False(FriendshipService.GiftedThisWeek(r, State.Date));
    }

    [Fact]
    public void Everyone_can_be_set_to_a_heart_level()
    {
        Session.DebugSetEveryoneHearts(2);
        foreach (var id in Farm.Content.Residents.Keys)
            Assert.Equal(2 * Farm.Content.Friendship.PointsPerHeart, State.Resident(id).Points);
    }

    [Fact]
    public void Sleeping_moves_the_date_on_and_the_date_can_be_set()
    {
        int day = State.Date.DayIndex;
        Session.DebugSleep(2);
        Assert.Equal(day + 2, State.Date.DayIndex);
        string set = Session.DebugSetDate(30);
        Assert.Equal(30, State.Date.DayIndex);
        Assert.Contains(State.Date.ToShortText(), set);
    }

    [Fact]
    public void The_chapter_is_kept_within_the_story()
    {
        Session.DebugSetChapter(3);
        Assert.Equal(3, StoryService.Chapter(State));
        Session.DebugSetChapter(99);
        Assert.Equal(Farm.Content.Story.LastChapter, StoryService.Chapter(State));
        Session.DebugSetChapter(-4);
        Assert.Equal(1, StoryService.Chapter(State));
    }

    [Fact]
    public void Flags_are_set_and_read_and_scenes_marked_seen()
    {
        Assert.Equal("Flag qa.test 0 → 5.", Session.DebugSetFlag("qa.test", 5));
        Assert.Equal("Flag qa.test is 5.", Session.DebugReadFlag("qa.test"));
        var scene = Farm.Content.Story.Scenes.Keys.First();
        Session.DebugMarkSceneSeen(scene);
        Assert.True(StoryService.Seen(State, scene));
    }

    [Fact]
    public void Building_levels_are_kept_within_the_building_and_named()
    {
        var building = Farm.Content.Buildings.Values.First(b => b.MaxLevel > 1);
        string result = Session.DebugBuildingLevel(building.Id, 2);
        Assert.Equal(2, State.Level(building.Id));
        Assert.Contains(building.Level(2).Name, result);
        Session.DebugBuildingLevel(building.Id, 99);
        Assert.Equal(building.MaxLevel, State.Level(building.Id));
    }

    [Fact]
    public void Animals_arrive_and_are_counted()
    {
        Session.DebugHensArrived(true);
        Assert.True(AnimalService.HensPresent(State) > 0);
        Session.DebugAnimalCount(AnimalService.Hives, 3);
        Assert.Equal(3, State.Flags[AnimalService.Hives]);
        Assert.Throws<ArgumentException>(() => Session.DebugAnimalCount("chapter", 3));
        Session.DebugHensArrived(false);
        Assert.Equal(0, AnimalService.HensPresent(State));
    }

    [Fact]
    public void Gathering_stock_is_set_and_refilled()
    {
        var place = Farm.Content.Rules.GatherPlaces.First();
        Session.DebugGatherLeft(place.Id, 0);
        Assert.Equal(0, GatheringService.Left(State, place));
        Session.DebugRefillGathering();
        Assert.Equal(place.PerDay, GatheringService.Left(State, place));
    }

    [Fact]
    public void Stamina_and_tool_levels_are_set_within_their_range()
    {
        Session.DebugStamina(5);
        Assert.Equal(5, State.Player.Stamina.Current);
        Session.DebugToolLevel("rod", 9);
        Assert.Equal(DebugCatalog.ToolRange(Farm.Content, "rod").Max, State.Tools.RodLevel);
        Session.DebugToolLevel("axe", 1);
        Assert.Equal(1, State.Tools.AxeLevel);
        Session.DebugToolLevel("can", 0);
        Assert.Equal(1, State.Tools.CanLevel);
    }

    [Fact]
    public void Grow_all_makes_every_planted_crop_ready()
    {
        string result = Session.DebugGrowAll();
        var planted = State.AllPlots().Where(p => p.Plot.Crop is not null).ToList();
        Assert.All(planted, p => Assert.Equal(Farm.Content.Crop(p.Plot.Crop!.CropId).GrowthDays, p.Plot.Crop!.Progress));
        Assert.Equal(planted.Count == 0 ? "Nothing is planted." : $"{planted.Count} crop", planted.Count == 0 ? result : result[..$"{planted.Count} crop".Length]);
    }

    private List<Simblossom.Domain.Farming.Plot> Plots => [.. State.AllPlots().Select(p => p.Plot)];

    [Fact]
    public void Every_plot_is_watered_or_dried()
    {
        Assert.Equal($"Watered all {Plots.Count} plots.", Session.DebugWaterAll(true));
        Assert.All(Plots, p => Assert.Equal(Farm.Content.Farming.Water.Full, p.Water));
        Assert.Equal($"Dried all {Plots.Count} plots.", Session.DebugWaterAll(false));
        Assert.All(Plots, p => Assert.Equal(0, p.Water));
    }

    [Fact]
    public void Weeds_are_cleared_and_brought_back()
    {
        Session.DebugClearCrops();
        Session.DebugOvergrowAll();
        Assert.All(Plots, p => Assert.Equal(Simblossom.Domain.Farming.PlotState.Overgrown, p.State));
        Session.DebugClearWeeds();
        Assert.All(Plots, p => Assert.Equal(Simblossom.Domain.Farming.PlotState.Empty, p.State));
    }

    [Fact]
    public void Every_empty_plot_is_planted_then_grown_a_night_at_a_time_then_dug_up()
    {
        var crop = Farm.Content.Crops.Values.First(c => c.GrowthDays > 2);
        Session.DebugClearCrops();
        Session.DebugClearWeeds();
        Assert.Equal($"Planted {crop.Name.ToLowerInvariant()} on {Plots.Count} plots.", Session.DebugPlantAll(crop.Id));
        Assert.All(Plots, p => Assert.Equal(crop.Id, p.Crop!.CropId));
        Assert.All(Plots, p => Assert.Equal(Simblossom.Domain.Farming.PlotState.Planted, p.State));

        Session.DebugGrowNights(1);
        Assert.All(Plots, p => Assert.Equal(1, p.Crop!.Progress));
        Session.DebugGrowNights(999);
        Assert.All(Plots, p => Assert.True(p.IsReady(Farm.Content)));
        Session.DebugSeedlingsAll();
        Assert.All(Plots, p => Assert.Equal(0, p.Crop!.Progress));

        Session.DebugClearCrops();
        Assert.All(Plots, p => Assert.Null(p.Crop));
        Assert.All(Plots, p => Assert.Equal(Simblossom.Domain.Farming.PlotState.Empty, p.State));
    }

    [Fact]
    public void Soil_fertility_is_set_on_every_plot()
    {
        Session.DebugFertilityAll(250);
        Assert.All(Plots, p => Assert.Equal(100, p.Fertility));
        Session.DebugFertilityAll(40);
        Assert.All(Plots, p => Assert.Equal(40, p.Fertility));
    }

    [Fact]
    public void Keep_watered_waters_every_plot_through_the_night()
    {
        Session.DebugWaterAll(false);
        Session.DebugKeepWatered = true;
        Session.Execute(new Simblossom.Contracts.Sleep());
        Assert.All(Plots, p => Assert.Equal(Farm.Content.Farming.Water.Full, p.Water));
        Session.DebugKeepWatered = false;
    }

    [Fact]
    public void The_catalog_lists_come_from_the_content()
    {
        Assert.Equal(Farm.Content.Crops.Count, DebugCatalog.Seeds(Farm.Content).Count);
        Assert.Equal(Farm.Content.Items.Values.Count(i => i.Kind == ItemKind.Material), DebugCatalog.Items(Farm.Content, ItemKind.Material).Count);
        Assert.Equal(Farm.Content.Residents.Count, DebugCatalog.Residents(Farm.Content, State).Count);
        Assert.Equal(Farm.Content.Buildings.Count, DebugCatalog.Buildings(Farm.Content, State).Count);
        Assert.Equal(Farm.Content.Story.Scenes.Count, DebugCatalog.Scenes(Farm.Content).Count);
        Assert.Equal(Farm.Content.Rules.GatherPlaces.Count, DebugCatalog.GatherPlaces(Farm.Content, State).Count);
        Assert.Equal(Farm.Content.Fish.Species.Count, DebugCatalog.Fish(Farm.Content).Count);
        Assert.True(DebugCatalog.HasQuality(ItemKind.Produce));
        Assert.False(DebugCatalog.HasQuality(ItemKind.Material));
    }
}
#endif
