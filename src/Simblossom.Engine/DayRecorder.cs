using Simblossom.Domain.Farming;
using Simblossom.Domain.Records;
using Simblossom.Domain.State;

namespace Simblossom.Engine;

/// <summary>P30.26: closes the day. Called in the night, just before the date moves: writes the day's record and empties the ledger.</summary>
public static class DayRecorder
{
    public static void Close(GameSession session)
    {
        var state = session.State;
        var ledger = state.Wallet.Ledger;

        int growing = 0, ready = 0, thirsty = 0, empty = 0;
        foreach (var (_, plot) in state.AllPlots())
        {
            if (plot.State != PlotState.Planted) { if (plot.State == PlotState.Empty) empty++; continue; }
            if (plot.IsReady(session.Content)) ready++;
            else
            {
                growing++;
                if (!WaterService.IsWatered(plot, session.Content)) thirsty++;
            }
        }

        state.Records.Add(new DayRecord
        {
            DayIndex = state.Date.DayIndex,
            CoinsAtEnd = state.Wallet.Coins,
            Earned = ledger.TotalEarned,
            Spent = ledger.TotalSpent,
            EarnedBySource = new Dictionary<CoinFlow, int>(ledger.EarnedBySource),
            SpentBySource = new Dictionary<CoinFlow, int>(ledger.SpentBySource),
            Harvested = new Dictionary<string, int>(ledger.HarvestedCrops, StringComparer.Ordinal),
            Sold = new Dictionary<string, int>(ledger.SoldCrops, StringComparer.Ordinal),
            Growing = growing,
            Ready = ready,
            NeedWater = thirsty,
            Empty = empty,
        });
        ledger.Clear();
    }
}
