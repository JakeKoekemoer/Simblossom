namespace Simblossom.Contracts;

/// <summary>Something that happened. The App reacts to events (toasts, sounds, opening cards); it never changes state itself.</summary>
public interface IGameEvent;

public sealed record ToastEvent(string Text) : IGameEvent;
public sealed record PlotCleared(string PlotId) : IGameEvent;
public sealed record Planted(string PlotId, string CropId) : IGameEvent;
public sealed record Watered(string PlotId) : IGameEvent;
public sealed record Harvested(string PlotId, string ItemId, QualityLevel Quality, int Quantity) : IGameEvent;
public sealed record DugUp(string PlotId) : IGameEvent;
public sealed record Composted(string PlotId) : IGameEvent;
public sealed record Sold(string ItemId, int Quantity, int Coins) : IGameEvent;
public sealed record Bought(int Coins) : IGameEvent;
public sealed record CoinsChanged(int Coins) : IGameEvent;
public sealed record StaminaChanged(int Current, int Max) : IGameEvent;
public sealed record ToolSelected(Tool Tool) : IGameEvent;
public sealed record WalkStarted(TargetId Target) : IGameEvent;
public sealed record Arrived(TargetId Target) : IGameEvent;
public sealed record SatDown : IGameEvent;
public sealed record StoodUp : IGameEvent;

/// <summary>SB-28: a small visitor came to the bench / reacted to a tap (<see cref="First"/> when it is new to the almanac) / left when the farmer stood.</summary>
public sealed record VisitorArrived(string Id) : IGameEvent;
public sealed record VisitorReacted(string Id, bool First) : IGameEvent;
public sealed record VisitorLeft(string Id) : IGameEvent;

/// <summary>SB-29: the bench has rested the farmer: the next few tool actions cost no stamina.</summary>
public sealed record RestedGranted(int Charges) : IGameEvent;

/// <summary>SB-26: a chime was struck (0 to 4 flowers, 5 to 7 tubes). The App plays the note and bends the flower.</summary>
public sealed record ChimeTapped(int Index) : IGameEvent;

/// <summary>SB-26: the quiet echo of the last notes played (at most eight, in order).</summary>
public sealed record ChimeEcho(IReadOnlyList<int> Notes) : IGameEvent;

/// <summary>SB-27: the farmer's thought on the bench (the App shows it as an italic card).</summary>
public sealed record ThoughtShown(string Id, string Text) : IGameEvent;
public sealed record ErrorEvent(string Text) : IGameEvent;
public sealed record FenceUpgraded(string FieldId, int Level) : IGameEvent;

/// <summary>One row of the Morning summary, with the screen its shortcut opens (may be empty).</summary>
public sealed record MorningRow(string Icon, string Text, string Shortcut = "");

public sealed record MorningSummary(string DateText, string WeatherWords, IReadOnlyList<MorningRow> Rows);

public sealed record DayEnded(MorningSummary Summary) : IGameEvent;
