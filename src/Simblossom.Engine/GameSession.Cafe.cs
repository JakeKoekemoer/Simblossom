using Simblossom.Contracts;
using Simblossom.Domain.Construction;

namespace Simblossom.Engine;

/// <summary>The café and Old Inn restorations: give pieces over time, reopen when every bar is full.</summary>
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
        string? locked = open ? null : RestorationService.Locked(State, Content, Domain.State.Buildings.Cafe, Chapter);
        return new CafeSnapshot(open, locked is null, bars, CafeService.AllFull(State, Content), story, locked);
    }

    private CommandResult DoGiveToInn(string item)
    {
        var result = RestorationService.Give(State, Content, Domain.State.Buildings.Inn, item, Chapter);
        if (!result.Ok) return From(result);

        if (item == RestorationService.CoinsItem) Raise(new CoinsChanged(State.Wallet.Coins));
        RequestAutosave("inn");
        return From(result);
    }

    private CommandResult DoReopenInn()
    {
        var result = RestorationService.Reopen(State, Content, Domain.State.Buildings.Inn, Chapter);
        if (!result.Ok) return From(result);

        Raise(new BuildingFinished(Domain.State.Buildings.Inn, Content.Building(Domain.State.Buildings.Inn).Level(2).Name, 2));
        Domain.Village.InnBoardService.Fill(State, Content, State.Rng.Get(Domain.Rng.RngStreams.Requests)); // two cards are up at once
        Domain.Story.StoryService.Enqueue(State, "inn_reopened");
        Raise(new ScenePending("inn_reopened"));
        RequestAutosave("inn");
        return From(result);
    }

    public CafeSnapshot BuildInnRestoration()
    {
        const string inn = Domain.State.Buildings.Inn;
        bool open = RestorationService.IsOpen(State, inn);
        var bars = RestorationService.Needs(State, Content, inn).Select(n => new CafeBar(n.Item, n.Name, n.Needed, n.Given, n.Have)).ToList();
        string story = open
            ? "Pans on the hooks, bread in the warm, and the front door propped open with a sack of potatoes."
            : "Boards across the windows and a sign that has lost two letters. The range inside is still sound.";
        string? locked = open ? null : RestorationService.Locked(State, Content, inn, Chapter);
        return new CafeSnapshot(open, locked is null, bars, RestorationService.AllFull(State, Content, inn), story, locked);
    }
}
