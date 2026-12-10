using Simblossom.Domain.Content;
using Simblossom.Domain.Farming;
using Simblossom.Domain.State;

namespace Simblossom.Domain.Gathering;

/// <summary>32.1: the axe and the pickaxe. Bought once, from the Foreman, with coins.</summary>
public static class ToolService
{
    public static ToolDef? Find(GameContent content, string id) => content.Rules.ToolShopItems.FirstOrDefault(t => t.Id == id);

    public static bool Has(GameState state, string id) => Level(state, id) > 0;

    public static int Level(GameState state, string id) => id switch
    {
        "axe" => state.Tools.AxeLevel,
        "pickaxe" => state.Tools.PickaxeLevel,
        _ => 0,
    };

    /// <summary>Why this cannot be bought now, or null when it can.</summary>
    public static string? Refusal(GameState state, GameContent content, string id)
    {
        var tool = Find(content, id);
        if (tool is null) return "The Foreman has nothing like that.";
        if (Has(state, id)) return $"You already have the {tool.Name.ToLowerInvariant()}.";
        if (state.Wallet.Coins < tool.Price) return $"The {tool.Name.ToLowerInvariant()} costs {tool.Price} coins. You have {state.Wallet.Coins}.";
        return null;
    }

    public static ActionResult Buy(GameState state, GameContent content, string id)
    {
        string? why = Refusal(state, content, id);
        if (why is not null) return ActionResult.Refused(why);
        var tool = Find(content, id)!;
        state.Wallet.Spend(tool.Price, Records.CoinFlow.Store);
        switch (id)
        {
            case "axe": state.Tools.AxeLevel = 1; break;
            case "pickaxe": state.Tools.PickaxeLevel = 1; break;
        }
        return ActionResult.DoneWithNote($"Bought the {tool.Name.ToLowerInvariant()} for {tool.Price} coins.");
    }
}
