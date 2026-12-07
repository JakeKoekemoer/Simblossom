using System.Text.Json.Nodes;
using Simblossom.Infrastructure.Saves;

namespace Simblossom.Infrastructure.Tests.Saves;

/// <summary>Save schema 2 (SPEC Phase 23.1, Appendix B29): a schema 1 file is upgraded when it is read.</summary>
public class SaveSchema2Tests
{
    private static string AsVersion1()
    {
        var root = JsonNode.Parse(SaveRepository.Serialize(TempSaves.PlayedFarm().State))!.AsObject();
        root["schemaVersion"] = 1;
        return root.ToJsonString();
    }

    [Fact]
    public void ANewSave_IsSchema2()
    {
        var root = JsonNode.Parse(SaveRepository.Serialize(TempSaves.PlayedFarm().State))!.AsObject();

        Assert.Equal(2, root["schemaVersion"]!.GetValue<int>());
    }

    [Fact]
    public void TheAppsMigrations_LeadFromSchema1ToTheCurrentOne()
    {
        var steps = SaveMigrations.All.Select(m => m.FromVersion).ToList();

        Assert.Equal(Enumerable.Range(1, SaveData.CurrentSchemaVersion - 1), steps);
    }

    [Fact]
    public void ASchema1Save_LoadsAndIsWrittenBackAsSchema2_KeepingTheOldFileAsTheBackup()
    {
        using var saves = new TempSaves();
        string slot = saves.Repository.SlotDirectory(1);
        Directory.CreateDirectory(slot);
        File.WriteAllText(Path.Combine(slot, "save.json"), AsVersion1());

        var loaded = saves.Repository.Load(1);
        Assert.Equal(LoadStatus.Ok, loaded.Status);
        saves.Repository.Save(1, loaded.State!);

        int Version(string file) => JsonNode.Parse(File.ReadAllText(Path.Combine(slot, file)))!["schemaVersion"]!.GetValue<int>();
        Assert.Equal(2, Version("save.json"));
        Assert.Equal(1, Version("save.backup.json"));
        Assert.Equal(LoadStatus.Ok, saves.Repository.Load(1).Status);
    }

    [Fact]
    public void ADamagedSchema2Save_FallsBackToTheSchema1Backup_AndUpgradesIt()
    {
        using var saves = new TempSaves();
        string slot = saves.Repository.SlotDirectory(1);
        Directory.CreateDirectory(slot);
        File.WriteAllText(Path.Combine(slot, "save.backup.json"), AsVersion1());
        File.WriteAllText(Path.Combine(slot, "save.json"), "{ \"schemaVersion\": 2, \"seed\": ");

        var loaded = saves.Repository.Load(1);

        Assert.Equal(LoadStatus.RecoveredFromBackup, loaded.Status);
        Assert.NotNull(loaded.State);
    }
}
