using Simblossom.Domain.Calendar;
using Simblossom.Domain.Content;
using Simblossom.Domain.Farming;

namespace Simblossom.Domain.Village;

/// <summary>What the save keeps about one resident.</summary>
public sealed class ResidentState
{
    public int Points { get; set; }

    /// <summary>The day index of the last chat (-1 = never).</summary>
    public int LastChatDay { get; set; } = -1;

    /// <summary>The week index of the last gift (-1 = never).</summary>
    public int LastGiftWeek { get; set; } = -1;

    /// <summary>How many everyday lines have been said this chapter.</summary>
    public int LineIndex { get; set; }

    public string LineChapter { get; set; } = "";

    /// <summary>The highest heart level whose thank-you gift was given (0, 3 or 5).</summary>
    public int ThankedHearts { get; set; }

    public bool Met { get; set; }
}

/// <summary>What a chat or a gift did.</summary>
public readonly record struct FriendshipOutcome(ActionResult Result, int PointsGained, string? Line = null, ThankYou? ThankYou = null);

/// <summary>
/// Friendship (Appendix B20): 0–500 points, a heart per 100. A chat a day, a gift a week, deliveries.
/// It never goes down, and hearts unlock nothing that is required.
/// </summary>
public static class FriendshipService
{
    public const string AlreadyChatted = "You've already had a chat today.";
    public const string AlreadyGifted = "One gift a week is plenty. Try again next week.";

    public static int Hearts(ResidentState state, GameContent content) =>
        Math.Clamp(state.Points / content.Friendship.PointsPerHeart, 0, content.Friendship.MaxPoints / content.Friendship.PointsPerHeart);

    public static bool ChattedToday(ResidentState state, GameDate date) => state.LastChatDay == date.DayIndex;

    public static bool GiftedThisWeek(ResidentState state, GameDate date) => state.LastGiftWeek == WeekIndex(date);

    public static int WeekIndex(GameDate date) => date.DayIndex / 7;

    public static bool IsBirthday(ResidentDef resident, GameDate date) =>
        resident.BirthdaySeason == date.Season && Math.Min(resident.BirthdayDay, GameDate.DaysPerSeason) == date.Day;

    /// <summary>Whether the resident has turned up in this farm's village at all.</summary>
    public static bool IsAround(ResidentDef resident, Simblossom.Domain.State.GameState state, int chapter) =>
        chapter >= resident.FromChapter && (resident.RequiresFlag is null || state.Flags.GetValueOrDefault(resident.RequiresFlag) != 0);

    /// <summary>
    /// The co-op hall on meeting day, else their home once it is open, otherwise the day's place from the schedule
    /// (or the new place they have moved to, on the same days).
    /// </summary>
    public static string? LocationOn(ResidentDef resident, GameDate date, Simblossom.Domain.State.GameState state, GameContent content) =>
        CoopService.IsMeeting(state, date, content) ? Simblossom.Domain.State.Buildings.Depot
        : resident.Home is { } home && state.Level(home.Building) >= home.Level ? home.Place
        : LocationOn(resident, date) is not { } place ? null
        : resident.Move is { } move && Simblossom.Domain.Story.StoryService.Seen(state, move.AfterScene) ? move.Place
        : place;

    /// <summary>Where a resident is on a given day, or null when they are not out and about.</summary>
    public static string? LocationOn(ResidentDef resident, GameDate date) =>
        resident.Schedule.TryGetValue(date.Weekday, out string? place) ? place : null;

    /// <summary>The chapter's everyday lines, falling back to the nearest earlier chapter that has some.</summary>
    public static IReadOnlyList<string> LinesFor(ResidentDef resident, int chapter, bool bunting = false)
    {
        // SB-22: from Chapter 3, a resident who has a "bunting" line says it too (after the chapter's own lines) while Bunting stands on the farm.
        if (bunting && chapter >= 3 && resident.Lines.TryGetValue("bunting", out var extra) && extra.Count > 0)
            return [.. LinesFor(resident, chapter), .. extra];
        for (int c = chapter; c >= 0; c--)
        {
            if (resident.Lines.TryGetValue($"ch{c}", out var lines) && lines.Count > 0) return lines;
        }
        foreach (var lines in resident.Lines.Values)
            if (lines.Count > 0) return lines;
        return ["Lovely to see you."];
    }

    /// <summary>
    /// A chat: once a day it earns points; the everyday lines are said in order and the last one repeats.
    /// A second chat on the same day still gets a line, but no points.
    /// </summary>
    public static FriendshipOutcome Chat(ResidentState state, ResidentDef resident, GameDate date, int chapter, GameContent content, int extraPoints = 0, bool bunting = false)
    {
        state.Met = true;
        var lines = LinesFor(resident, chapter, bunting);
        string chapterKey = $"ch{chapter}";
        if (state.LineChapter != chapterKey)
        {
            state.LineChapter = chapterKey;
            state.LineIndex = 0;
        }

        if (ChattedToday(state, date))
            return new FriendshipOutcome(ActionResult.Done, 0, lines[Math.Min(Math.Max(0, state.LineIndex - 1), lines.Count - 1)]);

        string line = lines[Math.Min(state.LineIndex, lines.Count - 1)];
        state.LineIndex = Math.Min(state.LineIndex + 1, lines.Count);
        state.LastChatDay = date.DayIndex;
        int gained = Add(state, content.Friendship.Chat + extraPoints, content);
        return new FriendshipOutcome(ActionResult.Done, gained, line, PendingThankYou(state, resident, content));
    }

    /// <summary>A gift: once a week. Liked items earn more, and a birthday doubles it.</summary>
    public static FriendshipOutcome Gift(ResidentState state, ResidentDef resident, string itemId, GameDate date, GameContent content, Quality quality = Quality.Standard)
    {
        if (GiftedThisWeek(state, date)) return new FriendshipOutcome(ActionResult.Refused(AlreadyGifted), 0);

        state.Met = true;
        bool liked = resident.Likes.Contains(itemId) || (resident.LikesExceptional && quality == Quality.Exceptional);
        bool birthday = IsBirthday(resident, date);
        int points = (liked ? content.Friendship.LikedGift : content.Friendship.OtherGift) * (birthday ? content.Friendship.BirthdayGiftMultiplier : 1);
        state.LastGiftWeek = WeekIndex(date);
        int gained = Add(state, points, content);

        string line = birthday ? resident.BirthdayLine : liked ? "Oh, my favourite. Thank you!" : "That's kind of you. Thank you.";
        return new FriendshipOutcome(ActionResult.Done, gained, line, PendingThankYou(state, resident, content));
    }

    /// <summary>A delivery to this resident's address.</summary>
    public static int Delivery(ResidentState state, GameContent content)
    {
        state.Met = true;
        return Add(state, content.Friendship.Delivery, content);
    }

    /// <summary>Adds points (never removes any) and returns how many were actually gained.</summary>
    public static int Add(ResidentState state, int points, GameContent content)
    {
        if (points <= 0) return 0;
        int before = state.Points;
        state.Points = Math.Min(content.Friendship.MaxPoints, state.Points + points);
        return state.Points - before;
    }

    /// <summary>The thank-you gift that is now due (at 3 and 5 hearts), marking it as given.</summary>
    public static ThankYou? PendingThankYou(ResidentState state, ResidentDef resident, GameContent content)
    {
        int hearts = Hearts(state, content);
        foreach (var thanks in resident.ThankYous.OrderBy(t => t.Hearts))
        {
            if (thanks.Hearts > state.ThankedHearts && hearts >= thanks.Hearts)
            {
                state.ThankedHearts = thanks.Hearts;
                return thanks;
            }
        }
        return null;
    }

    /// <summary>Hearts in words: "3 of 5 hearts".</summary>
    public static string HeartWords(ResidentState state, GameContent content) => $"{Hearts(state, content)} of 5 hearts";
}
