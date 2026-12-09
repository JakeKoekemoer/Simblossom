namespace Simblossom.Contracts;

/// <summary>What kind of control a settings row is.</summary>
public enum SettingsRowKind { Switch, Volume, Action }

/// <summary>One settings tab: an id for automation and the word on the tab.</summary>
public sealed record SettingsTab(string Id, string Title);

/// <summary>One settings row. <see cref="NeedsFarm"/> rows are shown disabled, with a reason, when no farm is open.</summary>
public sealed record SettingsRowDef(string Id, string Title, string Detail, SettingsRowKind Kind, bool NeedsFarm = false);

/// <summary>
/// P15.1/P15.2: the tabs of the one Settings menu and the rows on each. Plain code with no screen in it. The title screen and the
/// game open the same menu, so the rows are the same; only the farm-bound rows say why they cannot be used without a farm.
/// Every row id is the old id (settings.music and so on).
/// </summary>
public static class SettingsPresenter
{
    public const string SoundTab = "sound";
    public const string DisplayTab = "display";
    public const string ControlsTab = "controls";
    public const string GameTab = "game";
    public const string HelpTab = "help";
    public const string TuningTab = "tuning";

    public static readonly IReadOnlyList<SettingsTab> Tabs =
    [
        new(SoundTab, "Sound"),
        new(DisplayTab, "Display"),
        new(ControlsTab, "Controls"),
        new(GameTab, "Game"),
        new(HelpTab, "Help"),
        new(TuningTab, "Tuning"),
    ];

    /// <summary>The tab shown when the menu first opens.</summary>
    public static string DefaultTab => SoundTab;

    /// <summary>The words shown on a farm-bound row when no farm is open.</summary>
    public const string NoFarmReason = "Open a farm to use this";

    public static bool IsTab(string? id) => Tabs.Any(t => t.Id == id);

    /// <summary>An unknown tab id falls back to the default tab.</summary>
    public static string Normalise(string? id) => IsTab(id) ? id! : DefaultTab;

    public static IReadOnlyList<SettingsRowDef> Rows(string tab) => Normalise(tab) switch
    {
        SoundTab =>
        [
            new("music", "Music", "Quiet acoustic tunes", SettingsRowKind.Switch),
            new("musicvolume", "Music volume", "", SettingsRowKind.Volume),
            new("sound", "Sound effects", "Birds, tools, footsteps", SettingsRowKind.Switch),
            new("soundvolume", "Sound effects volume", "", SettingsRowKind.Volume),
            new("voices", "Character voices", "Neighbours murmur as they talk", SettingsRowKind.Switch),
            new("voicevolume", "Voices volume", "", SettingsRowKind.Volume),
        ],
        DisplayTab =>
        [
            new("largetext", "Large text", "Bigger dialogue and labels", SettingsRowKind.Switch),
            new("reducedeffects", "Reduced effects", "Less motion and sparkle", SettingsRowKind.Switch),
            new("cropbars", "Show crop bars", "Growth and water bars over crops when you are near the field", SettingsRowKind.Switch),
            new("iconlabels", "Show words on labels", "Building view labels say what they mean, not only show an icon", SettingsRowKind.Switch),
            new("strongoutlines", "Strong outlines", "Easier to spot tappable things", SettingsRowKind.Switch),
        ],
        ControlsTab =>
        [
            new("haptics", "Vibration", "A short buzz when the farm looks better", SettingsRowKind.Switch),
            new("lefthanded", "Left-handed", "Swap the tool dock and action button", SettingsRowKind.Switch),
        ],
        GameTab =>
        [
            new("pace", "Pace", "", SettingsRowKind.Action, NeedsFarm: true),
            new("backup", "Back up my farm", "Saves a copy to your phone's files", SettingsRowKind.Action),
            new("restore", "Restore a backup", "Pick a backup file to load", SettingsRowKind.Action),
            new("crashreports", "Crash reports", "", SettingsRowKind.Action),
            new("credits", "Credits", "Who made the game", SettingsRowKind.Action),
        ],
        // The ten dials sit above these two rows (B30).
        TuningTab =>
        [
            new("everynumber", "Every number", "Each chance, price and size on its own", SettingsRowKind.Action),
            new("resettuning", "Back to standard", "Every dial and number as the game shipped", SettingsRowKind.Action),
        ],
        _ =>
        [
            new("tips", "Tips", "A short card the first time you open something", SettingsRowKind.Switch),
            new("guide", "Field guide", "Every seed, item, fish and how things work", SettingsRowKind.Action),
        ],
    };

    /// <summary>Every row id on every tab, in tab order.</summary>
    public static IEnumerable<string> AllRowIds => Tabs.SelectMany(t => Rows(t.Id)).Select(r => r.Id);

    /// <summary>The detail line of the Pace row.</summary>
    public static string PaceDetail(bool relaxed) => relaxed ? "Relaxed · crops never wilt" : "Classic · dry crops lose freshness";

    /// <summary>The detail a row shows: the reason when it needs a farm and none is open, else its own line.</summary>
    public static string Detail(SettingsRowDef row, bool farmOpen, string own) => row.NeedsFarm && !farmOpen ? NoFarmReason : own;

    /// <summary>Spoken description of a tab button.</summary>
    public static string TabDescription(SettingsTab tab, bool active) => active ? $"{tab.Title} tab, selected" : $"{tab.Title} tab";
}
