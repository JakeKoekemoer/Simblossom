namespace Simblossom.Contracts;

/// <summary>One thing the round action button can do now: a card button that used to sit on the card as text.</summary>
public sealed record ActionChoice(string Id, string Label, string Icon, bool Main = false, bool Enabled = true);

/// <summary>The task shown on the big button, and the others offered as small round icons beside it.</summary>
public sealed record ActionLayout(ActionChoice Current, IReadOnlyList<ActionChoice> Others);

/// <summary>
/// 31.7 (play-test): the cards' text buttons moved to the round action button at the bottom right. It shows the current task;
/// small icons round it change the task. Pure arrangement and geometry, so it can be tested without a screen. The Engine still decides what each task does.
/// </summary>
public static class ActionButtonPresenter
{
    public const int MaxSatellites = 4;

    /// <summary>Drawn across, in design units, and the size of the area that answers a tap (a finger needs about 48).</summary>
    public const double SatelliteSize = 38, SatelliteTap = 48;

    /// <summary>The longest label that fits under the icon of the big button.</summary>
    public const int LabelLength = 10;

    /// <summary>The current task and the others. The current one is the chosen one if it is still offered, else the first main task, else the first.</summary>
    public static ActionLayout? Arrange(IReadOnlyList<ActionChoice> all, string? chosenId)
    {
        if (all.Count == 0) return null;
        var current = all.FirstOrDefault(a => a.Id == chosenId)
                      ?? all.FirstOrDefault(a => a.Main)
                      ?? all[0];
        var others = all.Where(a => a.Id != current.Id).Take(MaxSatellites).ToList();
        return new ActionLayout(current, others);
    }

    /// <summary>A short label for the button. Colour is never the only cue, so the dig-up question is words too.</summary>
    public static string LabelFor(string id, string cardText) => id switch
    {
        "farm.card.bed" => "Sleep",
        "farm.card.kitchen" => "Cook",
        "farm.card.upgrades" => "Upgrades",
        "farm.card.storage" => "Storage",
        "farm.card.waterbeds" => "Beds",
        "farm.card.beds" => "Beds",
        "farm.card.eggs" => "Eggs",
        "farm.card.stock" => "Stock",
        "farm.card.honey" => "Honey",
        "farm.card.apples" => "Apples",
        "farm.card.clearlot" => "Clear lot",
        "farm.plotcard.sprinkler" => "Sprinkler",
        "farm.plotcard.sprinkler_quality" => "Quality",
        "farm.plotcard.pickup" => "Pick up",
        "farm.plotcard.digup" => cardText.StartsWith("Tap again", StringComparison.OrdinalIgnoreCase) ? "Sure?" : "Dig up",
        "farm.plotcard.details" => "Details",
        "farm.decor.sit" => "Sit",
        "farm.decor.move" => "Move",
        "farm.decor.putaway" => "Put away",
        "farm.pond.almanac" => "Almanac",
        _ => Trim(cardText),
    };

    /// <summary>The icon for a task: an existing picture that says it, since the design has no dedicated ones (logged in BLOCKERS).</summary>
    public static string IconFor(string id) => id switch
    {
        "farm.card.bed" => "ui/icons/sleep",
        "farm.card.kitchen" => "ui/icons/recipe_card",
        "farm.card.upgrades" => "ui/icons/star",
        "farm.card.storage" => "ui/icons/storage",
        "farm.card.waterbeds" or "farm.card.beds" => "ui/icons/seeds",
        "farm.card.eggs" => "farm/build/chicken_hutch",
        "farm.card.stock" => "props/harvest_crates",
        "farm.card.honey" => "props/bee_skep",
        "farm.card.apples" => "props/apple_tree",
        "farm.card.clearlot" => "ui/icons/hoe",
        "farm.plotcard.sprinkler" or "farm.plotcard.sprinkler_quality" => "ui/icons/watering_can",
        "farm.plotcard.pickup" => "ui/icons/basket",
        "farm.plotcard.digup" => "ui/icons/hoe",
        "farm.plotcard.details" => "ui/icons/journal",
        "farm.decor.sit" => "props/bench",
        "farm.decor.move" => "ui/icons/map",
        "farm.decor.putaway" => "ui/icons/basket",
        "farm.pond.almanac" => "ui/icons/journal",
        _ => "ui/icons/star",
    };

    private static string Trim(string text)
    {
        text = text.Trim();
        return text.Length <= LabelLength ? text : text[..LabelLength] + "…";
    }

    // Centres, relative to the big button's centre (846, 356), of the satellites for a right-handed player: a rough arc to the upper left,
    // clear of the moon button below it and the zoom bar above. Left-handed mirrors it about the screen's middle.
    private static readonly (double X, double Y)[] Centres = [(762, 330), (774, 284), (818, 262), (722, 306)];

    /// <summary>Where the first <paramref name="count"/> satellites are drawn, in design units.</summary>
    public static IReadOnlyList<TagRect> SatelliteRects(int count, bool leftHanded)
    {
        count = Math.Clamp(count, 0, MaxSatellites);
        var rects = new List<TagRect>(count);
        for (int i = 0; i < count; i++)
        {
            double cx = leftHanded ? TapGuard.DesignWidth - Centres[i].X : Centres[i].X;
            rects.Add(new TagRect(cx - SatelliteSize / 2, Centres[i].Y - SatelliteSize / 2, SatelliteSize, SatelliteSize));
        }
        return rects;
    }
}
