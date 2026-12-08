using System.Text.Json;
using System.Text.Json.Serialization;
using Simblossom.Domain.Calendar;
using Simblossom.Domain.Content;

namespace Simblossom.Infrastructure.Content;

/// <summary>Where content files come from: the app package at run time, the repo folder in tests.</summary>
public interface IContentSource
{
    /// <summary>Opens a content file by its name inside the content folder ("crops.json", "story/chapters.json"), or null.</summary>
    Stream? Open(string name);
}

/// <summary>Thrown when content cannot be loaded. The message lists every problem, one per line.</summary>
public sealed class ContentException(IReadOnlyList<string> problems)
    : Exception("The game content has problems:\n- " + string.Join("\n- ", problems))
{
    public IReadOnlyList<string> Problems { get; } = problems;
}

/// <summary>
/// Reads the JSON content files once at start and checks them (SPEC §4.6). Any problem — a missing file, bad JSON,
/// a rule the validator rejects — ends in one <see cref="ContentException"/> that names the file and the reason.
/// </summary>
public static class ContentLoader
{
    public static GameContent Load(IContentSource source)
    {
        var problems = new List<string>();

        var crops = Read(source, "crops.json", ContentJson.Default.CropsFile, problems);
        var fences = Read(source, "fences.json", ContentJson.Default.FencesFile, problems);
        var items = Read(source, "items.json", ContentJson.Default.ItemsFile, problems);
        var weather = Read(source, "weather.json", ContentJson.Default.WeatherFile, problems);
        var farming = Read(source, "farming.json", ContentJson.Default.FarmingRules, problems);
        var stamina = Read(source, "stamina.json", ContentJson.Default.StaminaRules, problems);
        var market = Read(source, "market.json", ContentJson.Default.MarketFile, problems);
        var residents = Read(source, "residents.json", ContentJson.Default.ResidentsFile, problems);
        var buildings = Read(source, "buildings.json", ContentJson.Default.BuildingsFile, problems);
        var recipes = Read(source, "recipes.json", ContentJson.Default.RecipesFile, problems);
        var rules = Read(source, "game-rules.json", ContentJson.Default.GameRules, problems);
        Require(rules?.Calendar, "game-rules.json", "calendar", problems);
        Require(rules?.Animals, "game-rules.json", "animals", problems);
        Require(rules?.NewFarm, "game-rules.json", "newFarm", problems);
        Require(rules?.Practice, "game-rules.json", "practice", problems);
        Require(rules?.Feel, "game-rules.json", "feel", problems);
        Require(rules?.Presentation, "game-rules.json", "presentation", problems);
        Require(rules?.Perks, "game-rules.json", "perks", problems);
        var kitchen = Read(source, "kitchen.json", ContentJson.Default.KitchenRules, problems);
        Require(kitchen?.Batches, "kitchen.json", "batches", problems);
        Require(kitchen?.OpensAfter, "kitchen.json", "opensAfter", problems);
        var requests = Read(source, "kitchen-requests.json", ContentJson.Default.RequestRules, problems);
        Require(requests?.Chain, "kitchen-requests.json", "chain", problems);
        var inn = Read(source, "inn.json", ContentJson.Default.InnRules, problems);
        Require(inn?.Board, "inn.json", "board", problems);
        var lines = ReadOptional(source, "story/lines.json", ContentJson.Default.LinesFile, problems);
        var chapters = Read(source, "story/chapters.json", ContentJson.Default.ChaptersFile, problems);
        var scenes = Read(source, "story/scenes.json", ContentJson.Default.ScenesFile, problems);
        var slips = Read(source, "story/slips.json", ContentJson.Default.SlipsFile, problems);
        var tips = Read(source, "tips.json", ContentJson.Default.TipsFile, problems);
        var tutorial = Read(source, "tutorial.json", ContentJson.Default.TutorialFileDef, problems);
        var guide = Read(source, "guide.json", ContentJson.Default.GuideFile, problems);
        var charm = Read(source, "charm.json", ContentJson.Default.CharmRules, problems);
        var clutter = Read(source, "farm-clutter.json", ContentJson.Default.ClutterFile, problems);
        var fish = Read(source, "fish.json", ContentJson.Default.FishRules, problems);
        var decor = Read(source, "decorations.json", ContentJson.Default.DecorationsFile, problems);
        var bench = Read(source, "bench.json", ContentJson.Default.BenchRules, problems);
        var thoughts = Read(source, "story/bench-thoughts.json", ContentJson.Default.ThoughtsFile, problems);
        Require(thoughts?.Thoughts, "story/bench-thoughts.json", "thoughts", problems);

        Require(fish?.TierWeights, "fish.json", "tierWeights", problems);
        Require(fish?.Shapes, "fish.json", "shapes", problems);
        Require(fish?.Species, "fish.json", "species", problems);
        Require(fish?.Rods, "fish.json", "rods", problems);
        Require(fish?.Minigame, "fish.json", "minigame", problems);
        Require(fish?.Legendary, "fish.json", "legendary", problems);
        Require(fish?.Words, "fish.json", "words", problems);
        Require(crops?.Crops, "crops.json", "crops", problems);
        Require(fences?.Fences, "fences.json", "fences", problems);
        Require(items?.Items, "items.json", "items", problems);
        Require(items?.Inventory, "items.json", "inventory", problems);
        Require(weather?.Seasons, "weather.json", "seasons", problems);
        Require(market?.Pricing, "market.json", "pricing", problems);
        Require(market?.Market, "market.json", "market", problems);
        Require(residents?.Friendship, "residents.json", "friendship", problems);
        Require(residents?.Residents, "residents.json", "residents", problems);
        Require(buildings?.Buildings, "buildings.json", "buildings", problems);
        Require(recipes?.Recipes, "recipes.json", "recipes", problems);
        Require(chapters?.Chapters, "story/chapters.json", "chapters", problems);
        Require(scenes?.Scenes, "story/scenes.json", "scenes", problems);
        Require(slips?.Slips, "story/slips.json", "slips", problems);
        Require(tips?.Tips, "tips.json", "tips", problems);
        Require(tutorial?.Steps, "tutorial.json", "steps", problems);
        Require(guide?.Articles, "guide.json", "articles", problems);
        Require(charm?.Labels, "charm.json", "labels", problems);
        Require(clutter?.Kinds, "farm-clutter.json", "kinds", problems);
        Require(decor?.Decorations, "decorations.json", "decorations", problems);
        Require(charm?.Buildings, "charm.json", "buildings", problems);
        Require(charm?.LotBuildings, "charm.json", "lotBuildings", problems);
        if (farming is not null)
        {
            Require(farming.Water, "farming.json", "water", problems);
            Require(farming.Growth, "farming.json", "growth", problems);
            Require(farming.Quality, "farming.json", "quality", problems);
            Require(farming.Soil, "farming.json", "soil", problems);
            Require(farming.Nibbling, "farming.json", "nibbling", problems);
            Require(farming.Yield, "farming.json", "yield", problems);
        }
        if (problems.Count > 0) throw new ContentException(problems);

        var cropMap = ToMap(crops!.Crops!, c => c.Id, "crops.json", "crop", problems);
        var itemMap = ToMap(items!.Items!, i => i.Id, "items.json", "item", problems);
        foreach (var crop in cropMap.Values)
        {
            if (itemMap.ContainsKey(crop.Id))
                problems.Add($"items.json: item '{crop.Id}' has the same id as a crop; produce items come from crops.json.");
            else
                itemMap[crop.Id] = GameContent.ProduceItem(crop);
        }

        var content = new GameContent
        {
            Rules = rules!,
            Kitchen = kitchen!,
            Requests = requests!,
            Inn = inn!,
            Crops = cropMap,
            Fences = fences!.Fences!,
            Items = itemMap,
            Weather = new WeatherTable(weather!.Seasons!, weather.FirstRainNotBeforeDay),
            Farming = farming!,
            Stamina = stamina!,
            Pricing = market!.Pricing!,
            Inventory = items.Inventory!,
            Market = market.Market!,
            Friendship = residents!.Friendship!,
            Residents = ToMap(MergeLines(residents.Residents!, lines?.Lines), r => r.Id, "residents.json", "resident", problems),
            Buildings = ToMap(buildings!.Buildings!, b => b.Id, "buildings.json", "building", problems),
            Recipes = ToMap(recipes!.Recipes!, r => r.Id, "recipes.json", "recipe", problems),
            Story = new Domain.Story.StoryContent(chapters!.Chapters!.OrderBy(c => c.Number).ToList(), ToMap(scenes!.Scenes!, x => x.Id, "story/scenes.json", "scene", problems), slips!.Slips!.OrderBy(x => x.Id).ToList()),
            Tips = tips!.Tips!,
            Tutorial = new Domain.Tips.TutorialDef(tutorial!.Steps, tutorial.CompletesTips ?? []),
            GuideArticles = guide!.Articles!,
            GuideNotes = guide.Notes ?? new Dictionary<string, Domain.Guide.GuideNoteDef>(),
            Charm = charm!,
            Fish = fish!,
            Bench = bench!,
            Thoughts = thoughts!.Thoughts!,
            Decor = new Domain.Charm.DecorRules(ToMap(decor!.Decorations ?? [], d => d.Id, "decorations.json", "decoration", problems)),
            Clutter = new Domain.Charm.ClutterRules(clutter!.Kinds ?? new Dictionary<string, Domain.Charm.ClutterKindDef>()),
        };

        problems.AddRange(ContentValidator.Validate(content));
        problems.AddRange(Domain.Tips.TipValidator.Validate(content.Tips));
        problems.AddRange(Domain.Tips.TutorialValidator.Validate(content.Tutorial, content.Tips, content));
        problems.AddRange(Domain.Guide.FieldGuideValidator.Validate(content));
        if (problems.Count > 0) throw new ContentException(problems);
        return content;
    }

    private static T? Read<T>(IContentSource source, string name, System.Text.Json.Serialization.Metadata.JsonTypeInfo<T> type, List<string> problems)
        where T : class
    {
        using var stream = source.Open(name);
        if (stream is null)
        {
            problems.Add($"{name}: the file is missing.");
            return null;
        }
        try
        {
            var value = JsonSerializer.Deserialize(stream, type);
            if (value is null) problems.Add($"{name}: the file is empty.");
            return value;
        }
        catch (JsonException e)
        {
            string where = e.LineNumber is { } line ? $" (line {line + 1}, at {e.Path})" : "";
            problems.Add($"{name}: not valid JSON for this file{where}: {FirstLine(e.Message)}");
            return null;
        }
    }

    /// <summary>Like Read, but a missing file is fine (the lines of later chapters are optional).</summary>
    private static T? ReadOptional<T>(IContentSource source, string name, System.Text.Json.Serialization.Metadata.JsonTypeInfo<T> type, List<string> problems)
        where T : class
    {
        using var probe = source.Open(name);
        return probe is null ? null : Read(source, name, type, problems);
    }

    /// <summary>Adds the everyday lines of later chapters to the residents (a resident's own lines win when both name a chapter).</summary>
    private static IReadOnlyList<ResidentDef> MergeLines(IReadOnlyList<ResidentDef> residents, IReadOnlyDictionary<string, IReadOnlyDictionary<string, IReadOnlyList<string>>>? extra)
    {
        if (extra is null) return residents;
        return residents.Select(r =>
        {
            if (!extra.TryGetValue(r.Id, out var more)) return r;
            var merged = new Dictionary<string, IReadOnlyList<string>>(r.Lines, StringComparer.Ordinal);
            foreach (var (chapter, text) in more) merged.TryAdd(chapter, text);
            return r with { Lines = merged };
        }).ToList();
    }

    private static void Require(object? value, string file, string property, List<string> problems)
    {
        if (value is null && !problems.Any(p => p.StartsWith(file + ":", StringComparison.Ordinal)))
            problems.Add($"{file}: \"{property}\" is missing.");
    }

    private static Dictionary<string, T> ToMap<T>(IReadOnlyList<T> list, Func<T, string> id, string file, string what, List<string> problems)
    {
        var map = new Dictionary<string, T>(list.Count, StringComparer.Ordinal);
        foreach (var entry in list)
        {
            string key = id(entry) ?? "";
            if (!map.TryAdd(key, entry)) problems.Add($"{file}: {what} id '{key}' is used twice.");
        }
        return map;
    }

    private static string FirstLine(string message)
    {
        int cut = message.IndexOf(" Path:", StringComparison.Ordinal);
        return cut > 0 ? message[..cut] : message;
    }
}

// The shapes of the JSON files. Lists and sections are nullable so a missing one can be reported by name.
public sealed record CropsFile(IReadOnlyList<CropDef>? Crops);

public sealed record FencesFile(IReadOnlyList<FenceDef>? Fences);

public sealed record ItemsFile(InventoryRules? Inventory, IReadOnlyList<ItemDef>? Items);

public sealed record WeatherFile(int FirstRainNotBeforeDay, IReadOnlyDictionary<Season, SeasonWeather>? Seasons);

public sealed record MarketFile(PricingRules? Pricing, MarketRules? Market);

public sealed record ResidentsFile(FriendshipRules? Friendship, IReadOnlyList<ResidentDef>? Residents);

public sealed record BuildingsFile(IReadOnlyList<BuildingDef>? Buildings);

public sealed record RecipesFile(IReadOnlyList<RecipeDef>? Recipes);

public sealed record LinesFile(IReadOnlyDictionary<string, IReadOnlyDictionary<string, IReadOnlyList<string>>>? Lines);

public sealed record ChaptersFile(IReadOnlyList<Domain.Story.ChapterDef>? Chapters);

public sealed record ScenesFile(IReadOnlyList<Domain.Story.SceneDef>? Scenes);

public sealed record SlipsFile(IReadOnlyList<Domain.Story.SlipDef>? Slips);

/// <summary>The kinds of clutter; the spots in the same file are read by the farm layout loader.</summary>
public sealed record ClutterFile(IReadOnlyDictionary<string, Domain.Charm.ClutterKindDef>? Kinds);

public sealed record TipsFile(IReadOnlyList<Domain.Tips.TipDef>? Tips);

/// <summary>The walkthrough file; its steps are nullable so a missing list is reported by name.</summary>
public sealed record TutorialFileDef(IReadOnlyList<Domain.Tips.TutorialStepDef>? Steps, IReadOnlyList<string>? CompletesTips);

/// <summary>P22.4: the Field guide's hand-written pages and the lines added to generated pages.</summary>
public sealed record GuideFile(IReadOnlyList<Domain.Guide.GuideArticleDef>? Articles, IReadOnlyDictionary<string, Domain.Guide.GuideNoteDef>? Notes);

[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    UseStringEnumConverter = true,
    ReadCommentHandling = JsonCommentHandling.Skip,
    AllowTrailingCommas = true,
    PropertyNameCaseInsensitive = true)]
[JsonSerializable(typeof(GameRules))]
[JsonSerializable(typeof(CropsFile))]
[JsonSerializable(typeof(FencesFile))]
[JsonSerializable(typeof(ItemsFile))]
[JsonSerializable(typeof(WeatherFile))]
[JsonSerializable(typeof(FarmingRules))]
[JsonSerializable(typeof(StaminaRules))]
[JsonSerializable(typeof(MarketFile))]
[JsonSerializable(typeof(ResidentsFile))]
[JsonSerializable(typeof(BuildingsFile))]
[JsonSerializable(typeof(RecipesFile))]
[JsonSerializable(typeof(Simblossom.Domain.Kitchen.KitchenRules))]
[JsonSerializable(typeof(Simblossom.Domain.Kitchen.RequestRules))]
[JsonSerializable(typeof(Simblossom.Domain.Village.InnRules))]
[JsonSerializable(typeof(LinesFile))]
[JsonSerializable(typeof(ChaptersFile))]
[JsonSerializable(typeof(ScenesFile))]
[JsonSerializable(typeof(SlipsFile))]
[JsonSerializable(typeof(TipsFile))]
[JsonSerializable(typeof(TutorialFileDef))]
[JsonSerializable(typeof(GuideFile))]
[JsonSerializable(typeof(Domain.Charm.CharmRules))]
[JsonSerializable(typeof(Domain.Fishing.FishRules))]
[JsonSerializable(typeof(Domain.Bench.BenchRules))]
[JsonSerializable(typeof(Domain.Bench.ThoughtsFile))]
[JsonSerializable(typeof(ClutterFile))]
[JsonSerializable(typeof(Domain.Charm.DecorationsFile))]
internal sealed partial class ContentJson : JsonSerializerContext;
