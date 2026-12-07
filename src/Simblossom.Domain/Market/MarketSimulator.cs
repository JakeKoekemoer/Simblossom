using Simblossom.Domain.Calendar;
using Simblossom.Domain.Content;
using Simblossom.Domain.Economy;
using Simblossom.Domain.Fishing;
using Simblossom.Domain.Rng;

namespace Simblossom.Domain.Market;

/// <summary>One space on the stall: some of one item at one quality.</summary>
public readonly record struct StallStack(string ItemId, Quality Quality, int Quantity);

/// <summary>Everything a market day depends on (Appendix B10).</summary>
public sealed record MarketInput(
    IReadOnlyList<StallStack> Stacks,
    PriceSetting Price,
    DayWeather Weather,
    Weekday Day,
    int StallLevel = 1,
    int BusLevel = 1,
    int RegularHearts = 0,
    int FarmhouseLevel = 1,
    bool CafeOpen = false,
    int? CafeVisitors = null,
    int ExtraVisitors = 0,
    int VisitorPercent = 100,
    int CharmPerMille = 1000,
    IReadOnlyList<FishInstance>? Fish = null);

/// <summary>One purchase, in the order it happened: the market scene plays these back.</summary>
public readonly record struct MarketSale(int Visitor, string ItemId, Quality Quality, int Price);

/// <summary>What happened to one space of the stall.</summary>
public sealed record MarketLine(string ItemId, Quality Quality, int Offered, int Sold, int Coins)
{
    public int Unsold => Offered - Sold;
}

public sealed record MarketOutcome(
    MarketCategory Preference,
    int Visitors,
    IReadOnlyList<MarketLine> Lines,
    IReadOnlyList<MarketSale> Sales,
    int Takings,
    string? BestSellerItemId);

/// <summary>
/// The market day (Appendix B10). The whole result is worked out first, from the "market" stream; the scene the
/// player watches only plays it back and can never change it.
/// </summary>
public static class MarketSimulator
{
    public static int StallSpaces(int stallLevel, GameContent content)
    {
        var spaces = content.Market.StallSpaces;
        return spaces[Math.Clamp(stallLevel, 1, spaces.Count) - 1];
    }

    /// <summary>Step 1: what the crowd wants today.</summary>
    public static MarketCategory RollPreference(Pcg32 marketRng, MarketRules rules) => RollPreference(marketRng, rules, AllCategories);

    /// <summary>The five kinds of goods a crowd can want, in the order the weights are read.</summary>
    public static readonly IReadOnlySet<MarketCategory> AllCategories = new HashSet<MarketCategory>(CategoryOrder);

    private static MarketCategory[] CategoryOrder => [MarketCategory.Vegetables, MarketCategory.Fruit, MarketCategory.Flowers, MarketCategory.Preserves, MarketCategory.Fish];

    /// <summary>
    /// Step 1 (P22.3): what the crowd wants today, among the kinds the player can sell (<see cref="MarketAvailability"/>).
    /// Weighted by market.json preferenceWeights (SB-11: Fish became the fifth category). Always exactly one draw.
    /// </summary>
    public static MarketCategory RollPreference(Pcg32 marketRng, MarketRules rules, IReadOnlySet<MarketCategory> available)
    {
        var order = CategoryOrder.Where(available.Contains).ToList();
        int total = order.Sum(c => Math.Max(0, rules.PreferenceWeights.GetValueOrDefault(c)));
        int roll = marketRng.NextInt(Math.Max(1, total));
        foreach (var category in order)
        {
            roll -= Math.Max(0, rules.PreferenceWeights.GetValueOrDefault(category));
            if (roll < 0) return category;
        }
        return MarketCategory.Vegetables;
    }

    /// <summary>Step 2: how many visitors come. Percentages are applied together and rounded once, at the end.</summary>
    public static int Visitors(MarketInput input, GameContent content)
    {
        var m = content.Market;
        int count = m.BaseVisitors + input.ExtraVisitors;

        // Bus stop levels add up: Lv2 Saturdays, Lv3 both days, Lv4 Sundays, Lv5 both days.
        bool saturday = input.Day == Weekday.Saturday, sunday = input.Day == Weekday.Sunday;
        if (input.BusLevel >= 2 && saturday) count += m.BusLevel2Saturday;
        if (input.BusLevel >= 3) count += m.BusLevel3BothDays;
        if (input.BusLevel >= 4 && sunday) count += m.BusLevel4Sunday;
        if (input.BusLevel >= 5) count += m.BusLevel5BothDays;

        if (input.StallLevel >= 2) count += m.LingerBonus;
        count += m.RegularPerHeart * Math.Clamp(input.RegularHearts, 0, 5);
        if (saturday && input.FarmhouseLevel >= m.GuestsFarmhouseLevel) count += m.GuestsBonus;
        if (input.CafeOpen) count += input.CafeVisitors ?? m.CafeBonus;

        long percent = 100;
        long scale = 1;
        void Times(int p)
        {
            percent *= p;
            scale *= 100;
        }

        if (input.Weather.Kind == WeatherKind.Rain && input.StallLevel < m.RainProofStallLevel) Times(m.RainPercent);
        else if (input.Weather.Kind == WeatherKind.Sunny) Times(m.SunnyPercent);
        int kinds = input.Stacks.Where(s => s.Quantity > 0).Select(s => s.ItemId).Distinct().Count() + (input.Fish ?? []).Select(f => f.SpeciesId).Distinct().Count();
        if (kinds >= m.VarietyItems) Times(m.VarietyPercent);
        Times(input.VisitorPercent);

        return Math.Max(0, PricingService.RoundDivide(count * percent, 100 * scale));
    }

    /// <summary>
    /// The market day. <paramref name="preference"/> is the crowd's wish already fixed for the day (P22.3: the game rolls
    /// it in the night, from what the player can sell); without one it is rolled here from all five kinds.
    /// </summary>
    public static MarketOutcome Run(MarketInput input, GameContent content, Pcg32 marketRng, MarketCategory? preference = null)
    {
        var m = content.Market;
        preference ??= RollPreference(marketRng, m);
        int visitors = Visitors(input, content);

        // The stall holds stacks of goods, then one entry for each fish (a fish takes one space).
        var fish = input.Fish ?? [];
        int stackCount = input.Stacks.Count;
        int[] left = input.Stacks.Select(s => Math.Max(0, s.Quantity)).Concat(fish.Select(_ => 1)).ToArray();
        int[] sold = new int[left.Length];
        int[] coins = new int[left.Length];
        var sales = new List<MarketSale>();

        int priceFactor = input.Price switch { PriceSetting.Low => m.LowPriceFactor, PriceSetting.High => m.HighPriceFactor, _ => m.FairPriceFactor };
        int chancePerMille = Math.Clamp(m.PurchaseChancePerMille * priceFactor / 100, 0, 1000);
        int[] weights = new int[left.Length];

        for (int visitor = 0; visitor < visitors; visitor++)
        {
            for (int attempt = 0; attempt < m.AttemptsPerVisitor; attempt++)
            {
                // Step 3: pick a stack by appeal (preferred category counts half as much again).
                int total = 0;
                for (int i = 0; i < left.Length; i++)
                {
                    var category = i < stackCount ? content.Item(input.Stacks[i].ItemId).Category : MarketCategory.Fish;
                    weights[i] = left[i] <= 0 ? 0 : 100 + (category == preference ? m.PreferredBonus : 0);
                    total += weights[i];
                }
                if (total == 0) break; // sold out

                int roll = marketRng.NextInt(total), picked = 0;
                for (int i = 0; i < left.Length; i++)
                {
                    if (roll < weights[i])
                    {
                        picked = i;
                        break;
                    }
                    roll -= weights[i];
                }

                if (!marketRng.ChancePerMille(chancePerMille)) continue;

                if (picked >= stackCount)
                {
                    // A fish: the larger fish of a species goes first (as Exceptional goes first for produce).
                    string species = fish[picked - stackCount].SpeciesId;
                    for (int i = stackCount; i < left.Length; i++)
                        if (left[i] > 0 && fish[i - stackCount].SpeciesId == species && fish[i - stackCount].LengthCm > fish[picked - stackCount].LengthCm) picked = i;

                    var one = fish[picked - stackCount];
                    var def = content.Fish.Find(one.SpeciesId)!;
                    int fishPrice = FishInventory.MarketPrice(def, one.LengthCm, input.Price, content, input.CharmPerMille);
                    left[picked]--;
                    sold[picked]++;
                    coins[picked] += fishPrice;
                    sales.Add(new MarketSale(visitor, FishId(one.SpeciesId), Quality.Standard, fishPrice));
                    continue;
                }

                // The best quality of that item goes first: Exceptional before Fresh before Standard.
                string itemId = input.Stacks[picked].ItemId;
                for (int i = 0; i < stackCount; i++)
                {
                    if (left[i] > 0 && input.Stacks[i].ItemId == itemId && input.Stacks[i].Quality > input.Stacks[picked].Quality) picked = i;
                }

                // Step 4: the price paid.
                int price = PricingService.Market(content.Item(itemId), input.Stacks[picked].Quality, input.Price, content, input.CharmPerMille);
                left[picked]--;
                sold[picked]++;
                coins[picked] += price;
                sales.Add(new MarketSale(visitor, itemId, input.Stacks[picked].Quality, price));
            }
        }

        var lines = new List<MarketLine>(left.Length);
        for (int i = 0; i < stackCount; i++)
            lines.Add(new MarketLine(input.Stacks[i].ItemId, input.Stacks[i].Quality, Math.Max(0, input.Stacks[i].Quantity), sold[i], coins[i]));
        // The fish lines follow the stacks, one per fish in the order they were put out.
        for (int i = 0; i < fish.Count; i++)
            lines.Add(new MarketLine(FishId(fish[i].SpeciesId), Quality.Standard, 1, sold[stackCount + i], coins[stackCount + i]));

        string? best = lines.Where(l => l.Sold > 0)
            .GroupBy(l => l.ItemId)
            .OrderByDescending(g => g.Sum(l => l.Coins)).ThenBy(g => g.Key, StringComparer.Ordinal)
            .Select(g => g.Key)
            .FirstOrDefault();

        return new MarketOutcome(preference.Value, visitors, lines, sales, coins.Sum(), best);
    }

    /// <summary>The id a fish goes by in market lines and sales: "fish:perch".</summary>
    public static string FishId(string speciesId) => "fish:" + speciesId;

    public static bool IsFishId(string id) => id.StartsWith("fish:", StringComparison.Ordinal);

    /// <summary>"Crowd wants fruit today".</summary>
    public static string PreferenceWords(MarketCategory preference) => $"Crowd wants {preference.ToString().ToLowerInvariant()} today";

    /// <summary>The note under Low / Fair / High (the design's wording for Fair).</summary>
    public static string PriceNote(PriceSetting setting) => setting switch
    {
        PriceSetting.Low => "Low prices: nearly everything sells, for a little less.",
        PriceSetting.High => "High prices: more per item, but some will go back to the shed.",
        _ => "Fair prices: most things sell by early afternoon.",
    };

    /// <summary>One line of feedback for the results screen.</summary>
    public static string Feedback(MarketOutcome outcome)
    {
        int offered = outcome.Lines.Sum(l => l.Offered), sold = outcome.Lines.Sum(l => l.Sold);
        if (offered == 0) return "The stall stood empty today.";
        if (sold == offered) return "Sold out! You could bring more next time, or ask a little more.";
        if (sold * 2 < offered) return "A slow day. Lower prices or the crowd's favourite would help.";
        bool topQualityFirst = outcome.Lines.Any(l => l.Quality == Quality.Exceptional && l.Sold > 0);
        return topQualityFirst ? "Exceptional quality sold first." : "A steady day at the stall.";
    }
}
