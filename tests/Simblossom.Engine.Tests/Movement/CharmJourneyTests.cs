using Simblossom.Contracts;
using Simblossom.Domain.Content;
using Simblossom.Domain.Economy;
using Simblossom.Domain.Farming;
using Simblossom.Domain.Inventory;
using Simblossom.Infrastructure.Content;
using Simblossom.Infrastructure.Saves;

namespace Simblossom.Engine.Tests.Movement;

/// <summary>
/// SB-23: the whole charm journey in one scripted run on the real content: a new farm, clearing it all, decorating, selling at the
/// charm price, then saving and loading with the same charm and breakdown. Debris counts -2 each (owner decision), so the start is -100.
/// </summary>
public class CharmJourneyTests
{
    private static void Run(WalkingFarm w, ICommand command)
    {
        w.Farm.State.Player.Stamina.Current = 100; // clearing and walking cost a little each time; this test is about charm
        Assert.True(w.Farm.Do(command).Ok, command.ToString());
        w.WalkUntilStopped();
    }

    [Fact]
    public void FromNeglectedToPlain_ThenSell_SaveAndLoad()
    {
        var w = new WalkingFarm();
        var layout = WalkingFarm.Layout;

        // 1. A new farm: 12 clutter spots -68, 8 debris spots -16, 16 overgrown plots -16.
        Assert.Equal(-100, w.Session.Charm.Score);
        Assert.Equal("Neglected", w.Session.Charm.Label);
        Assert.Equal(800, w.Session.Charm.MultiplierPerMille);

        // 2. Clear all twelve starting clutter spots: back to -32, Untidy.
        foreach (var spot in layout.ClutterSpots.Where(s => s.Lot is null)) Run(w, new ClearClutter(spot.Id));
        Assert.Equal(-32, w.Session.Charm.Score);
        Assert.Equal("Untidy", w.Session.Charm.Label);

        // 3. Clear the eight debris spots: -16, Plain.
        foreach (var spot in layout.Debris) Run(w, new ClearDebris(spot.Id));
        Assert.Equal(-16, w.Session.Charm.Score);
        Assert.Equal("Plain", w.Session.Charm.Label);

        // 4. Clear the sixteen overgrown plots: 0.
        foreach (var (_, plot) in w.Farm.State.AllPlots().ToList()) Run(w, new ClearPlot(plot.Id));
        Assert.Equal(0, w.Session.Charm.Score);
        Assert.Equal(1000, w.Session.Charm.MultiplierPerMille);

        // 5. A bird bath (+8) and bunting (+4): +12, still Plain.
        InventoryService.Add(w.Farm.State.Inventory, "bird_bath", Quality.Standard, 1);
        InventoryService.Add(w.Farm.State.Inventory, "bunting", Quality.Standard, 1);
        Run(w, new PlaceDecoration("door1", "bird_bath"));
        Run(w, new PlaceDecoration("door2", "bunting"));
        Assert.Equal(12, w.Session.Charm.Score);
        Assert.Equal("Plain", w.Session.Charm.Label);
        Assert.Equal(1, w.Farm.State.Flags[GameSession.BuntingFlag]);

        // 6. Sell seven lettuce at the store on a weekday: 7 x 11 x 1.024 = 78.848, so 79.
        while (!w.Farm.State.Date.IsStoreBuyingDay) w.Farm.State.Date = w.Farm.State.Date.Next();
        InventoryService.Add(w.Farm.State.Inventory, "lettuce", Quality.Standard, 7);
        w.Session.Touch();
        int before = w.Farm.State.Wallet.Coins;
        var sale = w.Farm.Do(new SellStack("lettuce", QualityLevel.Standard));
        Assert.True(sale.Ok);
        Assert.Equal(79, w.Farm.State.Wallet.Coins - before);

        // 7. Save, load into a new session: the same charm and the same breakdown.
        var scoreBefore = w.Session.Charm;
        string folder = Path.Combine(Path.GetTempPath(), "simblossom-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        try
        {
            var repo = new SaveRepository(folder, Farm.Content, SaveMigrations.All);
            repo.Save(1, w.Farm.State);
            var loaded = new GameSession(repo.Load(1).State!, Farm.Content);
            loaded.AttachWorld(layout);

            Assert.Equal(scoreBefore.Score, loaded.Charm.Score);
            Assert.Equal(scoreBefore.Label, loaded.Charm.Label);
            Assert.Equal(scoreBefore.Lines, loaded.Charm.Lines);
            Assert.Equal("bird_bath", loaded.State.PlacedDecor["door1"]);
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [Fact]
    public void Chapter1_UnlocksWithTheYardUntouched()
    {
        var farm = new Farm();
        farm.State.Flags[Simblossom.Domain.Story.StoryService.ChapterFlag] = 0;
        farm.State.Notes[Simblossom.Domain.Story.StoryService.DoneNote] = "p1,p2,p3,p4,p5";
        farm.Session.Touch();
        farm.Do(new Sleep());
        Assert.Equal(1, Simblossom.Domain.Story.StoryService.Chapter(farm.State));
    }
}
