using Simblossom.Domain.Fishing;
using Simblossom.Contracts;
using Simblossom.Domain.Construction;
using Simblossom.Domain.State;

namespace Simblossom.Engine;

/// <summary>The workshop, kitchen, mill and compost bay (Appendix B16).</summary>
public sealed partial class GameSession
{
    private CommandResult DoCraft(string recipeId, string? choice, int count)
    {
        bool claimed = Domain.Kitchen.KitchenService.CookbookClaimed(State);
        var result = CraftingService.Start(State, Content, recipeId, Chapter, choice, count);
        if (!result.Ok) return From(result);
        if (!claimed && Domain.Kitchen.KitchenService.CookbookClaimed(State)) AddEarnings(Content.Kitchen.CookbookReward);

        if (Content.Recipe(recipeId).Place == Domain.Kitchen.KitchenService.Place) Raise(new Cooked(recipeId, count));
        Raise(new CoinsChanged(State.Wallet.Coins));
        RequestAutosave("craft");
        return From(result);
    }

    private CommandResult DoFeedBay()
    {
        var result = CraftingService.FeedBay(State, Content);
        if (result.Ok) RequestAutosave("compost");
        return From(result);
    }

    /// <summary>The night's job step: workshop work, the compost bay and the mill finish what is ready.</summary>
    internal void RunJobs(NightReport report)
    {
        foreach (var done in CraftingService.Night(State, Content))
        {
            var recipe = Content.Recipe(done.RecipeId);
            string where = CraftingService.PlaceWords(recipe.Place);
            report.ExtraRows.Add(new MorningRow(recipe.Place == "mill" ? "ui/icons/basket" : "ui/icons/storage", $"{where}: {done.Text}", recipe.Place == "bay" ? "farm" : recipe.Place));
        }
    }

    /// <summary>One place's recipes with what they need, what you have, and why one can't start yet.</summary>
    public WorkshopSnapshot BuildWorkshop(string place)
    {
        var rows = new List<RecipeRow>();
        foreach (var r in CraftingService.For(Content, place))
        {
            var needs = CraftingService.NeedsFor(State, Content, r).Needs.OrderBy(p => p.Key, StringComparer.Ordinal)
                .Select(p => new MaterialNeed(p.Key, p.Key == FishInventory.AnyFish ? "Fish (Common to Rare)" : Content.Item(p.Key).Name, p.Value,
                    CraftingService.Available(State, Content, r, p.Key))).ToList();
            string? blocker = CraftingService.Blocker(State, Content, r, Chapter);
            int nights = CraftingService.Nights(State, Content, r);
            string time = nights == 0 ? "Made now" : nights == 1 ? "Ready next morning" : $"Ready in {nights} days";
            rows.Add(new RecipeRow(r.Id, r.Name, r.Text, needs, r.Coins, nights, time, blocker, blocker is null, r.Item));
        }

        var jobs = State.Jobs.Where(j => Content.Recipe(j.Recipe).Place == place)
            .Select(j => new JobRow(j.Recipe, Content.Recipe(j.Recipe).Name, j.NightsLeft <= 1 ? "Ready tomorrow" : $"Ready in {j.NightsLeft} days")).ToList();

        int level = CraftingService.PlaceLevel(State, Content, place);
        string title = place switch { "kitchen" => "Kitchen", "mill" => "Mill", "bay" => "Compost bay", _ => "Workshop" };
        return new WorkshopSnapshot(place, title, level, rows, jobs, State.Wallet.Coins,
            State.Inventory.CountEverywhere("crop_scrap"), State.Flags.GetValueOrDefault(CraftingService.BayFlag) != 0);
    }
}
