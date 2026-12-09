using Simblossom.Domain.Calendar;
using Simblossom.Domain.Content;
using Simblossom.Domain.Economy;
using Simblossom.Domain.Farming;
using Simblossom.Domain.Inventory;
using Simblossom.Domain.Player;
using Simblossom.Domain.Rng;
using Simblossom.Domain.State;

namespace Simblossom.Engine;

/// <summary>What the New farm screen collects.</summary>
public sealed record NewGameOptions(
    ulong Seed,
    string PlayerName = "Farmer",
    string FarmName = "Hedgerow Farm",
    string Pronouns = "they",
    Pace Pace = Pace.Relaxed,
    FarmerLook? Look = null,
    float SpawnX = 1180,
    float SpawnY = 640,
    IReadOnlyList<string>? HomePlotIds = null,
    int StartChapter = 1,
    GameDate? StartDate = null);

/// <summary>Builds the starting state of Appendix B1.</summary>
public static class NewGame
{
    public const string HomeFieldId = "field";

    /// <summary>The 16 home plots of the design: columns A–D, rows 1–4.</summary>
    public static readonly IReadOnlyList<string> DefaultHomePlotIds =
        (from row in Enumerable.Range(1, 4) from col in "ABCD" select $"{col}{row}").ToList();

    public static GameState Create(GameContent content, NewGameOptions options)
    {
        var rng = RngStreams.FromSeed(options.Seed);
        var start = options.StartDate ?? GameDate.Start;
        var state = new GameState
        {
            Seed = options.Seed,
            Rng = rng,
            Date = start,
            Forecast = Forecast.Create(start, content.Weather, rng.Get(RngStreams.Weather)),
            Pace = options.Pace,
            Player = new PlayerState
            {
                Name = options.PlayerName,
                FarmName = options.FarmName,
                Pronouns = options.Pronouns,
                Look = options.Look ?? new FarmerLook(),
                Stamina = new Stamina(StaminaService.Max(1, content), StaminaService.Max(1, content)),
                X = options.SpawnX,
                Y = options.SpawnY,
            },
            Inventory = new PlayerInventory(
                InventoryService.SatchelCapacity(1, content),
                InventoryService.StorageCapacity(1, 0, 0, content),
                InventoryService.CropCapacity(1, content)),
            Wallet = new Wallet(content.Rules.NewFarm.Coins),
        };
        InventoryService.Configure(state.Inventory, content);

        // Every building starts at level 1 (shack, leaky shed, polytunnel, hutch, trestle table, struggling store…).
        foreach (string building in Buildings.All) state.BuildingLevels[building] = 1;
        state.Flags[Domain.Story.StoryService.ChapterFlag] = options.StartChapter;
        // A real player's farm (Chapter 0) has its practice farm first; the debug and test farms (Chapter 1) do not.
        if (options.StartChapter == 0 && content.Tutorial.Steps.Count > 0) state.Flags[Domain.Tips.TutorialService.PendingFlag] = 1;

        // The home field: 16 overgrown plots behind the wild hedgerow.
        var home = new FieldState { Id = HomeFieldId, Name = "Home field", FenceLevel = 1 };
        foreach (string id in options.HomePlotIds ?? DefaultHomePlotIds)
            home.Plots.Add(new Plot { Id = id, FieldId = HomeFieldId });
        state.Fields[HomeFieldId] = home;

        // The shopkeeper's gift.
        InventoryService.AddSeeds(state.Inventory, "lettuce", content.Rules.NewFarm.LettuceSeeds);
        InventoryService.AddSeeds(state.Inventory, "turnip", content.Rules.NewFarm.TurnipSeeds);
        state.Tools.SelectedSeed = "lettuce";
        state.Tools.Selected = ToolKind.Hoe;

        return state;
    }
}
