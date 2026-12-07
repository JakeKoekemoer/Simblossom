using System.Globalization;
using Simblossom.Domain.Calendar;
using Simblossom.Domain.Charm;
using Simblossom.Domain.Construction;
using Simblossom.Domain.Content;
using Simblossom.Domain.Economy;
using Simblossom.Domain.Fishing;
using Simblossom.Domain.State;

namespace Simblossom.Domain.Guide;

/// <summary>
/// P22.4 (owner): the Field guide, the game's own wiki. Every crop, item, fish, recipe and building page is written from
/// the content files, so it can never disagree with the rules; content/guide.json adds the hand-written pages (how the
/// store and the market work, farming basics) and a few extra lines. The How to play tips are its first section.
/// Pages link to each other with <see cref="GuideText"/> markup.
/// </summary>
public static class FieldGuide
{
    public static readonly IReadOnlyList<GuideSection> Sections =
    [
        new("howto", "How to play", "ui/icons/journal"),
        new("crops", "Crops & seeds", "ui/icons/seeds"),
        new("items", "Items & materials", "ui/icons/basket"),
        new("fish", "Fish", "ui/icons/rod"),
        new("crafting", "Crafting", "ui/icons/hoe"),
        new("buildings", "Buildings", "ui/icons/storage"),
        new("market", "Market & selling", "ui/icons/market"),
        new("basics", "Farming basics", "ui/icons/watering_can"),
    ];

    private static readonly string[] DebrisKinds = ["rock", "stump", "mushrooms"];

    public static GuideBook Build(GameContent content)
    {
        var entries = new List<GuideEntry>();
        entries.AddRange(Articles(content, howTo: true)); // the welcome page leads How to play
        entries.AddRange(Tips(content));
        entries.AddRange(content.Crops.Values.OrderBy(c => c.Seasons.Min()).ThenBy(c => c.Name, StringComparer.Ordinal).Select(c => Crop(c, content)));
        entries.AddRange(content.Items.Values
            .Where(i => i.Kind != ItemKind.Produce)
            .OrderBy(i => i.Kind).ThenBy(i => i.Name, StringComparer.Ordinal)
            .Select(i => Item(i, content)));
        entries.AddRange(content.Fish.Species.OrderBy(f => f.Tier).ThenBy(f => f.Name, StringComparer.Ordinal).Select(f => Fish(f, content)));
        entries.AddRange(content.Recipes.Values
            .OrderBy(r => PlaceOrder(r.Place)).ThenBy(r => r.MinLevel).ThenBy(r => r.Name, StringComparer.Ordinal)
            .Select(r => Recipe(r, content)));
        entries.AddRange(content.Buildings.Values
            .OrderBy(b => b.Kind == "farm" ? 0 : 1).ThenBy(b => b.Name, StringComparer.Ordinal)
            .Select(b => Building(b, content)));
        entries.AddRange(Articles(content, howTo: false));

        // Hand-written lines for generated pages.
        for (int i = 0; i < entries.Count; i++)
            if (content.GuideNotes.TryGetValue(entries[i].Id, out var note)) entries[i] = WithNote(entries[i], note);

        // Within each section, keep the order above (sections themselves follow Sections).
        var ordered = Sections.SelectMany(s => entries.Where(e => e.Section == s.Id)).ToList();
        return new GuideBook(Sections, ordered);
    }

    // ---- How to play ------------------------------------------------------------------------------------------------

    private static IEnumerable<GuideEntry> Articles(GameContent content, bool howTo) =>
        content.GuideArticles
            .Where(a => (a.Section == "howto") == howTo)
            .Select(a => new GuideEntry(a.Id, a.Section, "", a.Title, a.Icon, [], a.Text, a.SeeAlso ?? []));

    private static IEnumerable<GuideEntry> Tips(GameContent content) =>
        Domain.Tips.TipService.Groups.SelectMany(group => content.Tips
            .Where(t => t.Group == group)
            .Select(t => new GuideEntry("tip." + t.Id, "howto", t.Group, t.Title, null, [], t.Text, [])));

    // ---- Crops ------------------------------------------------------------------------------------------------------

    private static GuideEntry Crop(CropDef crop, GameContent content)
    {
        string seasons = Seasons(crop.Seasons);
        string store = StoreLink(content);
        string restocked = StoreLevelName(content, crop.StoreLevel);
        string buy = crop.StoreLevel <= 1
            ? $"{crop.SeedCost} coins at the {store}"
            : $"{crop.SeedCost} coins at the {store} once it is [[article.store|{restocked}]]";

        var facts = new List<GuideFact>
        {
            new("Seasons", seasons),
            new(crop.SeedName ?? "Seeds", buy),
            new("Grows in", Days(crop.GrowthDays)),
        };
        if (crop.Regrows) facts.Add(new GuideFact("Regrows", $"every {Days(crop.RegrowDays)} after picking"));
        facts.Add(new GuideFact("Harvest", crop.YieldMin == crop.YieldMax ? $"{crop.YieldMin} a plot" : $"{crop.YieldMin}–{crop.YieldMax} a plot"));
        facts.Add(new GuideFact("Store pays", $"{crop.Wholesale} coins (weekdays)"));
        facts.Add(new GuideFact("Market price", $"{crop.MarketBase} coins (weekends)"));
        facts.Add(new GuideFact("Counts as", $"[[article.crowd|{crop.Category}]] at the market"));
        facts.Add(new GuideFact("Care", crop.Sensitivity switch
        {
            Sensitivity.High => "Fussy: harder to grow [[article.quality|Exceptional]]",
            Sensitivity.Low => "Easy-going: easier to grow [[article.quality|Exceptional]]",
            _ => "Steady: [[article.quality|quality]] follows your care",
        }));

        var body = new List<string>
        {
            $"{crop.Name} grows in {seasons.ToLowerInvariant()}. Buy the seeds at the {store}{(crop.StoreLevel > 1 ? $" once it is [[article.store|{restocked}]]" : "")}, plant them on cleared soil and [[article.water|water]] them. It is ready after {Days(crop.GrowthDays)}.",
        };
        if (crop.Regrows) body.Add($"It keeps growing after you pick it: the next harvest comes {Days(crop.RegrowDays)} later.");
        body.Add($"Out of season it [[article.seasons|rests]] and never dies. In the [[building.greenhouse|greenhouse]] it grows all year.");
        body.Add($"At the market it counts as [[article.crowd|{crop.Category}]].");
        AddUsedIn(body, crop.Id, content);

        return new GuideEntry("crop." + crop.Id, "crops", "", crop.Name, $"produce/{crop.Id}", facts, string.Join("\n", body), ["article.store", "article.water"]);
    }

    // ---- Items ------------------------------------------------------------------------------------------------------

    private static GuideEntry Item(ItemDef item, GameContent content)
    {
        var facts = new List<GuideFact> { new("Kind", KindWords(item.Kind)) };
        if (item.Wholesale > 0) facts.Add(new GuideFact("Store pays", $"{item.Wholesale} coins (weekdays)"));
        if (item.Market > 0) facts.Add(new GuideFact("Market price", $"{item.Market} coins (weekends)"));
        if (item.Category != MarketCategory.None) facts.Add(new GuideFact("Counts as", $"[[article.crowd|{item.Category}]] at the market"));
        if (content.Decor.Decorations.TryGetValue(item.Id, out var decor))
            facts.Add(new GuideFact("Charm", $"+{decor.Charm} [[article.charm|charm]] when placed"));

        var body = new List<string>();
        if (decor is not null) body.Add(decor.Text);

        var get = new List<string>();
        if (item.SoldByStore)
            get.Add($"Buy it at the {StoreLink(content)} for {item.BuyPrice} coins{(item.StoreLevel > 1 ? $", once it is [[article.store|{StoreLevelName(content, item.StoreLevel)}]]" : "")}.");
        foreach (var recipe in content.Recipes.Values.Where(r => r.Item == item.Id).OrderBy(r => r.Id, StringComparer.Ordinal))
            get.Add($"Make it: [[recipe.{recipe.Id}|{recipe.Name}]] at the {PlaceLink(recipe.Place)}.");
        foreach (var (_, kind) in content.Clutter.Kinds.OrderBy(k => k.Key, StringComparer.Ordinal))
            foreach (var reward in kind.Items.Where(r => r.Item == item.Id))
                get.Add($"Clear a {kind.Name.ToLowerInvariant()} on the farm. {kind.Text}");
        foreach (string debris in DebrisKinds.Where(d => DebrisGives(d, item.Id)))
            get.Add($"{DebrisService.Name(debris)} on the meadow: {DebrisService.Promise(debris)}");
        if (content.GuideNotes.TryGetValue("item." + item.Id, out var note) && note.Get is not null) get.Add(note.Get);

        if (get.Count > 0 || item.Kind is ItemKind.Material or ItemKind.Gathered or ItemKind.Crafted)
        {
            body.Add("## How to get it");
            body.AddRange(get.Count > 0 ? get.Select(g => "• " + g) : ["• It turns up as you play."]);
        }
        AddUsedIn(body, item.Id, content);
        if (body.Count == 0) body.Add($"{item.Name}.");

        return new GuideEntry("item." + item.Id, "items", KindWords(item.Kind), item.Name, item.Asset ?? decor?.Asset, facts, string.Join("\n", body), [], item.Id);
    }

    /// <summary>"Lv 3", "Lv 2–5" for a run of levels, else "Lv 2, Lv 4".</summary>
    private static string LevelWords(IReadOnlyList<int> levels) =>
        levels.Count > 1 && levels[^1] - levels[0] == levels.Count - 1
            ? $"Lv {levels[0]}–{levels[^1]}"
            : string.Join(", ", levels.Select(l => $"Lv {l}"));

    private static bool DebrisGives(string kind, string item) => kind switch
    {
        "rock" => item is "stone" or "iron",
        "stump" => item == "timber",
        _ => item == "mushrooms",
    };

    /// <summary>"Used in" lines: the recipes that take the item and the building levels that need it.</summary>
    private static void AddUsedIn(List<string> body, string id, GameContent content)
    {
        var uses = new List<string>();
        foreach (var recipe in content.Recipes.Values.Where(r => r.IngredientIds().Contains(id)).OrderBy(r => r.Name, StringComparer.Ordinal))
            uses.Add($"[[recipe.{recipe.Id}|{recipe.Name}]] ({recipe.NeedSets().First(s => s.Needs.ContainsKey(id)).Needs[id]})");
        foreach (var building in content.Buildings.Values.OrderBy(b => b.Name, StringComparer.Ordinal))
        {
            var levels = building.Levels.Where(l => l.Needs.ContainsKey(id)).Select(l => l.Level).ToList();
            if (levels.Count > 0) uses.Add($"[[building.{building.Id}|{building.Name}]] upgrades ({LevelWords(levels)})");
        }
        if (uses.Count == 0) return;
        body.Add("## Used in");
        body.AddRange(uses.Select(u => "• " + u));
    }

    // ---- Fish -------------------------------------------------------------------------------------------------------

    private static GuideEntry Fish(FishDefinition fish, GameContent content)
    {
        string tier = fish.Tier == FishTier.VeryRare ? "Very rare" : fish.Tier.ToString();
        var facts = new List<GuideFact>
        {
            new("Rarity", tier),
            new("Seasons", fish.Seasons.Count == 4 ? "All year" : Seasons(fish.Seasons)),
        };
        if (fish.Weather is { } w) facts.Add(new GuideFact("Bites more", w switch { WeatherKind.Rain => "on rainy days", WeatherKind.Cloudy => "on cloudy days", _ => "on sunny days" }));
        facts.Add(new GuideFact("Length", $"{fish.MinCm}–{fish.MaxCm} cm"));
        facts.Add(new GuideFact("Store pays", $"about {fish.StorePrice} coins"));
        facts.Add(new GuideFact("Market price", $"about {fish.MarketBase} coins"));
        facts.Add(new GuideFact("Counts as", "[[article.crowd|Fish]] at the market"));

        string body = $"{fish.Note}\nCatch it at the pond with your rod: see [[article.fishing|Fishing]]. Longer fish are worth more. Every fish you keep takes one space.";
        return new GuideEntry("fish." + fish.Id, "fish", tier, fish.Name, null, facts, body, ["article.fishing"]);
    }

    // ---- Recipes ----------------------------------------------------------------------------------------------------

    private static GuideEntry Recipe(RecipeDef recipe, GameContent content)
    {
        var facts = new List<GuideFact>
        {
            new("Made at", recipe.Place switch
            {
                "kitchen" => $"the Kitchen Lv {recipe.MinLevel}, in your [[building.{Buildings.Farmhouse}|cottage]]",
                "bay" => "the [[recipe.compostbay|Compost bay]]",
                _ => $"the {PlaceLink(recipe.Place)} Lv {recipe.MinLevel}",
            }),
            new("Needs", string.Join(" or ", recipe.NeedSets().Select(set => string.Join(", ", set.Needs.Select(n => $"{IngredientLink(n.Key, content)} ×{n.Value}"))))),
        };
        if (recipe.Coins > 0) facts.Add(new GuideFact("Costs", $"{recipe.Coins} coins"));
        facts.Add(new GuideFact("Ready", recipe.Nights == 0 ? "at once" : recipe.Nights == 1 ? "after 1 night" : $"after {recipe.Nights} nights"));
        if (recipe.MinChapter > 0) facts.Add(new GuideFact("Opens in", $"Chapter {recipe.MinChapter}"));
        if (recipe.Item is not null)
            facts.Add(new GuideFact("Makes", $"[[item.{recipe.Item}|{content.Items.GetValueOrDefault(recipe.Item)?.Name ?? recipe.Item}]] ×{recipe.Quantity}"));

        string group = CraftingService.PlaceWords(recipe.Place);
        string? icon = recipe.Item is not null ? content.Items.GetValueOrDefault(recipe.Item)?.Asset : null;
        string quality = recipe.Place == "kitchen"
            ? "\nGood ingredients make a good dish: all Fresh or better makes it Fresh, all Exceptional makes it Exceptional."
            : "\nIngredient quality never matters, but if every ingredient is Exceptional, so is what you make.";
        string body = recipe.Text + (recipe.Item is not null ? quality : "");
        return new GuideEntry("recipe." + recipe.Id, "crafting", group, recipe.Name, icon, facts, body, [], recipe.Item);
    }

    private static string IngredientLink(string id, GameContent content, bool lower = false)
    {
        string Words(string name) => lower ? name.ToLowerInvariant() : name;
        if (id == FishInventory.AnyFish) return "[[article.fishing|any fish]]";
        if (content.Crops.TryGetValue(id, out var crop)) return $"[[crop.{id}|{Words(crop.Name)}]]";
        return content.Items.TryGetValue(id, out var item) ? $"[[item.{id}|{Words(item.Name)}]]" : id;
    }

    private static int PlaceOrder(string place) => place switch { "workshop" => 0, "kitchen" => 1, "mill" => 2, _ => 3 };

    private static string PlaceLink(string place) => place switch
    {
        "workshop" => "[[building.workshop|Workshop]]",
        "mill" => "[[building.mill|Mill]]",
        "kitchen" => $"Kitchen ([[building.{Buildings.Farmhouse}|Farmhouse]])",
        _ => "[[recipe.compostbay|Compost bay]]",
    };

    // ---- Buildings --------------------------------------------------------------------------------------------------

    private static GuideEntry Building(BuildingDef building, GameContent content)
    {
        var facts = new List<GuideFact>
        {
            new("Where", building.Kind == "farm" ? "On your farm" : "In the village"),
            new("Levels", building.MaxLevel.ToString(CultureInfo.InvariantCulture)),
            new("Starts as", building.Levels[0].Name),
        };

        var body = new List<string>
        {
            building.Restoration
                ? $"The {building.Name} needs restoring first; the village helps fund it, one level at a time."
                : building.Kind == "farm" ? $"Upgrade the {building.Name.ToLowerInvariant()} on your farm one level at a time." : $"Help the village upgrade the {building.Name}, one level at a time.",
            "Building work finishes over the nights that follow.",
            "## Levels",
        };
        foreach (var level in building.Levels)
        {
            string cost = Cost(level, content);
            body.Add($"• Lv {level.Level} · {level.Name}: {level.Effect}{(cost.Length > 0 ? $" Costs {cost}." : "")}{(level.MinChapter > 0 ? $" Opens in Chapter {level.MinChapter}." : "")}");
        }
        return new GuideEntry("building." + building.Id, "buildings", building.Kind == "farm" ? "On the farm" : "In the village", building.Name, null, facts, string.Join("\n", body), []);
    }

    private static string Cost(BuildingLevelDef level, GameContent content)
    {
        var parts = new List<string>();
        if (level.Coins > 0) parts.Add(level.Coins.ToString("N0", CultureInfo.InvariantCulture) + " coins");
        foreach (var (item, n) in level.Needs) parts.Add($"{n} {IngredientLink(item, content, lower: true)}");
        return StoreCatalog.ListWords(parts);
    }

    // ---- Helpers ----------------------------------------------------------------------------------------------------

    private static GuideEntry WithNote(GuideEntry entry, GuideNoteDef note)
    {
        // An item page already lists the note's "get" line under How to get it; any other page gets it as text.
        string body = entry.Body;
        if (note.Get is not null && !entry.Id.StartsWith("item.", StringComparison.Ordinal)) body += "\n## How to get it\n• " + note.Get;
        if (note.Text is not null) body += "\n" + note.Text;
        return entry with { Body = body };
    }

    private static string StoreLink(GameContent content) =>
        $"[[building.{Buildings.Store}|{content.Buildings.GetValueOrDefault(Buildings.Store)?.Name ?? "General store"}]]";

    private static string StoreLevelName(GameContent content, int level) =>
        content.Buildings.TryGetValue(Buildings.Store, out var store) ? store.Level(level).Name : $"Lv {level}";

    private static string FarmhouseName(GameContent content) => content.Buildings.GetValueOrDefault(Buildings.Farmhouse)?.Name ?? "Farmhouse";

    private static string Seasons(IReadOnlyList<Season> seasons) =>
        StoreCatalog.ListWords(seasons.Order().Select(s => s.ToString()).ToList());

    private static string Days(int n) => n == 1 ? "1 day" : $"{n} days";

    private static string KindWords(ItemKind kind) => kind switch
    {
        ItemKind.Gathered => "Gathered",
        ItemKind.Crafted => "Made",
        ItemKind.Material => "Material",
        ItemKind.Decoration => "Decoration",
        ItemKind.Produce => "Produce",
        _ => "Store goods",
    };
}
