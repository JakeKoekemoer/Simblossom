using Simblossom.Domain.Content;
using Simblossom.Domain.Player;
using Simblossom.Domain.Rng;

namespace Simblossom.Domain.Construction;

/// <summary>What clearing a bit of the meadow gives (Appendix B11).</summary>
public readonly record struct DebrisGain(string Item, int Quantity);

/// <summary>Rocks give stone (and sometimes iron), stumps give timber, mushroom patches give mushrooms.</summary>
public static class DebrisService
{

    public static string Name(string kind) => kind switch
    {
        "rock" => "Rock",
        "stump" => "Stump",
        _ => "Mushroom patch",
    };

    /// <summary>"Clear it with the hoe for 2–3 stone": said on the card before you spend any stamina.</summary>
    public static string Promise(string kind) => kind switch
    {
        "rock" => "Clear it with the hoe for 2–3 stone, and now and then some iron.",
        "stump" => "Clear it with the hoe for 2–3 timber.",
        _ => "Pick them for 2–3 wild mushrooms.",
    };

    public static StaminaAction Cost(string kind) => kind == "mushrooms" ? StaminaAction.Collect : StaminaAction.ClearDebris;

    /// <summary>Rolls what a cleared spot gives, from the "events" stream.</summary>
    public static IReadOnlyList<DebrisGain> Clear(string kind, Pcg32 events, GameContent content)
    {
        int amount = 2 + events.NextInt(2); // 2 or 3
        switch (kind)
        {
            case "rock":
            {
                var gains = new List<DebrisGain> { new("stone", amount) };
                if (events.ChancePerMille(content.Rules.DebrisIronPerMille)) gains.Add(new DebrisGain("iron", 1));
                return gains;
            }
            case "stump":
                return [new DebrisGain("timber", amount)];
            default:
                return [new DebrisGain("mushrooms", amount)];
        }
    }
}
