using System.Text.Json.Nodes;
using Simblossom.Domain.Kitchen;
using Simblossom.Domain.State;
using Simblossom.Domain.Story;

namespace Simblossom.Infrastructure.Saves;

/// <summary>Every upgrade step the game ships with, in order. The app hands this to <see cref="SaveRepository"/>.</summary>
public static class SaveMigrations
{
    public static IReadOnlyList<ISaveMigration> All { get; } = [new SaveMigration_1_to_2()];
}

/// <summary>
/// Schema 1 (0.1.x) to schema 2 (0.2.0, the kitchen update; Appendix B29). The new parts of the file are optional and
/// start empty, so this step only gives an old farm what it had already earned. Everything else is left alone.
/// </summary>
public sealed class SaveMigration_1_to_2 : ISaveMigration
{
    private static readonly string[] FamilyHomeDishes = ["jam_strawberry", "jam_blueberry", "pickles", "flower_bundle"];
    private static readonly string[] FirstRequestDishes = ["pickles", "hearty_soup", "jam_strawberry", "jam_blueberry"];

    public int FromVersion => 1;

    public JsonObject Migrate(JsonObject save)
    {
        var village = Child(save, "village");
        var levels = Child(village, "buildingLevels");
        var story = Child(save, "story");
        var flags = Child(story, "flags");
        var notes = Child(story, "notes");

        int farmhouse = Number(levels, Buildings.Farmhouse), mill = Number(levels, Buildings.Mill);
        int chapter = Number(flags, StoryService.ChapterFlag);

        levels[Buildings.Kitchen] = farmhouse >= 4 ? 4 : mill >= 4 ? 3 : 1;

        if (farmhouse >= 4) Teach(flags, FamilyHomeDishes);
        if (chapter >= 2 || farmhouse >= 4)
        {
            flags[KitchenRequestService.ChainFlag] = 3; // the first three count as sent, with no reward
            Teach(flags, FirstRequestDishes);
        }

        FinishMillJobs(save, village, mill);

        // Land across the river is already on offer: the note opens as soon as the farm loads.
        if (chapter >= 2) Queue(notes, "footbridge_note");
        return save;
    }

    private static void Teach(JsonObject flags, IEnumerable<string> recipes)
    {
        foreach (string recipe in recipes) flags[KitchenService.LearnedPrefix + recipe] = 1;
    }

    private static void Queue(JsonObject notes, string scene)
    {
        string[] Read(string key) => notes[key]?.GetValue<string>().Split(',', StringSplitOptions.RemoveEmptyEntries) ?? [];
        if (Read(StoryService.SeenNote).Contains(scene)) return;
        notes[StoryService.PendingNote] = string.Join(',', Read(StoryService.PendingNote).Append(scene).Distinct());
    }

    /// <summary>Bread moved to your own oven, and millstones grind at once: those jobs are handed over now.</summary>
    private static void FinishMillJobs(JsonObject save, JsonObject village, int mill)
    {
        if (village["jobs"] is not JsonArray jobs) return;
        for (int i = 0; i < jobs.Count; i++)
        {
            string? recipe = jobs[i]?["recipe"]?.GetValue<string>();
            if (recipe != "bread" && !(recipe == "flour" && mill >= 4)) continue;
            Hand(Child(save, "inventory"), recipe, jobs[i]!["quality"]?.GetValue<string>() ?? "Standard");
            jobs.RemoveAt(i--);
        }
    }

    /// <summary>One item into the shed, or the satchel when the shed is full. With both full it goes in the shed all the same.</summary>
    private static void Hand(JsonObject inventory, string item, string quality)
    {
        bool Room(string place, string capacity, string fishPlace) =>
            (inventory[place] as JsonArray ?? []).Sum(s => Number(s!.AsObject(), "quantity"))
            + (inventory["fish"] as JsonArray ?? []).Count(f => f?["place"]?.GetValue<string>() == fishPlace)
            < Number(inventory, capacity);

        string target = Room("storage", "storageCapacity", "Storage") || !Room("satchel", "satchelCapacity", "Satchel") ? "storage" : "satchel";
        if (inventory[target] is not JsonArray stacks) inventory[target] = stacks = [];
        var same = stacks.OfType<JsonObject>().FirstOrDefault(s => s["item"]?.GetValue<string>() == item && s["quality"]?.GetValue<string>() == quality);
        if (same is null) stacks.Add(new JsonObject { ["item"] = item, ["quality"] = quality, ["quantity"] = 1 });
        else same["quantity"] = Number(same, "quantity") + 1;
    }

    private static JsonObject Child(JsonObject parent, string name)
    {
        if (parent[name] is JsonObject child) return child;
        var made = new JsonObject();
        parent[name] = made;
        return made;
    }

    private static int Number(JsonObject parent, string name) => parent[name] is JsonValue value && value.TryGetValue(out int n) ? n : 0;
}
