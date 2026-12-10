using Simblossom.Domain.Content;
using Simblossom.Domain.Farming;
using Simblossom.Domain.Inventory;
using Simblossom.Domain.Player;
using Simblossom.Domain.State;
using Simblossom.Domain.Story;

namespace Simblossom.Domain.Gathering;

/// <summary>
/// P30.32: the forest, the old quarry and the iron mine. Each gives its material for stamina, a limited number of times a
/// day; the stock fills up again every morning. How many were taken today is kept in the story flags, so it is saved with them.
/// </summary>
public static class GatheringService
{
    public const string FlagPrefix = "gathered.";

    public static GatherPlace? Find(GameContent content, string id) =>
        content.Rules.GatherPlaces.FirstOrDefault(p => p.Id == id);

    public static int Taken(GameState state, string placeId) => state.Flags.GetValueOrDefault(FlagPrefix + placeId);

    public static int Left(GameState state, GatherPlace place) => Math.Max(0, place.PerDay - Taken(state, place.Id));

    public static bool IsOpen(GameState state, GatherPlace place) => StoryService.Chapter(state) >= place.OpensChapter;

    /// <summary>Stamina for one gather; the relaxed pace pays half, rounded up.</summary>
    public static int Cost(GameState state, GatherPlace place) =>
        state.Pace == Pace.Relaxed ? (place.Stamina + 1) / 2 : place.Stamina;

    /// <summary>Why a gather cannot happen right now, or null when it can.</summary>
    public static string? Refusal(GameState state, GameContent content, GatherPlace place)
    {
        if (!IsOpen(state, place)) return $"{place.Name} opens in chapter {place.OpensChapter}.";
        if (place.Tool is { } toolId && !ToolService.Has(state, toolId))
        {
            string tool = (ToolService.Find(content, toolId)?.Name ?? toolId).ToLowerInvariant();
            return $"You need {("aeiou".Contains(tool[0]) ? "an" : "a")} {tool} to work at {Lower(place.Name)}. The Foreman at the quarry sells them.";
        }
        if (Left(state, place) <= 0) return $"There is nothing left today at {Lower(place.Name)}. It fills up again by morning.";
        var tired = StaminaService.Check(state.Player.Stamina, content);
        if (!tired.Ok) return tired.Reason;
        if (InventoryService.Room(state.Inventory, place.Item, Quality.Standard) < place.Yield) return InventoryService.BothFull;
        return null;
    }

    public static ActionResult Gather(GameState state, GameContent content, GatherPlace place)
    {
        string? why = Refusal(state, content, place);
        if (why is not null) return ActionResult.Refused(why);

        InventoryService.Add(state.Inventory, place.Item, Quality.Standard, place.Yield);
        StaminaService.Spend(state.Player.Stamina, Cost(state, place), content);
        state.Flags[FlagPrefix + place.Id] = Taken(state, place.Id) + 1;

        int left = Left(state, place);
        string name = content.Item(place.Item).Name.ToLowerInvariant();
        string got = place.Yield == 1 ? $"Gathered 1 {name}." : $"Gathered {place.Yield} {name}.";
        return ActionResult.DoneWithNote(left > 0 ? $"{got} {left} left today." : $"{got} That was the last for today.");
    }

    /// <summary>The morning: every place has its full stock again.</summary>
    public static void Refill(GameState state)
    {
        foreach (var key in state.Flags.Keys.Where(k => k.StartsWith(FlagPrefix, StringComparison.Ordinal)).ToArray())
            state.Flags.Remove(key);
    }

    private static string Lower(string name) => name.Length > 0 ? char.ToLowerInvariant(name[0]) + name[1..] : name;
}
