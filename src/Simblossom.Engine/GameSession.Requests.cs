using Simblossom.Contracts;
using Simblossom.Domain.Kitchen;
using Simblossom.Domain.Rng;
using Simblossom.Domain.Story;

namespace Simblossom.Engine;

/// <summary>Requests from the village (Appendix B25): the board in the kitchen and the Journal's tab.</summary>
public sealed partial class GameSession
{
    /// <summary>Night step 7: a new request may be pinned for the morning.</summary>
    internal void RunRequestsNight(NightReport report)
    {
        var arrived = KitchenRequestService.Night(State, Content, StoryService.Chapter(State), State.Date.Next(), State.Rng.Get(RngStreams.Requests));
        foreach (var request in arrived)
            report.ExtraRows.Add(new MorningRow(Content.Resident(request.From).Portrait,
                $"{Content.Resident(request.From).Name} pinned a request in your kitchen.", "journal:requests"));
    }

    private CommandResult DoSendRequest(string id)
    {
        var result = KitchenRequestService.Send(State, Content, id, out var sent);
        if (!result.Ok) return From(result);

        AddEarnings(sent.Coins);
        Raise(new RequestDelivered(id));
        Raise(new CoinsChanged(State.Wallet.Coins));
        RequestAutosave("request");

        string note = $"Sent to {Content.Resident(sent.From).Name}. +{sent.Coins} coins, +{Content.Requests.Friendship} friendship.";
        if (sent.Learned.Count > 0) note += $" You learned {string.Join(" and ", sent.Learned.Select(n => n.ToLowerInvariant()))}.";
        if (sent.Gift is not null) note += $" They handed you {sent.Gift}.";
        return new CommandResult(true, Note: note);
    }

    public RequestsSnapshot BuildRequests() =>
        new(KitchenRequestService.Waiting(State).Select(Request).ToList());

    private RequestRow Request(RequestInstance request)
    {
        var resident = Content.Resident(request.From);
        var def = Content.Requests.Chain.FirstOrDefault(c => c.Id == request.Id);
        string? dish = request.Dish ?? KitchenRequestService.ExceptionalDish(State, Content);

        string ask, state;
        bool canSend;
        if (request.Dish is null)
        {
            ask = $"{request.Quantity} Exceptional dish (any)";
            canSend = dish is not null;
            state = dish is null ? "Needs the finest ingredients" : $"✓ {Content.Item(dish).Name}";
        }
        else
        {
            var item = Content.Item(Content.Recipe(request.Dish).Item!);
            int have = State.Inventory.CountEverywhere(item.Id);
            ask = $"{request.Quantity} × {item.Name}";
            canSend = have >= request.Quantity;
            state = canSend ? $"✓ You have {have}" : Lacking(request.Dish, request.Quantity - have);
        }

        string coins = dish is null ? "Coins" : $"{KitchenRequestService.Reward(Content, dish, request.Quantity)} coins";
        string reward = $"{coins} · +{Content.Requests.Friendship} friendship";
        if (def is not null && Content.Recipes.Values.Any(r => r.Learn == def.Id)) reward += " · teaches a new recipe";
        if (def?.Gift is not null) reward += $" · {def.Gift}";

        return new RequestRow(request.Id, resident.Name, resident.Portrait, request.Line, request.Dish,
            dish is null ? null : Content.Item(dish).Id, ask, reward, state, canSend);
    }

    /// <summary>What is still needed to cook this many more, by the closest way of cooking it.</summary>
    private string Lacking(string recipeId, int times)
    {
        var recipe = Content.Recipe(recipeId);
        var lacking = recipe.NeedSets()
            .Select(set => set.Needs
                .Select(n => (n.Key, Short: n.Value * times - Domain.Construction.CraftingService.Available(State, Content, recipe, n.Key)))
                .Where(n => n.Short > 0).ToList())
            .OrderBy(set => set.Sum(n => n.Short))
            .First();
        return lacking.Count == 0
            ? "Ingredients ready"
            : "Missing " + string.Join(", ", lacking.Select(n => $"{n.Short} {Content.Item(n.Key).Name.ToLowerInvariant()}"));
    }
}
