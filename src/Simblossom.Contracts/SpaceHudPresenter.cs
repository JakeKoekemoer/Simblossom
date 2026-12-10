namespace Simblossom.Contracts;

/// <summary>
/// 32.5: the words and the picture on a play space's round action button. Standing by a tree it offers Chop, by rock or ore Mine, and anywhere else
/// Leave, so the one button always does the sensible thing. Colour is never the only cue: the label says it.
/// </summary>
public static class SpaceHudPresenter
{
    public const string LeaveLabel = "Leave";

    public sealed record Action(string Label, string Icon, string? NodeId)
    {
        public bool IsLeave => NodeId is null;
    }

    public static Action Leave { get; } = new(LeaveLabel, "ui/icons/map", null);

    public static string LabelFor(string kind) => kind == ResourceNode.Tree ? "Chop" : "Mine";

    public static string IconFor(string kind) => kind == ResourceNode.Tree ? "ui/icons/axe" : "ui/icons/pickaxe";

    /// <summary>What the button offers: the node the farmer stands at, or Leave.</summary>
    public static Action For(ResourceNode? near) => near is null ? Leave : new Action(LabelFor(near.Kind), IconFor(near.Kind), near.Id);

    /// <summary>The nearest node within <paramref name="reach"/> of the farmer, or null.</summary>
    public static ResourceNode? Nearest(IReadOnlyList<ResourceNode> nodes, float farmerX, float farmerY, float reach)
    {
        ResourceNode? best = null;
        float bestDistance = reach;
        foreach (var node in nodes)
        {
            float dx = node.X - farmerX, dy = node.Y + ResourceNode.StandOffset - farmerY;
            float d = MathF.Sqrt(dx * dx + dy * dy);
            if (d <= bestDistance)
            {
                best = node;
                bestDistance = d;
            }
        }
        return best;
    }

    /// <summary>The line under the place's name: what is left today, or why nothing is.</summary>
    public static string StockText(string itemName, int left, int perDay) =>
        left <= 0 ? $"No {itemName.ToLowerInvariant()} left today. It comes back by morning."
        : $"{left} of {perDay} {itemName.ToLowerInvariant()} left today";
}
