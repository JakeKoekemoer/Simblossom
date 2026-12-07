using Simblossom.Contracts;
using Simblossom.Domain.Calendar;
using Simblossom.Domain.Rng;
using Simblossom.Domain.State;
using Simblossom.Domain.Village;

namespace Simblossom.Engine;

/// <summary>The Inn board (Appendix B26).</summary>
public sealed partial class GameSession
{
    /// <summary>Night step 7: on Monday the board's empty places are filled.</summary>
    internal void RunInnNight(NightReport report)
    {
        if (!InnService.IsOpen(State) || State.Date.Next().Weekday != Weekday.Monday) return;
        if (InnBoardService.Fill(State, Content, State.Rng.Get(RngStreams.Requests)).Count > 0)
            report.ExtraRows.Add(new MorningRow(Content.Resident(InnService.ChefId).Portrait, "New requests on the Inn board.", "inn"));
    }

    private CommandResult DoSendInnRequest(string id)
    {
        var result = InnBoardService.Send(State, Content, id, State.Rng.Get(RngStreams.Requests), out var sent);
        if (!result.Ok) return From(result);

        AddEarnings(sent.Coins);
        Raise(new StarsGained(sent.Stars));
        Raise(new CoinsChanged(State.Wallet.Coins));
        RequestAutosave("inn");

        string note = $"Sent. +{sent.Coins} coins, +{sent.Stars} ★.";
        if (sent.BonusWords is not null) note += $" The Chef adds {sent.BonusWords}.";
        return new CommandResult(true, Note: note);
    }

    public InnBoardSnapshot BuildInnBoard()
    {
        int level = State.Level(Buildings.Inn);
        var cards = InnBoardService.Waiting(State).Select(Card).ToList();
        return new InnBoardSnapshot(InnService.IsOpen(State), level, Content.Building(Buildings.Inn).Level(level).Name, InnService.Stars(State), cards);
    }

    private InnCard Card(InnRequest request)
    {
        var dishes = request.Lines.Select(l =>
        {
            var item = Content.Item(Content.Recipe(l.Dish).Item!);
            return new InnDish(l.Dish, item.Id, item.Name, l.Quantity, InnBoardService.Have(State, Content, l.Dish, request.Condition));
        }).ToList();
        var lacking = dishes.Where(d => d.Have < d.Quantity).ToList();

        string title = request.Tasting ? "Tasting menu" : $"{dishes[0].Quantity} × {dishes[0].Name}";
        string? condition = request.Condition switch
        {
            InnCondition.Fresh => "Fresh or better",
            InnCondition.Exceptional => "Exceptional",
            InnCondition.Foraged => "Foraged",
            InnCondition.Oven => "From the oven",
            InnCondition.Smokehouse => "From the smokehouse",
            _ => null,
        };
        string reward = $"{InnBoardService.Reward(State, Content, request)} coins · {InnBoardService.StarsFor(Content, request)} ★ · +{Content.Inn.Board.Friendship} Chef";
        string state = lacking.Count == 0
            ? "✓ Ready to send"
            : "Needs " + string.Join(", ", lacking.Select(d => $"{d.Quantity - d.Have} {d.Name.ToLowerInvariant()}"));

        return new InnCard(request.Id, title, request.Tasting, condition, dishes, reward, state, lacking.Count == 0,
            lacking.Count > 0 ? lacking[0].DishId : dishes[0].DishId);
    }
}
