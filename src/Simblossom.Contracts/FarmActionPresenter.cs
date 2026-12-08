namespace Simblossom.Contracts;

/// <summary>What the farmer has in front of them.</summary>
public enum AtHandKind { Nothing, Plot, Debris, Clutter, Pond }

/// <summary>The green button and the tool dock, as they should look now.</summary>
public sealed record FarmAction(bool ButtonShown, string Label, string Icon, bool Enabled, bool DockShown);

/// <summary>
/// One green button does whatever is in front of the farmer, and nothing shows when there is nothing to do.
/// The tools only show on a plot (or while a lesson points at them). The Engine still decides what each action does.
/// </summary>
public static class FarmActionPresenter
{
    public static FarmAction For(AtHandKind kind, Tool tool, string toolVerb, string? debrisKind, bool hasRod, bool lessonWantsDock) => kind switch
    {
        AtHandKind.Plot => new(true, toolVerb, ToolIcon(tool), true, true),
        AtHandKind.Debris when debrisKind == "mushrooms" => new(true, "Pick", "props/mushrooms", true, lessonWantsDock),
        AtHandKind.Debris or AtHandKind.Clutter => new(true, "Clear", ToolIcon(Tool.Hoe), true, lessonWantsDock),
        AtHandKind.Pond => new(true, hasRod ? "Fish" : "No rod", "ui/icons/rod", hasRod, lessonWantsDock),
        _ => new(false, toolVerb, ToolIcon(tool), false, lessonWantsDock),
    };

    private static string ToolIcon(Tool tool) => tool switch
    {
        Tool.WateringCan => "ui/icons/watering_can",
        Tool.Hoe => "ui/icons/hoe",
        Tool.Seeds => "ui/icons/seeds",
        _ => "ui/icons/basket",
    };
}
