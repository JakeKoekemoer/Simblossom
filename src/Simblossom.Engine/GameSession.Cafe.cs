using Simblossom.Contracts;
using Simblossom.Domain.Construction;

namespace Simblossom.Engine;

/// <summary>The café restoration: give pieces over time, reopen when every bar is full.</summary>
public sealed partial class GameSession
{
    private CommandResult DoGiveToCafe(string item)
    {
        var result = CafeService.Give(State, Content, item, Chapter);
        if (!result.Ok) return From(result);

        if (item == CafeService.CoinsItem) Raise(new CoinsChanged(State.Wallet.Coins));
        RequestAutosave("cafe");
        return From(result);
    }

    private CommandResult DoReopenCafe()
    {
        var result = CafeService.Reopen(State, Content, Chapter);
        if (!result.Ok) return From(result);

        Raise(new BuildingFinished(Domain.State.Buildings.Cafe, Content.Building("cafe").Level(2).Name, 2));
        RequestAutosave("cafe");
        return From(result);
    }

    public CafeSnapshot BuildCafe()
    {
        bool open = CafeService.IsOpen(State);
        var bars = CafeService.Needs(State, Content).Select(n => new CafeBar(n.Item, n.Name, n.Needed, n.Given, n.Have)).ToList();
        string story = open
            ? "The shutters are up, the kettle is on, and the whole corner smells of toast again."
            : "The shutters are stuck, the sign has faded, and the kettle hasn't boiled in years. Bit by bit, it can open again.";
        return new CafeSnapshot(open, Chapter >= CafeService.MinChapter, bars, CafeService.AllFull(State, Content), story);
    }
}
