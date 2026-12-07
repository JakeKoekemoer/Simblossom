using Simblossom.Domain.Calendar;
using Simblossom.Domain.Content;
using Simblossom.Domain.Farming;
using Simblossom.Domain.State;
using Simblossom.Domain.Tips;

namespace Simblossom.Engine;

/// <summary>
/// The practice farm: a small, tidy farm the guided walkthrough teaches on, apart from the real game. It is built from the player's
/// name and look, is never saved, and has none of the story (no scenes, order slips, lots for sale, debris or clutter), so nothing in
/// it can matter later. Its field has what each lesson needs: ripe lettuce to pick, turnips already growing, cleared soil, and weeds to
/// clear. It has the pond, the decor spots, the bench (at its first level, so there is an upgrade to learn) and the village too, and it
/// starts on a Friday: the store buys today, and after the first night it is Saturday and the market is open.
/// </summary>
public static class PracticeFarm
{
    /// <summary>The flag that marks a state as the practice farm.</summary>
    public const string Flag = "practice";

    /// <summary>A Friday in spring: weekday store prices today, a market day after one night.</summary>
    public static readonly GameDate StartDate = new(1, Season.Spring, 6);

    public static bool IsPractice(IReadOnlyDictionary<string, int> flags) => flags.GetValueOrDefault(Flag) != 0;

    /// <summary>Builds the practice farm for this player. The walkthrough starts at its first step.</summary>
    public static GameState Create(GameContent content, PlayerState player, float spawnX = 1180, float spawnY = 640, IReadOnlyList<string>? homePlotIds = null)
    {
        var state = NewGame.Create(content, new NewGameOptions(
            Seed: 4242,
            PlayerName: player.Name,
            FarmName: "Practice farm",
            Pronouns: player.Pronouns,
            Pace: Pace.Relaxed, // a practice farm never punishes: crops wait for water
            Look: player.Look,
            SpawnX: spawnX,
            SpawnY: spawnY,
            HomePlotIds: homePlotIds,
            StartChapter: 1,
            StartDate: StartDate));
        state.Flags[Flag] = 1;

        var plots = state.Fields[NewGame.HomeFieldId].Plots;
        var season = state.Date.Season;
        var lettuce = content.Crop("lettuce");
        var turnip = content.Crop("turnip");
        // The home field is dressed in plot order: ripe lettuce, growing turnips, cleared soil, then weeds.
        var (ripe, growing, cleared) = (content.Rules.Practice.RipeLettuce, content.Rules.Practice.GrowingTurnips, content.Rules.Practice.ClearedSoil);
        for (int i = 0; i < plots.Count && i < ripe + growing + cleared; i++)
        {
            var plot = plots[i];
            Require(PlotService.Clear(plot, content), plot.Id);
            if (i < ripe)
            {
                Require(PlotService.Plant(plot, lettuce, season, content), plot.Id);
                plot.Crop!.Progress = lettuce.GrowthDays; // planting never starts a crop ready, so ripen it here
                plot.Water = 60;
            }
            else if (i < ripe + growing)
            {
                Require(PlotService.Plant(plot, turnip, season, content, startProgress: 1), plot.Id);
                plot.Water = 60;
            }
        }

        TutorialService.Start(state.Flags);
        TutorialGrants.Apply(state, content, content.Tutorial.Steps, 0, 1); // the first step is entered now
        return state;
    }

    private static void Require(ActionResult result, string plotId)
    {
        if (!result.Ok) throw new InvalidOperationException($"The practice farm could not dress plot {plotId}: {result.Reason}");
    }
}
