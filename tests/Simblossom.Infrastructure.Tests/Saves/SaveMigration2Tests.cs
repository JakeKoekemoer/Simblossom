using System.Text.Json.Nodes;
using Simblossom.Domain.Content;
using Simblossom.Domain.Kitchen;
using Simblossom.Domain.State;
using Simblossom.Domain.Story;
using Simblossom.Infrastructure.Saves;

namespace Simblossom.Infrastructure.Tests.Saves;

/// <summary>What a 0.1.x farm gets when it is upgraded (SPEC 23.18, Appendix B29).</summary>
public class SaveMigration2Tests
{
    private static string Fixture => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "save-v1.json"));

    /// <summary>A schema 1 file as 0.1.x wrote it: none of the new buildings, with these older facts.</summary>
    private static JsonObject Old(int chapter, int farmhouse = 1, int mill = 1, params (string Recipe, string Quality)[] jobs)
    {
        var root = JsonNode.Parse(Fixture)!.AsObject();
        var village = root["village"]!.AsObject();
        var levels = village["buildingLevels"]!.AsObject();
        levels["cottage"] = farmhouse; // the Farmhouse is "cottage" in the file
        levels["mill"] = mill;
        foreach (string added in new[] { "kitchen", "inn", "footbridge" }) levels.Remove(added);
        village["jobs"] = new JsonArray(jobs.Select(j => (JsonNode)new JsonObject { ["recipe"] = j.Recipe, ["nightsLeft"] = 1, ["quality"] = j.Quality }).ToArray());
        root["story"]!["flags"]!["chapter"] = chapter;
        return root;
    }

    private static GameState Load(JsonObject save)
    {
        using var saves = new TempSaves();
        return saves.Repository.Parse(save.ToJsonString());
    }

    private static bool Knows(GameState s, string recipe) => KitchenService.IsLearned(s, TempSaves.Content, TempSaves.Content.Recipe(recipe));

    [Theory]
    [InlineData(1, 1, 1)]
    [InlineData(4, 1, 4)]
    [InlineData(5, 5, 4)]
    [InlineData(3, 4, 3)]
    [InlineData(1, 5, 3)]
    public void TheKitchen_StartsAtTheLevelTheFarmHadEarned(int farmhouse, int mill, int kitchen) =>
        Assert.Equal(kitchen, Load(Old(1, farmhouse, mill)).Level(Buildings.Kitchen));

    [Fact]
    public void AChapter3Farm_WithTheFamilyHome_ResumesTheChainAtTheFourthRequest()
    {
        var state = Load(Old(3, farmhouse: 4));

        Assert.Equal(4, state.Level(Buildings.Kitchen));
        Assert.Equal(3, state.Flags[KitchenRequestService.ChainFlag]);
        Assert.All(new[] { "lettuce_salad", "pickles", "hearty_soup", "jam_strawberry", "jam_blueberry", "flower_bundle", "bread", "smoked_fish" },
            recipe => Assert.True(Knows(state, recipe), recipe));
        Assert.All(new[] { "garden_salad", "mushroom_fry", "baked_apples" }, recipe => Assert.False(Knows(state, recipe), recipe));
        Assert.Equal(1, state.Level(Buildings.Footbridge));
        Assert.Equal(1, state.Level(Buildings.Inn));
        Assert.Contains("footbridge_note", StoryService.Pending(state));
    }

    [Fact]
    public void ChapterTwo_MarksTheFirstThreeRequests_ButTeachesNoFlowerBundle()
    {
        var state = Load(Old(2));

        Assert.Equal(3, state.Flags[KitchenRequestService.ChainFlag]);
        Assert.True(Knows(state, "pickles"));
        Assert.False(Knows(state, "flower_bundle"));
    }

    [Fact]
    public void AnEarlyFarm_StartsTheChainFromTheTop_AndHearsNothingAboutTheBridgeYet()
    {
        var state = Load(Old(1));

        Assert.Equal(0, state.Flags.GetValueOrDefault(KitchenRequestService.ChainFlag));
        Assert.False(Knows(state, "pickles"));
        Assert.DoesNotContain("footbridge_note", StoryService.Pending(state));
    }

    [Fact]
    public void MillBread_IsHandedOverAtOnce_AndFlourOnlyWithMillstones()
    {
        var before = Load(Old(3, mill: 4));
        var state = Load(Old(3, mill: 4, jobs: [("bread", "Exceptional"), ("flour", "Standard")]));

        Assert.Empty(state.Jobs);
        Assert.Equal(before.Inventory.CountEverywhere("bread") + 1, state.Inventory.CountEverywhere("bread"));
        Assert.Equal(before.Inventory.Storage.Count("flour") + 1, state.Inventory.Storage.Count("flour"));

        var slow = Load(Old(3, mill: 2, jobs: [("flour", "Standard")]));
        Assert.Equal("flour", Assert.Single(slow.Jobs).Recipe);
    }

    [Fact]
    public void WithAFullShed_TheBreadGoesInTheSatchel()
    {
        var save = Old(3, mill: 4, jobs: [("bread", "Standard")]);
        save["inventory"]!["storage"] = new JsonArray();
        save["inventory"]!["fish"] = new JsonArray();
        save["inventory"]!["storageCapacity"] = 0;
        save["inventory"]!["satchel"] = new JsonArray();

        var state = Load(save);

        Assert.Equal(1, state.Inventory.Satchel.Count("bread"));
    }

    [Fact]
    public void NothingElseOnTheFarm_IsTouched()
    {
        var old = Old(3, farmhouse: 4);

        var upgraded = new SaveMigration_1_to_2().Migrate((JsonObject)old.DeepClone());

        foreach (var (name, part) in old)
            if (name is not ("village" or "story")) Assert.True(JsonNode.DeepEquals(part, upgraded[name]), name);
        foreach (var (name, part) in old["village"]!.AsObject())
            if (name != "buildingLevels") Assert.True(JsonNode.DeepEquals(part, upgraded["village"]![name]), name);
        foreach (var (name, level) in old["village"]!["buildingLevels"]!.AsObject())
            Assert.True(JsonNode.DeepEquals(level, upgraded["village"]!["buildingLevels"]![name]), name);
    }

    [Fact]
    public void TheUpgradedFarm_SavesAndLoadsTheSame()
    {
        using var saves = new TempSaves();
        var first = saves.Repository.Parse(Old(3, farmhouse: 4).ToJsonString());

        saves.Repository.Save(1, first);
        var again = saves.Repository.Load(1);

        Assert.Equal(LoadStatus.Ok, again.Status);
        Assert.Equal(SaveRepository.Serialize(first), SaveRepository.Serialize(again.State!));
    }

    /// <summary>
    /// The owner's own exported farm, read from outside the repository. Set SIMBLOSSOM_REAL_SAVE to its path to run this;
    /// the file is never copied into the project.
    /// </summary>
    [RealSaveFact]
    public void TheOwnersFarm_UpgradesAndKeepsEverything()
    {
        string json = File.ReadAllText(Environment.GetEnvironmentVariable(RealSaveFactAttribute.Variable)!);
        var old = JsonNode.Parse(json)!.AsObject();
        using var saves = new TempSaves();

        var state = saves.Repository.Parse(json);
        saves.Repository.Save(1, state);
        var written = JsonNode.Parse(SaveRepository.Serialize(saves.Repository.Load(1).State!))!.AsObject();

        Assert.Equal(old["economy"]!["coins"]!.GetValue<int>(), state.Wallet.Coins);
        Assert.Equal(old["farm"]!["fields"]!.AsArray().Sum(f => f!["plots"]!.AsArray().Count),
            written["farm"]!["fields"]!.AsArray().Sum(f => f!["plots"]!.AsArray().Count));
        foreach (var (seed, count) in old["inventory"]!["seeds"]!.AsObject())
            Assert.Equal(count!.GetValue<int>(), state.Inventory.Seeds.GetValueOrDefault(seed));
    }
}

public sealed class RealSaveFactAttribute : FactAttribute
{
    public const string Variable = "SIMBLOSSOM_REAL_SAVE";

    public RealSaveFactAttribute()
    {
        if (!File.Exists(Environment.GetEnvironmentVariable(Variable))) Skip = $"Set {Variable} to an exported save to run this.";
    }
}
