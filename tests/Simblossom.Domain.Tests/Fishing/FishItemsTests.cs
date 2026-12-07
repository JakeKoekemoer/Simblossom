using Simblossom.Domain.Calendar;
using Simblossom.Domain.Content;
using Simblossom.Domain.Construction;
using Simblossom.Domain.Economy;
using Simblossom.Domain.Fishing;
using Simblossom.Domain.Inventory;
using Simblossom.Domain.Market;
using Simblossom.Domain.Rng;
using Simblossom.Domain.State;

namespace Simblossom.Domain.Tests.Fishing;

/// <summary>SB-11: fish as items: prices, the satchel and shed, selling, the stall and the Smoked fish recipe.</summary>
public class FishItemsTests
{
    private static readonly GameContent Content = TestContent.Real;
    private static FishDefinition Perch => Content.Fish.Find("perch")!;

    private static FishInstance Fish(string id = "perch", int cm = 25, int pattern = 0) =>
        new(id, cm, new FishColour(100, 40, 40), pattern, 0);

    private static PlayerInventory Inventory(int satchel = 40, int shed = 60) => new(satchel, shed);

    // ---- price ----

    [Fact]
    public void TheLengthFactor_IsZeroPointEightAtTheShortestAndOnePointFourAtTheLongest()
    {
        // Store price 16 for a perch: 0.8 -> 12.8 -> 13, 1.4 -> 22.4 -> 22.
        Assert.Equal(13, FishInventory.StorePrice(Perch, Perch.MinCm));
        Assert.Equal(22, FishInventory.StorePrice(Perch, Perch.MaxCm));
        Assert.Equal(13, FishInventory.StorePrice(Perch, Perch.MinCm - 5)); // clamped
        Assert.Equal(800L * (Perch.MaxCm - Perch.MinCm), FishInventory.LengthNumerator(Perch, Perch.MinCm));
        Assert.Equal(1400L * (Perch.MaxCm - Perch.MinCm), FishInventory.LengthNumerator(Perch, Perch.MaxCm));
    }

    [Fact]
    public void TheRoundingExample_19Times1Point13_Is21()
    {
        // Perch market base 19; 26 cm in 15..35 is 0.55 of the way, so the factor is 1.13: 21.47 rounds to 21.
        Assert.Equal(21, FishInventory.MarketPrice(Perch, 26, PriceSetting.Fair, Content));
    }

    [Fact]
    public void TheCharmMultiplier_IsAppliedOnce_AtTheEnd()
    {
        // 16 x 1.13 = 18.08; with charm 0.92 the single rounding gives 16.63, so 17 (rounding the 18 first would give 17 too, but 0.92 x 18.08 is the one rule).
        Assert.Equal(17, FishInventory.StorePrice(Perch, 26, 920));
        Assert.Equal(18, FishInventory.StorePrice(Perch, 26, 1000));
    }

    [Fact]
    public void TheMarketPrice_FollowsThePriceSetting()
    {
        int low = FishInventory.MarketPrice(Perch, 26, PriceSetting.Low, Content);
        int fair = FishInventory.MarketPrice(Perch, 26, PriceSetting.Fair, Content);
        int high = FishInventory.MarketPrice(Perch, 26, PriceSetting.High, Content);
        Assert.True(low < fair && fair < high);
    }

    [Fact]
    public void TheLegendary_FetchesAboutEightHundredToTwelveHundred()
    {
        var carp = Content.Fish.Find("blossom")!;
        Assert.InRange(FishInventory.StorePrice(carp, carp.MinCm), 640, 640);
        Assert.InRange(FishInventory.StorePrice(carp, carp.MaxCm), 1120, 1120);
    }

    [Fact]
    public void AFishInWords_SaysSpeciesLengthAndPrice() =>
        Assert.Equal("Perch · 31 cm · 19 coins", FishInventory.Words(Perch, 31, 19));

    // ---- the satchel and the shed ----

    [Fact]
    public void Fish_DoNotStack_EachTakesOneSpace()
    {
        var inv = Inventory();
        FishInventory.Keep(inv, Fish());
        FishInventory.Keep(inv, Fish());
        FishInventory.Keep(inv, Fish("roach", 12));
        Assert.Equal(3, inv.Satchel.Used);
        Assert.Equal(37, inv.Satchel.Free);
        Assert.Equal(3, inv.Fish.Count);
    }

    [Fact]
    public void AFullSatchel_ReleasesTheCatch_AndNothingElseIsLost()
    {
        var inv = Inventory(satchel: 2);
        InventoryService.Add(inv, "lettuce", Quality.Standard, 1);
        Assert.NotNull(FishInventory.Keep(inv, Fish()));
        Assert.Null(FishInventory.Keep(inv, Fish("roach")));
        Assert.Single(inv.Fish);
        Assert.Equal(1, inv.Satchel.Count("lettuce"));
    }

    [Fact]
    public void Fish_MoveBetweenTheSatchelAndTheShed_AndTheSpacesFollow()
    {
        var inv = Inventory();
        var item = FishInventory.Keep(inv, Fish())!;
        Assert.True(FishInventory.Move(inv, item).Ok);
        Assert.Equal((0, 1), (inv.Satchel.Used, inv.Storage.Used));
        Assert.True(FishInventory.Move(inv, item).Ok);
        Assert.Equal((1, 0), (inv.Satchel.Used, inv.Storage.Used));
    }

    [Fact]
    public void MovingToAFullShed_IsRefusedWithTheReason()
    {
        var inv = Inventory(shed: 0);
        var item = FishInventory.Keep(inv, Fish())!;
        var result = FishInventory.Move(inv, item);
        Assert.False(result.Ok);
        Assert.Equal(InventoryService.ShedFull, result.Reason);
    }

    [Fact]
    public void StoreAllProduce_TakesTheFishToo()
    {
        var inv = Inventory();
        InventoryService.Add(inv, "lettuce", Quality.Standard, 3);
        FishInventory.Keep(inv, Fish());
        FishInventory.Keep(inv, Fish("roach"));

        var (moved, left) = InventoryService.StoreAllProduce(inv, Content);

        Assert.Equal((5, 0), (moved, left));
        Assert.All(inv.Fish, f => Assert.Equal(FishPlace.Storage, f.Place));
        Assert.Equal(0, inv.Satchel.Used);
    }

    // ---- selling at the store ----

    [Fact]
    public void TheStore_PaysForAFish_OnWeekdaysOnly()
    {
        var wallet = new Wallet(0);
        var inv = Inventory();
        var item = FishInventory.Keep(inv, Fish("perch", 26))!;
        var sunday = GameDate.Start; // seasons start on a Sunday
        var monday = GameDate.Start.AddDays(1);

        var refused = TransactionService.SellFish(wallet, inv, item, sunday, Content);
        Assert.False(refused.Result.Ok);
        Assert.Equal(TransactionService.WeekendSelling, refused.Result.Reason);

        var sold = TransactionService.SellFish(wallet, inv, item, monday, Content);
        Assert.True(sold.Result.Ok);
        Assert.Equal(18, sold.Coins);
        Assert.Equal(18, wallet.Coins);
        Assert.Empty(inv.Fish);
        Assert.Equal(0, inv.Satchel.Used);
    }

    [Fact]
    public void AFishInTheShed_MustComeOutBeforeItIsSold()
    {
        var inv = Inventory();
        var item = FishInventory.Keep(inv, Fish())!;
        FishInventory.Move(inv, item);
        var result = TransactionService.SellFish(new Wallet(0), inv, item, GameDate.Start.AddDays(1), Content);
        Assert.False(result.Result.Ok);
    }

    // ---- the market ----

    [Fact]
    public void ThePreferenceWeights_AreThoseOfTheTicket_AndAddUpToAHundred()
    {
        var w = Content.Market.PreferenceWeights;
        Assert.Equal((30, 25, 15, 15, 15), (w[MarketCategory.Vegetables], w[MarketCategory.Fruit], w[MarketCategory.Flowers], w[MarketCategory.Preserves], w[MarketCategory.Fish]));
        Assert.Equal(100, w.Values.Sum());
    }

    [Fact]
    public void ThePreference_FollowsTheWeights_Roughly()
    {
        var counts = new Dictionary<MarketCategory, int>();
        for (ulong seed = 0; seed < 5000; seed++)
        {
            var c = MarketSimulator.RollPreference(Pcg32.Seeded(seed, 1), Content.Market);
            counts[c] = counts.GetValueOrDefault(c) + 1;
        }
        Assert.InRange(counts[MarketCategory.Vegetables], 1350, 1650);
        Assert.InRange(counts[MarketCategory.Fish], 600, 900);
    }

    private static MarketInput FishInput(IReadOnlyList<FishInstance> fish, PriceSetting price = PriceSetting.Low) =>
        new([], price, new DayWeather(WeatherKind.Sunny, false), Weekday.Saturday, BusLevel: 5, Fish: fish);

    [Fact]
    public void AFishOnTheStall_CanSell_AtItsMarketPrice_AndIsOneLine()
    {
        var fish = new[] { Fish("perch", 26) };
        MarketOutcome? sold = null;
        for (ulong seed = 0; seed < 40 && sold is null; seed++)
        {
            var outcome = MarketSimulator.Run(FishInput(fish), Content, Pcg32.Seeded(seed, 2));
            if (outcome.Lines[0].Sold == 1) sold = outcome;
        }
        Assert.NotNull(sold);
        Assert.Single(sold!.Lines);
        Assert.Equal("fish:perch", sold.Lines[0].ItemId);
        Assert.Equal(1, sold.Lines[0].Offered);
        Assert.Equal(FishInventory.MarketPrice(Perch, 26, PriceSetting.Low, Content), sold.Takings);
    }

    [Fact]
    public void TheLargerFishOfASpecies_SellsFirst()
    {
        var fish = new[] { Fish("perch", 16), Fish("perch", 34), Fish("perch", 25) };
        for (ulong seed = 0; seed < 40; seed++)
        {
            var outcome = MarketSimulator.Run(FishInput(fish), Content, Pcg32.Seeded(seed, 2));
            var prices = outcome.Sales.Select(s => s.Price).ToList();
            Assert.Equal(prices.OrderByDescending(p => p).ToList(), prices);
            // If only some sold, the biggest ones went and the smallest stayed.
            if (outcome.Lines[0].Sold == 1 && outcome.Lines[1].Sold == 0) Assert.Fail("the small fish sold before the large one");
        }
    }

    [Fact]
    public void FishAreDrawnToAFishCrowd()
    {
        var fish = Enumerable.Range(0, 3).Select(_ => Fish("perch", 25)).ToList();
        var stack = new[] { new StallStack("lettuce", Quality.Standard, 3) };
        int fishWhenWanted = 0, fishWhenNot = 0, wanted = 0, other = 0;
        for (ulong seed = 0; seed < 4000; seed++)
        {
            var input = FishInput(fish, PriceSetting.Fair) with { Stacks = stack, VisitorPercent = 12 };
            var outcome = MarketSimulator.Run(input, Content, Pcg32.Seeded(seed, 2));
            int fishSold = outcome.Lines.Where(l => MarketSimulator.IsFishId(l.ItemId)).Sum(l => l.Sold);
            if (outcome.Preference == MarketCategory.Fish) { fishWhenWanted += fishSold; wanted++; }
            else { fishWhenNot += fishSold; other++; }
        }
        Assert.True(wanted > 200 && other > 200);
        Assert.True(fishWhenWanted / (double)wanted > fishWhenNot / (double)other);
    }

    // ---- the Smoked fish recipe ----

    private static GameState State(params FishInstance[] fish)
    {
        var state = new GameState
        {
            Seed = 1,
            Rng = RngStreams.FromSeed(1),
            Forecast = Forecast.Create(GameDate.Start, Content.Weather, Pcg32.Seeded(1, 1)),
            Player = new PlayerState { Stamina = new Domain.Player.Stamina(100, 100) },
            Inventory = new PlayerInventory(40, 5000),
            Wallet = new Wallet(0),
        };
        foreach (string b in Buildings.All) state.BuildingLevels[b] = 1;
        state.BuildingLevels[Buildings.Farmhouse] = 4;
        state.BuildingLevels[Buildings.Kitchen] = 4;   // the smokehouse (0.2.0, B24)
        foreach (var f in fish) FishInventory.Keep(state.Inventory, f);
        return state;
    }

    [Fact]
    public void Smoking_TakesTwoOfTheCheapestEligibleFish_AndMakesOneSmokedFish()
    {
        var state = State(Fish("pike", 90), Fish("minnow", 6), Fish("roach", 15), Fish("minnow", 5));

        var result = CraftingService.Start(state, Content, "smoked_fish", 1);

        Assert.True(result.Ok, result.Reason);
        Assert.Equal(1, state.Inventory.CountEverywhere("smoked_fish"));
        Assert.Equal(2, state.Inventory.Fish.Count);
        Assert.Contains(state.Inventory.Fish, f => f.Fish.SpeciesId == "pike"); // the dear ones are kept
        Assert.DoesNotContain(state.Inventory.Fish, f => f.Fish.SpeciesId == "minnow");
    }

    [Fact]
    public void VeryRareAndLegendaryFish_AreTooFineToSmoke()
    {
        var state = State(Fish("mirror", 60), Fish("blossom", 60), Fish("mirror", 50));
        var blocker = CraftingService.Blocker(state, Content, Content.Recipe("smoked_fish"), 1);
        Assert.Equal("Too fine to smoke", blocker);
        Assert.False(CraftingService.Start(state, Content, "smoked_fish", 1).Ok);
        Assert.Equal(3, state.Inventory.Fish.Count);
    }

    [Fact]
    public void WithTooFewFish_TheRecipeSaysHowManyMore()
    {
        var state = State(Fish("minnow", 6));
        Assert.Equal("You need 1 more fish.", CraftingService.Blocker(state, Content, Content.Recipe("smoked_fish"), 1));
    }

    [Fact]
    public void SmokedFish_IsAPreserve_ThatSellsFor60AtTheStoreAnd72AtTheMarket()
    {
        var item = Content.Item("smoked_fish");
        Assert.Equal((60, 72, MarketCategory.Preserves), (item.Wholesale, item.Market, item.Category));
    }
}
