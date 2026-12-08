using Simblossom.Contracts;
using Simblossom.Domain.Content;
using Simblossom.Domain.Inventory;
using Simblossom.Domain.State;
using Simblossom.Domain.Village;

namespace Simblossom.Engine;

/// <summary>What the higher building levels do on their own (Appendix B17).</summary>
public sealed partial class GameSession
{
    /// <summary>Store Lv5: a chat with someone who is at the store today counts for more.</summary>
    private int StoreChatBonus(ResidentDef resident) =>
        State.Level(Buildings.Store) >= 5 && FriendshipService.LocationOn(resident, State.Date, State, Content) == Buildings.Store
            ? Content.Rules.Perks.StoreChatBonusPoints
            : 0;

    /// <summary>The co-op hall's weekly meeting is today.</summary>
    public bool MeetingToday => CoopService.IsMeeting(State, State.Date, Content);

    /// <summary>Night step 10. Depot Lv4: the co-op sign, also for a farm that reached the level before the sign did anything.</summary>
    private void RunCoopSign(NightReport report)
    {
        if (CoopService.ApplySign(State, Content))
            report.ExtraRows.Add(new MorningRow("ui/icons/journal", "The co-op sign is up: one more heart with every neighbour.", "journal"));
    }

    /// <summary>Farmhouse Lv5: compost every Monday, into the shed first.</summary>
    private void RunKitchenGarden(NightReport report)
    {
        int compost = Content.Rules.Perks.KitchenGardenCompost;
        if (State.Level(Buildings.Farmhouse) < 5 || compost <= 0) return;

        bool kept = InventoryService.AddToStorageFirst(State.Inventory, "compost", Quality.Standard, compost).Result.Ok;
        report.ExtraRows.Add(new MorningRow("props/compost_bays",
            kept ? $"The kitchen garden left you {compost} compost." : "The kitchen garden has compost, but there is no room for it.", "farm"));
    }

    /// <summary>Night step 8, on day 1 of a season. Farmhouse Lv9: the harvest supper, for everyone the player has met.</summary>
    internal void RunSeasonChange(NightReport report)
    {
        int hearts = Content.Rules.Perks.HarvestSupperHearts;
        if (State.Level(Buildings.Farmhouse) < 9 || hearts <= 0) return;

        var met = State.Residents.Where(p => p.Value.Met).OrderBy(p => p.Key, StringComparer.Ordinal).Select(p => p.Value).ToList();
        if (met.Count == 0) return;

        foreach (var resident in met) FriendshipService.Add(resident, hearts * Content.Friendship.PointsPerHeart, Content);
        string words = hearts == 1 ? "one more heart" : $"{hearts} more hearts";
        report.ExtraRows.Add(new MorningRow("ui/icons/calendar", $"Harvest supper at the farmhouse: {words} with everyone you've met.", "journal"));
    }
}
