using System.Text.Json.Nodes;
using Simblossom.Contracts;
using Simblossom.Domain.Calendar;
using Simblossom.Domain.Content;
using Simblossom.Domain.Farming;
using Simblossom.Domain.Inventory;
using Simblossom.Domain.State;
using Simblossom.Engine;
using Simblossom.Infrastructure.Content;
using Simblossom.Infrastructure.Saves;

namespace Simblossom.Infrastructure.Tests.Saves;

/// <summary>A save folder that is removed after the test.</summary>
public sealed class TempSaves : IDisposable
{
    public static readonly GameContent Content = ContentLoader.Load(DirectoryContentSource.ForRepo());

    public TempSaves(IEnumerable<ISaveMigration>? migrations = null)
    {
        Root = Path.Combine(Path.GetTempPath(), "simblossom-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Root);
        Repository = new SaveRepository(Root, Content, migrations ?? SaveMigrations.All);   // what the app registers
    }

    public string Root { get; }

    public SaveRepository Repository { get; }

    public string SaveFile(int slot) => Path.Combine(Repository.SlotDirectory(slot), "save.json");

    public string BackupFile(int slot) => Path.Combine(Repository.SlotDirectory(slot), "save.backup.json");

    public void Dispose()
    {
        try
        {
            Directory.Delete(Root, recursive: true);
        }
        catch (IOException)
        {
        }
    }

    /// <summary>A farm that has been played a little: plots in every state, items, seeds, a few nights.</summary>
    public static GameSession PlayedFarm(ulong seed = 2026, Pace pace = Pace.Classic)
    {
        var state = NewGame.Create(Content, new NewGameOptions(seed, "Sam", "Bramble Farm", "he", pace, new FarmerLook(Skin: 3, HairStyle: "curly", Hat: "straw")));
        var session = new GameSession(state, Content);
        string[] ids = state.Fields[NewGame.HomeFieldId].Plots.Select(p => p.Id).ToArray();
        for (int i = 0; i < 12; i++)
        {
            session.Execute(new ClearPlot(ids[i]));
            if (i < 9) session.Execute(new PlantSeed(ids[i], i % 2 == 0 ? "lettuce" : "turnip"));
            if (i < 6) session.Execute(new WaterPlot(ids[i]));
        }
        for (int night = 0; night < 6; night++)
        {
            foreach (string id in ids.Take(6)) session.Execute(new WaterPlot(id));
            foreach (string id in ids) if (state.FindPlot(id, out _)!.IsReady(Content)) session.Execute(new HarvestPlot(id));
            session.Execute(new Sleep());
        }
        session.Execute(new BuyItems([new BasketEntry("compost", false, 2), new BasketEntry("potato", true, 3)]));
        session.Execute(new CompostPlot(ids[10]));
        InventoryService.Add(state.Inventory, "egg", Quality.Standard, 3);
        session.Execute(new MoveStack(true, "egg", QualityLevel.Standard));
        state.Flags["chapter"] = 1;
        state.Notes["job.workshop"] = "{\"recipe\":\"can2\",\"nights\":1}";
        state.BuildingLevels[Buildings.Shed] = 2;
        return session;
    }
}

public class SaveRoundTripTests
{
    [Fact]
    public void SaveThenLoad_GivesTheSameState()
    {
        using var saves = new TempSaves();
        var session = TempSaves.PlayedFarm();

        saves.Repository.Save(1, session.State);
        var loaded = saves.Repository.Load(1);

        Assert.Equal(LoadStatus.Ok, loaded.Status);
        Assert.Null(loaded.Message);
        Assert.Equal(NightRunner.Digest(session.State), NightRunner.Digest(loaded.State!));
    }

    [Fact]
    public void TheColoursOfTheClothes_SurviveASave_AndAnOldSaveWithoutThemHasTheOriginals()
    {
        using var saves = new TempSaves();
        var session = TempSaves.PlayedFarm();
        session.Execute(new ChangeLook(new LookChoice(3, "woman", "curly", 0, "oat", "olive", "boots", "straw", "can", TopColor: 4, LegsColor: 2, ShoesColor: 9, HatColor: 8, ItemColor: 0)));
        saves.Repository.Save(3, session.State);

        var look = saves.Repository.Load(3).State!.Player.Look;

        Assert.Equal((4, 2, 9, 8, 0), (look.TopColor, look.LegsColor, look.ShoesColor, look.HatColor, look.ItemColor));
        Assert.Equal((-1, -1, -1, -1, -1), (new LookData().TopColor, new LookData().LegsColor, new LookData().ShoesColor, new LookData().HatColor, new LookData().ItemColor));
    }

    [Fact]
    public void TheLoadedState_KeepsNamesLookFlagsAndNotes()
    {
        using var saves = new TempSaves();
        var session = TempSaves.PlayedFarm();
        saves.Repository.Save(2, session.State);

        var s = saves.Repository.Load(2).State!;

        Assert.Equal(("Sam", "Bramble Farm", "he"), (s.Player.Name, s.Player.FarmName, s.Player.Pronouns));
        Assert.Equal(new FarmerLook(Skin: 3, HairStyle: "curly", Hat: "straw"), s.Player.Look);
        Assert.Equal(1, s.Flags["chapter"]);
        Assert.Equal("{\"recipe\":\"can2\",\"nights\":1}", s.Notes["job.workshop"]);
        Assert.Equal(2, s.Level(Buildings.Shed));
        Assert.Equal(Pace.Classic, s.Pace);
        Assert.Equal(session.State.Forecast.Days, s.Forecast.Days);
    }

    [Fact]
    public void Friendship_AndTheStall_SurviveTheRoundTrip()
    {
        using var saves = new TempSaves();
        var session = TempSaves.PlayedFarm();
        session.State.Date = GameDate.Start.AddDays(40);
        InventoryService.Add(session.State.Inventory, "lettuce", Quality.Fresh, 4);
        session.Execute(new ChatWith("shopkeeper"));
        session.Execute(new ChatWith("cafe_owner"));
        session.Execute(new GiveGift("cafe_owner", "lettuce", QualityLevel.Fresh));
        session.Execute(new StallPut("potato", QualityLevel.Standard, 2));
        session.Execute(new StallPut("lettuce", QualityLevel.Fresh, 3));
        session.Execute(new SetStallPrice(StallPrice.High));
        saves.Repository.Save(1, session.State);

        var s = saves.Repository.Load(1).State!;

        var cafe = s.Resident("cafe_owner");
        var was = session.State.Resident("cafe_owner");
        Assert.Equal((was.Points, was.LastChatDay, was.LastGiftWeek, was.LineIndex, was.LineChapter, was.Met), (cafe.Points, cafe.LastChatDay, cafe.LastGiftWeek, cafe.LineIndex, cafe.LineChapter, cafe.Met));
        Assert.Equal(60, cafe.Points);
        Assert.Equal(20, s.Resident("shopkeeper").Points);
        Assert.Equal(session.State.StallStacks, s.StallStacks);
        Assert.Contains(s.StallStacks, x => x is { ItemId: "lettuce", Quantity: 3 });
        Assert.Equal(Simblossom.Domain.Economy.PriceSetting.High, s.StallPrice);
        Assert.Equal(NightRunner.Digest(session.State), NightRunner.Digest(s));
    }

    [Fact]
    public void ASaveWithoutAnyVillageData_StillLoads()
    {
        using var saves = new TempSaves();
        var session = TempSaves.PlayedFarm();
        saves.Repository.Save(1, session.State);
        var json = JsonNode.Parse(File.ReadAllText(saves.SaveFile(1)))!.AsObject();
        json.Remove("residents");
        ((JsonObject)json["village"]!).Remove("stall");
        ((JsonObject)json["village"]!).Remove("stallPrice");
        File.WriteAllText(saves.SaveFile(1), json.ToJsonString());

        var loaded = saves.Repository.Load(1);

        Assert.Equal(LoadStatus.Ok, loaded.Status);
        Assert.Empty(loaded.State!.Residents);
        Assert.Empty(loaded.State.StallStacks);
    }

    [Fact]
    public void AfterLoading_TheGameContinuesExactlyAsItWouldHave()
    {
        using var saves = new TempSaves();
        var original = TempSaves.PlayedFarm();
        saves.Repository.Save(1, original.State);
        var resumed = new GameSession(saves.Repository.Load(1).State!, TempSaves.Content);

        foreach (var session in new[] { original, resumed })
        {
            for (int i = 0; i < 10; i++)
            {
                session.Execute(new WaterPlot("A1"));
                session.Execute(new HarvestPlot("B1"));
                session.Execute(new Sleep());
            }
        }

        // Same random streams, same forecast, same crops: the two futures are identical.
        Assert.Equal(NightRunner.Digest(original.State), NightRunner.Digest(resumed.State));
    }

    [Fact]
    public void GoldenMaster_FixedSeedAndScript_GiveIdenticalSaveJson()
    {
        string first = SaveRepository.Serialize(TempSaves.PlayedFarm(2026).State);
        string second = SaveRepository.Serialize(TempSaves.PlayedFarm(2026).State);
        string other = SaveRepository.Serialize(TempSaves.PlayedFarm(2027).State);

        Assert.Equal(first, second);
        Assert.NotEqual(first, other);
    }

    [Fact]
    public void TheSaveJson_HasTheSchemaOfTheSpec()
    {
        var root = JsonNode.Parse(SaveRepository.Serialize(TempSaves.PlayedFarm().State))!.AsObject();

        Assert.Equal(2, root["schemaVersion"]!.GetValue<int>());
        foreach (string part in new[] { "seed", "rngStates", "calendar", "player", "farm", "inventory", "economy", "village", "story", "residents", "settings" })
            Assert.True(root.ContainsKey(part), part);
        Assert.Equal(8, root["rngStates"]!.AsObject().Count); // weather, yield, market, events, orders, (SB-8) fishing, (SB-27) bench and (0.2.0) requests
        Assert.Equal(System.Text.Json.JsonValueKind.Number, root["economy"]!["coins"]!.GetValueKind()); // currency is a whole number
        Assert.DoesNotContain(".", root["economy"]!["coins"]!.ToJsonString());
    }
}

public class SaveRepositoryTests
{
    [Fact]
    public void AnEmptySlot_LoadsAsEmpty()
    {
        using var saves = new TempSaves();

        var result = saves.Repository.Load(1);

        Assert.Equal(LoadStatus.Empty, result.Status);
        Assert.Null(result.State);
        Assert.False(saves.Repository.Exists(1));
        Assert.Null(saves.Repository.ReadMetadata(1));
    }

    [Fact]
    public void ThereAreThreeSlots()
    {
        using var saves = new TempSaves();

        Assert.Equal(1, saves.Repository.FirstEmptySlot());
        saves.Repository.Save(1, TempSaves.PlayedFarm().State);
        saves.Repository.Save(2, TempSaves.PlayedFarm().State);
        Assert.Equal(3, saves.Repository.FirstEmptySlot());
        saves.Repository.Save(3, TempSaves.PlayedFarm().State);
        Assert.Null(saves.Repository.FirstEmptySlot());
        Assert.Throws<ArgumentOutOfRangeException>(() => saves.Repository.SlotDirectory(4));
        Assert.Throws<ArgumentOutOfRangeException>(() => saves.Repository.SlotDirectory(0));
    }

    [Fact]
    public void Slots_AreIndependent()
    {
        using var saves = new TempSaves();
        saves.Repository.Save(1, TempSaves.PlayedFarm(1).State);
        saves.Repository.Save(2, TempSaves.PlayedFarm(2).State);

        Assert.Equal(1UL, saves.Repository.Load(1).State!.Seed);
        Assert.Equal(2UL, saves.Repository.Load(2).State!.Seed);
    }

    [Fact]
    public void Saving_LeavesNoTempFile_AndKeepsThePreviousSaveAsTheBackup()
    {
        using var saves = new TempSaves();
        var session = TempSaves.PlayedFarm();

        saves.Repository.Save(1, session.State);
        Assert.False(File.Exists(saves.BackupFile(1))); // nothing to back up yet
        int coinsBefore = session.State.Wallet.Coins;
        session.State.Wallet.Coins += 500;
        saves.Repository.Save(1, session.State);

        Assert.False(File.Exists(Path.Combine(saves.Repository.SlotDirectory(1), "save.tmp")));
        Assert.True(File.Exists(saves.BackupFile(1)));
        Assert.Equal(coinsBefore + 500, saves.Repository.Parse(File.ReadAllText(saves.SaveFile(1))).Wallet.Coins);
        Assert.Equal(coinsBefore, saves.Repository.Parse(File.ReadAllText(saves.BackupFile(1))).Wallet.Coins);
    }

    [Fact]
    public void ALeftoverTempFile_FromACrash_DoesNotHurtTheSave()
    {
        using var saves = new TempSaves();
        var session = TempSaves.PlayedFarm();
        saves.Repository.Save(1, session.State);
        File.WriteAllText(Path.Combine(saves.Repository.SlotDirectory(1), "save.tmp"), "{ half a sa");

        Assert.Equal(LoadStatus.Ok, saves.Repository.Load(1).Status);
        saves.Repository.Save(1, session.State); // and the next save simply overwrites it
        Assert.Equal(LoadStatus.Ok, saves.Repository.Load(1).Status);
    }

    [Theory]
    [InlineData("")]
    [InlineData("{ \"schemaVersion\": 1, \"seed\": ")]
    [InlineData("not json at all")]
    [InlineData("{ \"schemaVersion\": 1 }")]
    [InlineData("[1, 2, 3]")]
    public void ADamagedSave_FallsBackToTheBackup_AndSaysSo(string damage)
    {
        using var saves = new TempSaves();
        var session = TempSaves.PlayedFarm();
        saves.Repository.Save(1, session.State);
        string digest = NightRunner.Digest(session.State);
        session.State.Wallet.Coins += 1;
        saves.Repository.Save(1, session.State);
        File.WriteAllText(saves.SaveFile(1), damage);

        var result = saves.Repository.Load(1);

        Assert.Equal(LoadStatus.RecoveredFromBackup, result.Status);
        Assert.Equal("Your last save was damaged, so we loaded the one before it.", result.Message);
        Assert.Equal(digest, NightRunner.Digest(result.State!));
    }

    [Fact]
    public void AMissingSave_WithABackup_LoadsTheBackup()
    {
        using var saves = new TempSaves();
        var session = TempSaves.PlayedFarm();
        saves.Repository.Save(1, session.State);
        saves.Repository.Save(1, session.State);
        File.Delete(saves.SaveFile(1));

        Assert.Equal(LoadStatus.RecoveredFromBackup, saves.Repository.Load(1).Status);
    }

    [Fact]
    public void WhenBothAreDamaged_ItSaysSo_AndThrowsNothing()
    {
        using var saves = new TempSaves();
        var session = TempSaves.PlayedFarm();
        saves.Repository.Save(1, session.State);
        saves.Repository.Save(1, session.State);
        File.WriteAllText(saves.SaveFile(1), "x");
        File.WriteAllText(saves.BackupFile(1), "y");

        var result = saves.Repository.Load(1);

        Assert.Equal(LoadStatus.Damaged, result.Status);
        Assert.Null(result.State);
        Assert.NotNull(result.Message);
    }

    [Fact]
    public void Metadata_IsWrittenBesideTheSave_ForTheTitleScreen()
    {
        using var saves = new TempSaves();
        var session = TempSaves.PlayedFarm();

        saves.Repository.Save(3, session.State, lastPlayed: "2026-11-11T22:00:00Z", chapter: "Chapter 1 · Bare Ground");
        var meta = saves.Repository.ReadMetadata(3)!;

        Assert.Equal(("Bramble Farm", "Sam"), (meta.FarmName, meta.PlayerName));
        Assert.Equal(session.State.Date.ToLongText(), meta.DateText);
        Assert.Equal("Chapter 1 · Bare Ground", meta.Chapter);
        Assert.Equal(session.State.Wallet.Coins, meta.Coins);
        Assert.Equal("2026-11-11T22:00:00Z", meta.LastPlayed);
    }

    [Fact]
    public void Delete_CopiesTheFarmToBackupsFirst_ThenEmptiesTheSlot()
    {
        using var saves = new TempSaves();
        var session = TempSaves.PlayedFarm();
        saves.Repository.Save(1, session.State);

        string? copy = saves.Repository.Delete(1, "2026-11-11");

        Assert.NotNull(copy);
        Assert.Equal(Path.Combine(saves.Repository.BackupsDirectory, "Bramble-Farm-2026-11-11.json"), copy);
        Assert.Equal(NightRunner.Digest(session.State), NightRunner.Digest(saves.Repository.Parse(File.ReadAllText(copy))));
        Assert.False(saves.Repository.Exists(1));
        Assert.Equal(LoadStatus.Empty, saves.Repository.Load(1).Status);
    }

    [Fact]
    public void Delete_Twice_OnTheSameDay_KeepsBothCopies()
    {
        using var saves = new TempSaves();
        saves.Repository.Save(1, TempSaves.PlayedFarm().State);
        string? first = saves.Repository.Delete(1, "2026-11-11");
        saves.Repository.Save(1, TempSaves.PlayedFarm().State);
        string? second = saves.Repository.Delete(1, "2026-11-11");

        Assert.NotEqual(first, second);
        Assert.True(File.Exists(first));
        Assert.True(File.Exists(second));
        Assert.Null(saves.Repository.Delete(1, "2026-11-11")); // already empty
    }

    [Fact]
    public void Import_PutsABackupIntoASlot()
    {
        using var saves = new TempSaves();
        var session = TempSaves.PlayedFarm();
        string backup = SaveRepository.Serialize(session.State);

        saves.Repository.Import(2, backup);

        Assert.Equal(NightRunner.Digest(session.State), NightRunner.Digest(saves.Repository.Load(2).State!));
    }

    [Fact]
    public void Import_OfABadFile_ChangesNothing()
    {
        using var saves = new TempSaves();
        var session = TempSaves.PlayedFarm();
        saves.Repository.Save(2, session.State);

        Assert.Throws<SaveFormatException>(() => saves.Repository.Import(2, "{ \"hello\": \"world\" }"));

        Assert.Equal(NightRunner.Digest(session.State), NightRunner.Digest(saves.Repository.Load(2).State!));
    }
}

public class SaveValidationTests
{
    private static string Edited(Action<JsonObject> edit)
    {
        var root = JsonNode.Parse(SaveRepository.Serialize(TempSaves.PlayedFarm().State))!.AsObject();
        edit(root);
        return root.ToJsonString();
    }

    private static SaveFormatException Rejects(Action<JsonObject> edit)
    {
        using var saves = new TempSaves();
        return Assert.Throws<SaveFormatException>(() => saves.Repository.Parse(Edited(edit)));
    }

    [Fact]
    public void AnUnknownCrop_IsRejected()
    {
        var e = Rejects(r => r["farm"]!["fields"]![0]!["plots"]![0]!["crop"] = new JsonObject { ["cropId"] = "dragonfruit" });

        Assert.Contains("unknown crop 'dragonfruit'", e.Message);
    }

    [Fact]
    public void AnUnknownItem_IsRejected()
    {
        var e = Rejects(r => r["inventory"]!["satchel"]!.AsArray().Add(new JsonObject { ["item"] = "gold_bar", ["quality"] = "Standard", ["quantity"] = 5 }));

        Assert.Contains("unknown item 'gold_bar'", e.Message);
    }

    [Fact]
    public void AMissingPart_IsNamed()
    {
        Assert.Contains("\"farm\"", Rejects(r => r.Remove("farm")).Message);
        Assert.Contains("\"calendar\"", Rejects(r => r.Remove("calendar")).Message);
    }

    [Fact]
    public void ABadDate_IsRejected()
    {
        Assert.Contains("not a real date", Rejects(r => r["calendar"]!["day"] = 31).Message);
    }

    [Fact]
    public void NegativeCoins_AreRejected()
    {
        Assert.Contains("negative", Rejects(r => r["economy"]!["coins"] = -5).Message);
    }

    [Fact]
    public void AWrongKindOfValue_IsRejected()
    {
        Assert.Contains("wrong kind", Rejects(r => r["economy"]!["coins"] = "lots").Message);
    }

    [Fact]
    public void ASaveFromANewerGame_IsRejected_WithAClearMessage()
    {
        Assert.Contains("newer version", Rejects(r => r["schemaVersion"] = 99).Message);
    }

    [Fact]
    public void AFileWithoutASchemaVersion_IsNotASave()
    {
        Assert.Contains("not a SimBlossom save", Rejects(r => r.Remove("schemaVersion")).Message);
    }

    [Fact]
    public void OutOfRangeNumbers_AreClampedNotTrusted()
    {
        using var saves = new TempSaves();

        var state = saves.Repository.Parse(Edited(r =>
        {
            r["farm"]!["fields"]![0]!["plots"]![0]!["water"] = 900;
            r["farm"]!["fields"]![0]!["fenceLevel"] = 12;
        }));

        Assert.Equal(100, state.Fields[NewGame.HomeFieldId].Plots[0].Water);
        Assert.Equal(5, state.Fields[NewGame.HomeFieldId].FenceLevel);
    }
}

public class SaveMigrationTests
{
    /// <summary>A pretend older format: version 0 kept coins at the top level as "money".</summary>
    private sealed class V0ToV1 : ISaveMigration
    {
        public int FromVersion => 0;

        public JsonObject Migrate(JsonObject save)
        {
            int money = save["money"]?.GetValue<int>() ?? 0;
            save.Remove("money");
            save["economy"] = new JsonObject { ["coins"] = money };
            return save;
        }
    }

    private static string FixturePath => Path.Combine(AppContext.BaseDirectory, "Fixtures", "save-v1.json");

    [Fact]
    public void TheV1Fixture_StillLoads()
    {
        // A save written by schema version 1 and checked in. If this ever fails, old saves need a migration.
        using var saves = new TempSaves();

        var state = saves.Repository.Parse(File.ReadAllText(FixturePath));

        Assert.Equal("Bramble Farm", state.Player.FarmName);
        Assert.Equal(2026UL, state.Seed);
        Assert.Equal(16, state.Fields[NewGame.HomeFieldId].Plots.Count);
        Assert.Contains(state.Fields[NewGame.HomeFieldId].Plots, p => p.State == PlotState.Planted);
        Assert.True(state.Wallet.Coins > 0);
    }

    [Fact]
    public void TheV1Fixture_ContinuesToPlay()
    {
        using var saves = new TempSaves();
        var session = new GameSession(saves.Repository.Parse(File.ReadAllText(FixturePath)), TempSaves.Content);
        var date = session.State.Date;

        Assert.True(session.Execute(new Sleep()).Ok);

        Assert.Equal(date.Next(), session.State.Date);
    }

    [Fact]
    public void AnOlderSave_IsUpgradedStepByStep()
    {
        using var saves = new TempSaves([new V0ToV1(), .. SaveMigrations.All]);
        var root = JsonNode.Parse(SaveRepository.Serialize(TempSaves.PlayedFarm().State))!.AsObject();
        root["schemaVersion"] = 0;
        root.Remove("economy");
        root["money"] = 777;

        var state = saves.Repository.Parse(root.ToJsonString());

        Assert.Equal(777, state.Wallet.Coins);
    }

    [Fact]
    public void AnOlderSave_WithNoMigration_IsRejected()
    {
        using var saves = new TempSaves();
        var root = JsonNode.Parse(SaveRepository.Serialize(TempSaves.PlayedFarm().State))!.AsObject();
        root["schemaVersion"] = 0;

        var e = Assert.Throws<SaveFormatException>(() => saves.Repository.Parse(root.ToJsonString()));

        Assert.Contains("no upgrade from save schema 0", e.Message);
    }

    [Fact]
    public void WriteTheFixture_WhenAsked()
    {
        // Set SB_WRITE_FIXTURE=1 once to (re)create the checked-in fixture from the current format.
        if (Environment.GetEnvironmentVariable("SB_WRITE_FIXTURE") != "1") return;

        string repo = DirectoryContentSource.ForRepo().Folder;
        string target = Path.GetFullPath(Path.Combine(repo, "..", "..", "..", "..", "..", "tests", "Simblossom.Infrastructure.Tests", "Fixtures", "save-v1.json"));
        File.WriteAllText(target, SaveRepository.Serialize(TempSaves.PlayedFarm().State));
    }
}

public class ConstructionSaveTests
{
    [Fact]
    public void WorkUnderWay_SurvivesTheRoundTrip()
    {
        using var saves = new TempSaves();
        var session = TempSaves.PlayedFarm();
        session.State.Wallet.Coins = 5000;
        InventoryService.Add(session.State.Inventory, "timber", Quality.Standard, 30);
        Assert.True(session.Execute(new UpgradeBuilding("bus")).Ok);
        saves.Repository.Save(1, session.State);

        var s = saves.Repository.Load(1).State!;

        Assert.Equal(2, s.Constructing["bus"]);
        Assert.Equal(NightRunner.Digest(session.State), NightRunner.Digest(s));
    }
}
