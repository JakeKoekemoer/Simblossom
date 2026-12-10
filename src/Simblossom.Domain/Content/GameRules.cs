namespace Simblossom.Domain.Content;

/// <summary>
/// The numbers of the game that belong to no other content file (game-rules.json). They are data so the player can change them (B30).
/// </summary>
public sealed record GameRules(
    CalendarRules Calendar,
    AnimalRules Animals,
    int CafeMinChapter,
    int DebrisIronPerMille,
    int SlipWaitingCap,
    int SupplierWeeklyLimit,
    NewFarmRules NewFarm,
    PracticeRules Practice,
    FeelRules Feel,
    PresentationRules Presentation,
    PerkRules Perks,
    IReadOnlyList<GatherPlace>? Gathering = null,
    IReadOnlyList<ToolDef>? ToolShop = null)
{
    /// <summary>The forest, the old quarry and the iron mine (P30.32).</summary>
    public IReadOnlyList<GatherPlace> GatherPlaces => Gathering ?? [];

    /// <summary>What the Foreman sells (32.1): the axe and the pickaxe.</summary>
    public IReadOnlyList<ToolDef> ToolShopItems => ToolShop ?? [];
}

/// <summary>A tool the Foreman sells for coins, once. Gathering places name the tool they need.</summary>
public sealed record ToolDef(string Id, string Name, int Price, string Text);

/// <summary>A place that gives a material for stamina, a limited amount a day. <paramref name="Yield"/> items come with each gather.</summary>
public sealed record GatherPlace(string Id, string Name, string Item, int PerDay, int Stamina, int OpensChapter, int Yield = 1, string? Tool = null);

/// <summary>What the higher building levels give (Appendix B17). Which level gives it is the game's own.</summary>
public sealed record PerkRules(
    int KitchenGardenCompost, int HarvestSupperHearts, int StoreChatBonusPoints, int CoopSignHearts, Calendar.Weekday CoopHallMeetingDay,
    int CafeTerracePercent, int TeaRoomSunflowers, int ConservatoryJars, int ConservatoryPayPercent,
    int NeighbourStacks, int NeighbourStackSize, int NeighbourCommissionPercent);

public sealed record CalendarRules(int DaysPerSeason);

public sealed record AnimalRules(
    int HoneyEveryNights, int HoneyPerHiveMax, int OrchardEveryNights, int OrchardApples, int HouseApples,
    int StandCapacity, int StandSellsPerNight);

public sealed record NewFarmRules(int Coins, int LettuceSeeds, int TurnipSeeds);

public sealed record PracticeRules(int RipeLettuce, int GrowingTurnips, int ClearedSoil);

/// <summary>How fast things move on the farm, in world units a second.</summary>
public sealed record FeelRules(int WalkSpeed, int CompanionSpeed);

public sealed record PresentationRules(int MarketSceneMs, int ToastMs, int PlopMs);
