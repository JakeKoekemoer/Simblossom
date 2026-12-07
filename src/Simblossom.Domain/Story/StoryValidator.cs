using Simblossom.Domain.Content;

namespace Simblossom.Domain.Story;

/// <summary>
/// Checks the story files at load (Appendix C11): every reference resolves, every chapter is reachable, and no
/// objective names something that does not exist. Says exactly what is wrong and where.
/// </summary>
public static class StoryValidator
{
    private static readonly string[] EffectTypes = ["flag", "bump", "coins", "item", "seeds", "friendship", "hen", "greenhouse", "tool"];
    private static readonly string[] TriggerKinds = ["afterObjective", "afterChapter", "chapterStart", "open"];

    public static IReadOnlyList<string> Validate(GameContent content)
    {
        var errors = new List<string>();
        var story = content.Story;
        if (story.Chapters.Count == 0) return errors; // a content set without a story is allowed (tests build their own)

        var objectiveIds = new HashSet<string>(StringComparer.Ordinal);
        var chapterIds = story.Chapters.Select(c => c.Id).ToHashSet(StringComparer.Ordinal);

        for (int i = 0; i < story.Chapters.Count; i++)
        {
            var chapter = story.Chapters[i];
            string where = $"story/chapters.json: chapter '{chapter.Id}'";
            if (chapter.Number != i) errors.Add($"{where}: chapters must be numbered 0, 1, 2… in order (this is number {chapter.Number}, expected {i}).");
            if (chapter.Objectives.Count == 0) errors.Add($"{where}: it has no objectives, so the next chapter could never unlock.");
            if (string.IsNullOrWhiteSpace(chapter.Title) || string.IsNullOrWhiteSpace(chapter.Blurb)) errors.Add($"{where}: title and blurb must not be empty.");
            if (chapter.EndScene is not null && story.Scene(chapter.EndScene) is null) errors.Add($"{where}: endScene '{chapter.EndScene}' is not a scene.");

            foreach (var o in chapter.Objectives)
            {
                string ow = $"{where}, objective '{o.Id}'";
                if (!objectiveIds.Add(o.Id)) errors.Add($"{ow}: the id is used twice.");
                if (string.IsNullOrWhiteSpace(o.Text)) errors.Add($"{ow}: text is empty.");
                ValidatePredicate(content, story, o.Predicate, ow, errors);
                CheckEffects(content, o.Effects, ow, errors);
                if (o.After is not null && !chapter.Objectives.Any(x => x.Id == o.After)) errors.Add($"{ow}: it comes after '{o.After}', which is not an objective of this chapter.");
                if (o.Optional && o.After is null) errors.Add($"{ow}: an optional objective needs an 'after' step so it does not show before the story starts.");
            }
            if (chapter.Objectives.All(x => x.Optional)) errors.Add($"{where}: every objective is optional, so the chapter could never end.");
        }
        if (story.Chapters.Select(c => c.Id).Distinct().Count() != story.Chapters.Count) errors.Add("story/chapters.json: a chapter id is used twice.");

        var speakers = content.Residents.Keys.Concat(["farmer", "narration", "letter"]).ToHashSet(StringComparer.Ordinal);
        foreach (var scene in story.Scenes.Values)
        {
            string where = $"story/scenes.json: scene '{scene.Id}'";
            if (scene.Lines.Count == 0) errors.Add($"{where}: it has no lines.");
            CheckTrigger(scene.Trigger, objectiveIds, chapterIds, where, errors);
            CheckEffects(content, scene.Effects, where, errors);
            CheckLines(content, scene.Lines, speakers, where, errors);
        }

        var slipIds = new HashSet<int>();
        foreach (var slip in story.Slips)
        {
            string where = $"story/slips.json: slip #{slip.Id}";
            if (!slipIds.Add(slip.Id)) errors.Add($"{where}: the number is used twice.");
            if (slip.Lines.Count is < 1 or > 12) errors.Add($"{where}: it needs 1 to 12 lines.");
            if (slip.Lines.Select(l => l.Address).Distinct().Count() > 5) errors.Add($"{where}: a slip has at most 5 addresses.");
            if (slip.RewardCoins <= 0) errors.Add($"{where}: rewardCoins must be above 0.");
            foreach (var line in slip.Lines)
            {
                if (!content.Items.ContainsKey(line.Item)) errors.Add($"{where}: item '{line.Item}' is not an item.");
                if (line.Quantity <= 0) errors.Add($"{where}: '{line.Item}' needs a quantity above 0.");
                if (!content.Residents.ContainsKey(line.Address)) errors.Add($"{where}: address '{line.Address}' is not a resident.");
            }
            foreach (string who in slip.Friendship?.Keys ?? [])
                if (!content.Residents.ContainsKey(who)) errors.Add($"{where}: friendship names '{who}', who is not a resident.");
            CheckTrigger(slip.Arrives, objectiveIds, chapterIds, where, errors);
        }

        return errors;
    }

    public static void ValidatePredicate(GameContent content, StoryContent story, PredicateDef p, string where, List<string> errors)
    {
        if (!ObjectiveEvaluator.KnownTypes.Contains(p.Type))
        {
            errors.Add($"{where}: predicate type '{p.Type}' is not one of the known types.");
            return;
        }
        void Need(bool ok, string what) { if (!ok) errors.Add($"{where}: a {p.Type} predicate needs {what}."); }

        switch (p.Type)
        {
            case "ArriveAt": Need(!string.IsNullOrEmpty(p.Target), "a target"); break;
            case "Harvest": Need(p.Item is not null && content.Items.ContainsKey(p.Item), "a real item"); Need(p.Count > 0, "a count above 0"); break;
            case "SellToStore": Need(p.Item is null || content.Items.ContainsKey(p.Item), "a real item or none"); Need(p.Count > 0, "a count above 0"); break;
            case "ClearPlots": case "PlantCount": case "WaterCount": case "DayEnded": case "RecurringSlipsDelivered":
            case "CompostUses": case "OpinionsHeard": case "StallDistinctItems": case "ClutterCleared": case "KitchenRequestsDone": case "StarsEarned":
                Need(p.Count > 0, "a count above 0"); break;
            case "DishCooked":
                Need(p.Item is null || content.Recipes.Values.Any(r => r.Place == Kitchen.KitchenService.Place && r.Item == p.Item), "a kitchen dish or none");
                break;
            case "OpenChat": Need(p.Resident is not null && content.Residents.ContainsKey(p.Resident), "a resident"); break;
            case "BuildingLevel":
                Need(p.Building is not null && content.Buildings.ContainsKey(p.Building), "a building");
                Need(p.Building is null || !content.Buildings.TryGetValue(p.Building, out var b) || (p.Level >= 2 && p.Level <= b.MaxLevel), "a level that building has (2 or more)");
                break;
            case "DeliverSlip": Need(int.TryParse(p.Id, out int id) && story.Slip(id) is not null, "the id of a slip in slips.json"); break;
            case "PayLease": Need(p.Amount > 0, "an amount above 0"); break;
            case "SceneSeen": Need(p.Id is not null && story.Scene(p.Id) is not null, "the id of a scene"); break;
            case "Flag": Need(!string.IsNullOrEmpty(p.Name), "a flag name"); break;
            case "AllOf":
                Need(p.All is { Count: > 0 }, "at least one part");
                foreach (var part in p.All ?? []) ValidatePredicate(content, story, part, where + " (part)", errors);
                break;
        }
    }

    private static void CheckTrigger(TriggerDef? t, HashSet<string> objectives, HashSet<string> chapters, string where, List<string> errors)
    {
        if (t is null) return;
        if (!TriggerKinds.Contains(t.On)) { errors.Add($"{where}: trigger '{t.On}' is not one of {string.Join(", ", TriggerKinds)}."); return; }
        if (t.On == "afterObjective" && (t.Id is null || !objectives.Contains(t.Id))) errors.Add($"{where}: trigger names objective '{t.Id}', which does not exist.");
        if (t.On is "afterChapter" or "chapterStart" && (t.Id is null || !chapters.Contains(t.Id))) errors.Add($"{where}: trigger names chapter '{t.Id}', which does not exist.");
        if (t.On == "open" && string.IsNullOrEmpty(t.Place)) errors.Add($"{where}: an open trigger needs a place.");
    }

    private static void CheckEffects(GameContent content, IReadOnlyList<EffectDef>? effects, string where, List<string> errors)
    {
        foreach (var e in effects ?? [])
        {
            if (!EffectTypes.Contains(e.Type)) errors.Add($"{where}: effect '{e.Type}' is not one of {string.Join(", ", EffectTypes)}.");
            if (e.Type == "item" && (e.Item is null || !content.Items.ContainsKey(e.Item))) errors.Add($"{where}: an item effect names '{e.Item}', which is not an item.");
            if (e.Type == "seeds" && (e.Item is null || !content.Crops.ContainsKey(e.Item))) errors.Add($"{where}: a seeds effect names '{e.Item}', which is not a crop.");
            if (e.Type == "friendship" && (e.Resident is null || !content.Residents.ContainsKey(e.Resident))) errors.Add($"{where}: a friendship effect names '{e.Resident}', who is not a resident.");
            if (e.Type == "tool" && (e.Name != "rod" || content.Fish.Rod(e.Value) is null || content.Fish.Rod(e.Value)!.Level != e.Value)) errors.Add($"{where}: a tool effect names the rod and a level that fish.json has.");
            if (e.Type is "flag" or "bump" && string.IsNullOrEmpty(e.Name)) errors.Add($"{where}: a {e.Type} effect needs a name.");
        }
    }

    private static void CheckLines(GameContent content, IReadOnlyList<LineDef> lines, HashSet<string> speakers, string where, List<string> errors)
    {
        foreach (var line in lines)
        {
            if (!speakers.Contains(line.Speaker)) errors.Add($"{where}: speaker '{line.Speaker}' is not a resident, farmer, narration or letter.");
            if (string.IsNullOrWhiteSpace(line.Text)) errors.Add($"{where}: a line has no text.");
            foreach (var choice in line.Choices ?? [])
            {
                if (string.IsNullOrWhiteSpace(choice.Text)) errors.Add($"{where}: a choice has no text.");
                CheckEffects(content, choice.Effects, where, errors);
                CheckLines(content, choice.Reply ?? [], speakers, where, errors);
            }
        }
    }
}
