using Simblossom.Contracts;
using Simblossom.Domain.Calendar;
using Simblossom.Domain.State;

namespace Simblossom.Engine;

public sealed partial class GameSession
{
    public const string EarnedTodayFlag = "earned.today";
    public const string EarnedYesterdayFlag = "earned.yesterday";

    /// <summary>Coins earned since waking up (the End of day screen's "+86 today").</summary>
    public int EarnedToday => State.Flags.GetValueOrDefault(EarnedTodayFlag);

    /// <summary>Coins earned on the day before (the Morning summary's footer).</summary>
    public int EarnedYesterday => State.Flags.GetValueOrDefault(EarnedYesterdayFlag);

    /// <summary>Called wherever the player is paid: sales, market takings, deliveries.</summary>
    internal void AddEarnings(int coins)
    {
        if (coins > 0) State.Flags[EarnedTodayFlag] = EarnedToday + coins;
    }

    private CommandResult DoChangeLook(LookChoice look, string? pronouns)
    {
        if (look.Face is not ("woman" or "man" or "nb")) return CommandResult.Refused("That isn't one of the farmers.");

        static int Swatch(int colour) => Math.Clamp(colour, -1, FarmerLook.ColourCount - 1);
        State.Player.Look = new FarmerLook(Math.Clamp(look.Skin, 0, 4), look.Face, look.HairStyle, Math.Clamp(look.HairColor, 0, 4), look.Top, look.Legs, look.Shoes, look.Hat, look.Item,
            Swatch(look.TopColor), Swatch(look.LegsColor), Swatch(look.ShoesColor), Swatch(look.HatColor), Swatch(look.ItemColor));
        State.Player.Pronouns = pronouns ?? look.Face switch { "woman" => "she", "man" => "he", _ => "they" };
        return CommandResult.Done;
    }

    /// <summary>The Calendar screen's week: Monday to Sunday around today, with the forecast for the days it covers.</summary>
    public CalendarSnapshot BuildCalendar()
    {
        var today = State.Date;
        // Weeks run Monday to Sunday on the screen; a season starts on a Sunday, which closes the first (short) week.
        int offsetToMonday = today.Weekday == Weekday.Sunday ? -6 : -((int)today.Weekday - 1);
        // The design counts Mon 9 – Sun 15 as week 2, so days 2–8 (and the opening Sunday) are week 1.
        int week = Math.Max(0, today.Day - 2) / 7 + 1;

        var days = new List<CalendarDay>(7);
        int todayIndex = 0;
        for (int i = 0; i < 7; i++)
        {
            int index = today.DayIndex + offsetToMonday + i;
            if (index < 0)
            {
                days.Add(new CalendarDay(0, ((Weekday)((i + 1) % 7)).ToString()[..3], true, false, null, null, "", "Before the farm", "", null, null));
                continue;
            }
            var date = GameDate.FromDayIndex(index);
            bool isToday = date == today, past = index < today.DayIndex;
            if (isToday) todayIndex = i;
            var weather = State.Forecast.For(date);

            string tag = isToday ? "Today"
                : weather is { Kind: WeatherKind.Rain } ? "Rain"
                : date.IsMarketDay ? "Market"
                : "Store";

            string weatherWords = weather?.ToWords().ToLowerInvariant() ?? "";
            string title = $"{(isToday ? "Today · " : "")}{date.Weekday} {date.Day}" + (weather is null ? "" : $" · {weatherWords}");
            string detail = past ? "This day has passed."
                : weather is null ? "Too far ahead to tell the weather."
                : DayAdvice(date, weather.Value, isToday);

            (string? label, string? screen) = past ? (null, null)
                : isToday ? ("Back to the farm", "farm")
                : date.IsMarketDay && date.Weekday == Weekday.Saturday ? ("Set up the market stall", "marketstall")
                : date.Weekday == Weekday.Sunday ? ("See the neighbours", "journal:neighbours")
                : date.Weekday == Weekday.Friday ? ("Visit the workshop", "workshop")
                : (null, null);

            days.Add(new CalendarDay(date.Day, date.Weekday.ToString()[..3], past, isToday, weather?.ToWords(), weather is null ? null : SnapshotBuilder.WeatherIcon(weather.Value), tag, title, detail, label, screen));
        }

        var next = (Season)(((int)today.Season + 1) % GameDate.SeasonsPerYear);
        return new CalendarSnapshot(
            $"{today.Season} · week {week}",
            $"Day {today.Day} of {GameDate.DaysPerSeason} · {next.ToString().ToLowerInvariant()} starts after Day {GameDate.DaysPerSeason}",
            days, todayIndex);
    }

    private static string DayAdvice(GameDate date, DayWeather weather, bool isToday)
    {
        string water = weather.Kind == WeatherKind.Rain
            ? "Rain waters every outdoor plot."
            : weather.Hot ? "A hot day: the soil dries faster, so water well."
            : isToday ? "Water your crops: no rain today." : "No rain: the crops will want water.";
        string selling = date.IsMarketDay ? "The market is open in the village." : "The store buys produce on weekdays.";
        return $"{water} {selling}";
    }
}
