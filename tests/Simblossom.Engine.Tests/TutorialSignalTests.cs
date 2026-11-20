using Simblossom.Contracts;
using Simblossom.Domain.Calendar;
using Simblossom.Domain.Content;
using Simblossom.Domain.Inventory;
using Simblossom.Domain.State;
using Simblossom.Domain.Story;
using Simblossom.Domain.Tips;
using Simblossom.Engine.Tests.Movement;

namespace Simblossom.Engine.Tests;

/// <summary>
/// The lessons that come after the field: events raised by the game itself count as doing each one. Every test plays a tiny walkthrough
/// (the steps wait for the named signals, then an "end" step) on a farm with a world, and does the real thing.
/// </summary>
public class TutorialSignalTests
{
    private sealed class Rig
    {
        public Rig(params string[] waits) : this(waits.Select(w => new TutorialStepDef(w, $"T {w}", $"Do {w}.", w)).ToArray()) { }

        public Rig(params TutorialStepDef[] steps)
        {
            var all = steps.Append(new TutorialStepDef("end", "End", "That is all.", "next")).ToArray();
            Content = Farm.Content with { Tutorial = new TutorialDef(all, []) };
            State = NewGame.Create(Content, new NewGameOptions(2026, Pace: Pace.Relaxed));
            State.BuildingLevels[Buildings.Bench] = 3;
            Session = new GameSession(State, Content);
            Session.EventRaised += Events.Add;
            Session.AttachWorld(WalkingFarm.Layout);
            Session.PlaceFarmer(WalkingFarm.Layout.Spawn.X, WalkingFarm.Layout.Spawn.Y);
            State.Flags[TutorialService.StepFlag] = 1;
            Events.Clear();
        }

        public GameContent Content { get; }
        public GameState State { get; }
        public GameSession Session { get; }
        public List<IGameEvent> Events { get; } = [];

        public string Current => Session.TutorialStep?.Id ?? "(none)";

        public void Do(ICommand command) => Assert.True(Session.Execute(command).Ok, command.ToString());

        public void Walk()
        {
            for (float t = 0; Session.IsWalking && t < 60; t += 1 / 60f) Session.Tick(TimeSpan.FromSeconds(1 / 60.0));
        }

        public void Tick(float seconds)
        {
            for (float t = 0; t < seconds; t += 0.05f) Session.Tick(TimeSpan.FromSeconds(0.05));
        }

        public void Give(string id, int n = 1) => InventoryService.Add(State.Inventory, id, Quality.Standard, n);

        public void SitDown()
        {
            Do(new Sit());
            Walk();
        }

        public void AtThePond()
        {
            State.Tools.RodLevel = 1;
            Do(new WalkTo(new TargetId(TargetId.Pond)));
            Walk();
        }
    }

    private static string FirstOrdinaryDecorSpot => WalkingFarm.Layout.DecorSpots.First(s => s.Lot is null && !s.Wall).Id;

    [Fact]
    public void Sitting_StandingAndBeingRested_AreSignals()
    {
        var r = new Rig("sat", "rested", "stood");
        r.State.Player.Stamina.Current = 10;

        r.SitDown();
        Assert.Equal("rested", r.Current);

        r.Tick(8);
        Assert.True(r.State.Player.Stamina.IsFull);
        Assert.Equal("stood", r.Current);

        r.Do(new StandUp());
        Assert.Equal("end", r.Current);
    }

    [Fact]
    public void AFullBar_IsNotRested_WhenNobodyIsSitting()
    {
        var r = new Rig("rested");
        r.State.Player.Stamina.Current = 100;
        r.Session.Execute(new SelectTool(Tool.Hoe));
        Assert.Equal("rested", r.Current);
    }

    [Fact]
    public void WalkingToADecorSpot_AndPlacingSomething_AreSignals()
    {
        var r = new Rig("arrived.decor", "decor.placed");
        string spot = FirstOrdinaryDecorSpot;

        r.Do(new WalkTo(new TargetId(TargetId.Decor, spot)));
        r.Walk();
        Assert.Equal("decor.placed", r.Current);

        r.Give("bird_bath");
        r.Do(new PlaceDecoration(spot, "bird_bath"));
        r.Walk();
        Assert.Equal("end", r.Current);
    }

    [Fact]
    public void WalkingToThePond_Casting_Catching_AndKeeping_AreSignals()
    {
        var r = new Rig("arrived.pond", "cast", "caught", "fish.kept");

        r.AtThePond();
        Assert.Equal("cast", r.Current);

        r.Do(new CastLine());
        Assert.Equal("caught", r.Current);

        Assert.True(r.Session.DebugCatch("minnow"));
        Assert.Equal("fish.kept", r.Current);

        r.Do(new KeepCatch());
        Assert.Equal("end", r.Current);
    }

    [Fact]
    public void SellingAndBuyingAtTheStoreCounter_AreSignals()
    {
        var r = new Rig("sold", "bought");
        r.State.Date = GameDate.Start.AddDays(2); // Tuesday: the store buys
        r.Give("lettuce", 2);

        r.Do(new SellStack("lettuce", QualityLevel.Standard));
        Assert.Equal("bought", r.Current);

        r.Do(new BuyItems([new BasketEntry("carrot", true, 1)]));
        Assert.Equal("end", r.Current);
    }

    [Fact]
    public void BookingAnUpgrade_IsASignal_AndSaysWhichBuildingAndLevel()
    {
        var r = new Rig("upgrade.booked");
        r.State.Wallet.Coins = 500;
        r.State.BuildingLevels[Buildings.Bench] = 1;
        r.Give("timber", 6);

        r.Do(new UpgradeBuilding(Buildings.Bench));

        Assert.Equal("end", r.Current);
        var booked = r.Events.OfType<BuildingBooked>().Single();
        Assert.Equal((Buildings.Bench, 2), (booked.BuildingId, booked.Level));
    }

    [Fact]
    public void ARefusedUpgrade_IsNotASignal()
    {
        var r = new Rig("upgrade.booked");
        r.State.Wallet.Coins = 0;
        r.State.BuildingLevels[Buildings.Bench] = 1;

        Assert.False(r.Session.Execute(new UpgradeBuilding(Buildings.Bench)).Ok);

        Assert.Equal("upgrade.booked", r.Current);
        Assert.Empty(r.Events.OfType<BuildingBooked>());
    }

    [Fact]
    public void PuttingAFishOnTheStall_AndOpeningTheStall_AreSignals()
    {
        var r = new Rig("stall.fish", "market.opened");
        r.State.Date = GameDate.Start.AddDays(6); // Saturday
        r.AtThePond();
        r.Do(new CastLine());
        Assert.True(r.Session.DebugCatch("minnow"));
        r.Do(new KeepCatch());

        r.Do(new StallPutFish(0));
        Assert.Equal("market.opened", r.Current);
        Assert.True(r.Events.OfType<StallStocked>().Single().IsFish);

        r.Do(new OpenStall());
        Assert.Equal("end", r.Current);
    }

    [Fact]
    public void ABiteOnTheLine_IsASignal()
    {
        var r = new Rig("cast", "bite");
        r.AtThePond();
        r.Do(new CastLine());
        Assert.Equal("bite", r.Current);

        for (int i = 0; i < 1200 && r.Current == "bite"; i++) r.Session.Tick(TimeSpan.FromSeconds(0.05));

        Assert.Equal("end", r.Current);
        Assert.Contains(r.Events, e => e is BiteStarted);
    }

    // ---- where the pill takes the player ----

    [Theory]
    [InlineData("farm", "farm")]
    [InlineData("counter", "counter")]
    [InlineData("store", "store")]
    [InlineData("upgrades", "upgrades")]
    [InlineData("marketstall", "marketstall")]
    [InlineData("plotdetails", "farm")]
    [InlineData("morning,farm", "farm")]
    [InlineData("marketscene", "farm")]
    [InlineData("marketresults", "farm")]
    [InlineData("counter,store,map", "counter")]
    public void ThePill_TakesThePlayerToTheFirstScreenTheStepNames_ExceptWhereYouCannotGoDirectly(string screens, string expected)
    {
        var step = new TutorialStepInfo(1, 2, "a", "A", "Text.", "next", null, null, "top", null, screens);

        Assert.Equal(expected, step.ReturnTarget);
    }

    [Fact]
    public void AStepThatStartsMinimised_SaysSo()
    {
        var r = new Rig(new TutorialStepDef("a", "A", "Text.", "next", Minimise: true));

        Assert.True(r.Session.TutorialStep!.Minimise);
    }

    // ---- grants ----

    private static TutorialStepDef Step(string id, string wait, params EffectDef[] grants) =>
        new(id, $"T {id}", $"Do {id}.", wait, Grants: grants);

    [Fact]
    public void EnteringAStep_GivesItsGrants_AndToastsThem()
    {
        var r = new Rig(Step("a", "next"), Step("b", "next", new EffectDef("item", Item: "timber", Amount: 6), new EffectDef("coins", Amount: 20)));
        int coins = r.State.Wallet.Coins;

        r.Session.Signal(TutorialService.Next);

        Assert.Equal(6, r.State.Inventory.CountEverywhere("timber"));
        Assert.Equal(coins + 20, r.State.Wallet.Coins);
        Assert.Contains(r.Events.OfType<ToastEvent>(), t => t.Text == "+6 timber · +20 coins");
    }

    [Fact]
    public void AJumpToAStep_AlsoGives_ButNeverTwice()
    {
        var r = new Rig(Step("a", "next"), Step("b", "next", new EffectDef("coins", Amount: 20)), Step("c", "next"));
        int coins = r.State.Wallet.Coins;

        r.Session.TutorialJumpTo(3);
        Assert.Equal(coins + 20, r.State.Wallet.Coins);

        r.Session.TutorialJumpTo(2);
        Assert.Equal(coins + 20, r.State.Wallet.Coins);
    }

    [Fact]
    public void GettingAheadOverActionSteps_GivesTheGrantsOfTheStepsPassed()
    {
        var r = new Rig(Step("a", "planted"), Step("b", "watered", new EffectDef("coins", Amount: 5)), Step("c", "harvested", new EffectDef("coins", Amount: 7)));
        int coins = r.State.Wallet.Coins;

        r.Session.Signal("harvested");

        Assert.Equal(coins + 5 + 7, r.State.Wallet.Coins);
    }

    [Fact]
    public void ASetStamina_MakesTheFarmerWornOutForTheBenchLesson()
    {
        var r = new Rig(Step("a", "next"), Step("b", "next", new EffectDef("stamina", Amount: 10)));

        r.Session.Signal(TutorialService.Next);

        Assert.Equal(10, r.State.Player.Stamina.Current);
    }

    [Fact]
    public void SkippingTheWalkthrough_GivesNothing()
    {
        var r = new Rig(Step("a", "next"), Step("b", "next", new EffectDef("coins", Amount: 20)));
        int coins = r.State.Wallet.Coins;

        r.Do(new TutorialSkip());

        Assert.Equal(coins, r.State.Wallet.Coins);
    }

    [Theory]
    [InlineData("farm", "farm", true, true)]
    [InlineData("farm", "farm", false, false)]
    [InlineData("farm", "plotdetails", false, false)]
    [InlineData("plotdetails", "plotdetails", false, true)]
    [InlineData("plotdetails", "farm", true, false)]
    [InlineData("counter,store,map", "store", false, true)]
    [InlineData("counter,store,map", "marketstall", false, false)]
    [InlineData("counter,store,map", "scene", false, false)]
    public void AStepShowsOnlyOnTheScreensItNames(string screens, string here, bool farmClear, bool expected)
    {
        var step = new TutorialStepInfo(1, 2, "a", "A", "Text.", "next", null, null, "top", null, screens);

        Assert.Equal(expected, step.ShowsOn(here, farmClear));
    }

    [Fact]
    public void TheStepInfo_SaysWhichScreenItBelongsTo()
    {
        var r = new Rig(new TutorialStepDef("a", "A", "Text.", "next", Screen: "plotdetails"));

        Assert.Equal("plotdetails", r.Session.TutorialStep!.Screen);
    }
}
