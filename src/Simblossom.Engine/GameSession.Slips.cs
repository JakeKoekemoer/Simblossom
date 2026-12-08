using Simblossom.Contracts;
using Simblossom.Domain.Rng;
using Simblossom.Domain.Story;

namespace Simblossom.Engine;

/// <summary>Order slips (Appendix B19): the box, the crates and the cart.</summary>
public sealed partial class GameSession
{
    private void ArriveSlips(StoryUpdate update) => SlipService.QueueStorySlips(State, Content, update);

    /// <summary>Night step 7, after the story has looked at the day: new slips land in the order box.</summary>
    internal void RunSlipsNight(NightReport report)
    {
        foreach (var slip in SlipService.Night(State, Content, StoryService.Chapter(State), State.Rng.Get(RngStreams.Orders)))
            report.ExtraRows.Add(new MorningRow("props/order_box", $"Order slip #{slip.Id} was in the box.", "journal:slips"));
    }

    private CommandResult DoPackCrate(int slipId, string address) => From(SlipService.TogglePack(State, Content, slipId, address));

    private CommandResult DoSetOffCart(int slipId)
    {
        var result = SlipService.Deliver(State, Content, slipId, out var delivery);
        if (!result.Ok) return From(result);

        AddEarnings(delivery.Coins);
        Raise(new SlipDelivered(slipId, delivery.Coins, delivery.Clue));
        Raise(new CoinsChanged(State.Wallet.Coins));
        RequestAutosave("delivery");
        string who = string.Join(", ", delivery.Residents);
        return new CommandResult(true, Note: $"Delivered to {who}. +{delivery.Coins} coins.");
    }

    public SlipsSnapshot BuildSlips()
    {
        var rows = new List<SlipRow>();
        foreach (var slip in SlipService.Waiting(State))
        {
            var addresses = new List<SlipAddressRow>();
            foreach (string address in slip.Addresses)
            {
                var resident = Content.Residents.GetValueOrDefault(address);
                var lines = slip.Lines.Where(l => l.Address == address)
                    .Select(l => new SlipLineRow(l.Item, Content.Item(l.Item).Name, l.Quantity, State.Inventory.CountEverywhere(l.Item), address)).ToList();
                addresses.Add(new SlipAddressRow(address, resident?.Name ?? (address == SlipService.Distributor ? "The distributor" : address), resident?.Portrait ?? "ui/icons/delivery", SlipService.IsPacked(State, slip.Id, address), lines));
            }
            int packed = addresses.Count(a => a.Packed);
            rows.Add(new SlipRow(slip.Id, $"Order slip #{slip.Id}", slip.Recurring, addresses, slip.Note, slip.Clue, slip.RewardCoins,
                packed, packed == addresses.Count, SlipService.NoDeadline, SlipService.ByWagon(State), SlipService.CanSend(State, Content, slip)));
        }
        return new SlipsSnapshot(rows, SlipService.DeliveredCount(State));
    }
}
