using Simblossom.Domain.Calendar;
using Simblossom.Domain.Content;
using Simblossom.Domain.Economy;
using Simblossom.Domain.Inventory;
using Simblossom.Domain.Rng;
using Simblossom.Domain.State;
using Simblossom.Domain.Story;
using Simblossom.Domain.Tips;

namespace Simblossom.Domain.Tests.Tips;

/// <summary>What the walkthrough hands the player as a step is entered: goods, coins, a rod, a worn-out farmer.</summary>
public class TutorialGrantsTests
{
    private static readonly GameContent Content = TestContent.Real;

    private static GameState NewState() => new()
    {
        Seed = 1,
        Rng = RngStreams.FromSeed(1),
        Forecast = Forecast.Create(GameDate.Start, Content.Weather, Pcg32.Seeded(1, 1)),
        Player = new PlayerState { Stamina = new Domain.Player.Stamina(100, 100) },
        Inventory = new PlayerInventory(40, 500),
        Wallet = new Wallet(0),
    };

    private static TutorialStepDef Step(string id, params EffectDef[] grants) =>
        new(id, $"Title {id}", $"Text for {id}.", "next", Grants: grants.Length == 0 ? null : grants);

    [Fact]
    public void EnteringAStep_GivesItsGrants_AndNothingElse()
    {
        var s = NewState();
        var steps = new[]
        {
            Step("a"),
            Step("b", new EffectDef("item", Item: "timber", Amount: 6), new EffectDef("coins", Amount: 20)),
            Step("c", new EffectDef("item", Item: "stone", Amount: 2)),
        };

        string? note = TutorialGrants.Apply(s, Content, steps, 1, 2);

        Assert.Equal(6, s.Inventory.CountEverywhere("timber"));
        Assert.Equal(20, s.Wallet.Coins);
        Assert.Equal(0, s.Inventory.CountEverywhere("stone"));
        Assert.Equal("+6 timber · +20 coins", note);
    }

    [Fact]
    public void GettingAhead_GivesTheGrantsOfEveryStepPassed()
    {
        var s = NewState();
        var steps = new[]
        {
            Step("a", new EffectDef("coins", Amount: 5)),
            Step("b", new EffectDef("coins", Amount: 7)),
            Step("c", new EffectDef("coins", Amount: 11)),
        };

        TutorialGrants.Apply(s, Content, steps, 0, 3);

        Assert.Equal(23, s.Wallet.Coins);
    }

    [Fact]
    public void AStepNeverGivesItsGrantsTwice()
    {
        var s = NewState();
        var steps = new[] { Step("a", new EffectDef("coins", Amount: 5)) };

        TutorialGrants.Apply(s, Content, steps, 0, 1);
        Assert.Null(TutorialGrants.Apply(s, Content, steps, 0, 1));

        Assert.Equal(5, s.Wallet.Coins);
        Assert.Equal(1, s.Flags[TutorialGrants.GrantedFlag("a")]);
    }

    [Fact]
    public void ProduceAndSeedsAndARodAreGiven()
    {
        var s = NewState();
        var steps = new[]
        {
            Step("a", new EffectDef("item", Item: "lettuce", Amount: 8), new EffectDef("seeds", Item: "carrot", Amount: 3), new EffectDef("tool", Name: "rod", Value: 1)),
        };

        TutorialGrants.Apply(s, Content, steps, 0, 1);

        Assert.Equal(8, s.Inventory.CountEverywhere("lettuce"));
        Assert.Equal(3, s.Inventory.SeedCount("carrot"));
        Assert.Equal(1, s.Tools.RodLevel);
    }

    [Fact]
    public void ADecorationCanBeGiven()
    {
        var s = NewState();
        TutorialGrants.Apply(s, Content, [Step("a", new EffectDef("item", Item: "bird_bath", Amount: 1))], 0, 1);

        Assert.Equal(1, s.Inventory.CountEverywhere("bird_bath"));
    }

    [Theory]
    [InlineData(10, 10)]
    [InlineData(500, 100)] // never above the bar
    [InlineData(-5, 0)]
    public void StaminaIsSetNotAdded(int amount, int expected)
    {
        var s = NewState();
        TutorialGrants.Apply(s, Content, [Step("a", new EffectDef("stamina", Amount: amount))], 0, 1);

        Assert.Equal(expected, s.Player.Stamina.Current);
        Assert.Equal(100, s.Player.Stamina.Max);
    }

    [Fact]
    public void ARangeOutsideTheStepsIsHarmless()
    {
        var s = NewState();
        Assert.Null(TutorialGrants.Apply(s, Content, [Step("a", new EffectDef("coins", Amount: 5))], 3, 9));
        Assert.Equal(0, s.Wallet.Coins);
    }

    // ---- the validator ----

    private static IReadOnlyList<string> Check(params TutorialStepDef[] steps) => TutorialValidator.Validate(new TutorialDef(steps, []), [], Content);

    [Fact]
    public void Validator_AcceptsGoodGrantsAndKnownScreens()
    {
        Assert.Empty(Check(new TutorialStepDef("a", "A", "Text.", "next", Screen: "plotdetails",
            Grants: [new EffectDef("item", Item: "timber", Amount: 1), new EffectDef("stamina", Amount: 10)])));
    }

    [Fact]
    public void Validator_RejectsUnknownScreensGrantTypesAndIds()
    {
        Assert.Contains(Check(new TutorialStepDef("a", "A", "Text.", "next", Screen: "nowhere")), p => p.Contains("nowhere"));
        Assert.Contains(Check(new TutorialStepDef("a", "A", "Text.", "next", Grants: [new EffectDef("hen")])), p => p.Contains("hen"));
        Assert.Contains(Check(new TutorialStepDef("a", "A", "Text.", "next", Grants: [new EffectDef("item", Item: "nope", Amount: 1)])), p => p.Contains("nope"));
        Assert.Contains(Check(new TutorialStepDef("a", "A", "Text.", "next", Grants: [new EffectDef("seeds", Item: "nope", Amount: 1)])), p => p.Contains("nope"));
        Assert.Contains(Check(new TutorialStepDef("a", "A", "Text.", "next", Grants: [new EffectDef("coins", Amount: 0)])), p => p.Contains("amount"));
    }

    [Fact]
    public void AStepMayBelongToSeveralScreens_AndMayUseTheWorldCameraAndTheRightHandPositions()
    {
        var step = new TutorialStepDef("a", "A", "Text.", "screen.farm", Screen: "counter, store ,map", Camera: "world:decor-empty", Position: "right");

        Assert.Equal(["counter", "store", "map"], step.Screens);
        Assert.Empty(Check(step));
        Assert.Empty(Check(step with { Position = "bottomright", Camera = "world:pond" }));
        Assert.Contains(Check(step with { Screen = "counter,nowhere" }), p => p.Contains("nowhere"));
    }

    [Fact]
    public void AStepMayAskToStartMinimised()
    {
        var step = new TutorialStepDef("a", "A", "Text.", "next", Minimise: true);

        Assert.True(step.Minimise);
        Assert.False(new TutorialStepDef("b", "B", "Text.", "next").Minimise);
        Assert.Empty(Check(step));
    }

    [Theory]
    [InlineData("counter.tab.buy")]
    [InlineData("counter.added")]
    [InlineData("upgrades.picked.bench")]
    [InlineData("bite")]
    [InlineData("panel.marketresults")]
    public void TheShopUpgradeFishingAndMarketSignals_AreKnown(string signal)
    {
        Assert.Contains(signal, TutorialService.Signals);
    }

    [Theory]
    [InlineData("panel.plotdetails")]
    [InlineData("arrived.decor")]
    [InlineData("decor.placed")]
    [InlineData("sat")]
    [InlineData("rested")]
    [InlineData("stood")]
    [InlineData("panel.map")]
    [InlineData("panel.store")]
    [InlineData("panel.counter")]
    [InlineData("sold")]
    [InlineData("bought")]
    [InlineData("screen.farm")]
    [InlineData("panel.upgrades")]
    [InlineData("upgrade.booked")]
    [InlineData("arrived.pond")]
    [InlineData("cast")]
    [InlineData("caught")]
    [InlineData("fish.kept")]
    [InlineData("panel.marketstall")]
    [InlineData("stall.fish")]
    [InlineData("market.opened")]
    public void TheNewSignalsAreKnown(string signal)
    {
        Assert.Contains(signal, TutorialService.Signals);
    }
}
