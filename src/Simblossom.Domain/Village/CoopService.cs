using Simblossom.Domain.Calendar;
using Simblossom.Domain.Content;
using Simblossom.Domain.State;

namespace Simblossom.Domain.Village;

/// <summary>What the Co-op depot's upper levels give (Appendix B17).</summary>
public static class CoopService
{
    private const string SignFlag = "depot.sign";

    /// <summary>Lv4, the co-op sign: hearts with every neighbour, once for each farm. True the time they are given.</summary>
    public static bool ApplySign(GameState s, GameContent content)
    {
        if (s.Level(Buildings.Depot) < 4 || s.Flags.GetValueOrDefault(SignFlag) != 0) return false;
        s.Flags[SignFlag] = 1;
        foreach (string id in content.Residents.Keys.Order(StringComparer.Ordinal))
            FriendshipService.Add(s.Resident(id), content.Friendship.PointsPerHeart * content.Rules.Perks.CoopSignHearts, content);
        return true;
    }

    /// <summary>Lv5, the co-op hall: after either ending the village meets there once a week.</summary>
    public static bool IsMeeting(GameState s, GameDate date, GameContent content) =>
        s.Flags.GetValueOrDefault("ending") != 0 && s.Level(Buildings.Depot) >= 5 && date.Weekday == content.Rules.Perks.CoopHallMeetingDay;
}
