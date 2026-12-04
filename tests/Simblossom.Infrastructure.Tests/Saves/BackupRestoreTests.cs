using Simblossom.Engine;
using Simblossom.Infrastructure.Saves;

namespace Simblossom.Infrastructure.Tests.Saves;

/// <summary>What Back up and Restore rely on (SPEC 3.8): a farm is one JSON file; the same file restores into any slot.</summary>
public class BackupRestoreTests
{
    [Fact]
    public void ABackupFile_RestoresIntoAnotherSlot_AsTheSameFarm()
    {
        using var saves = new TempSaves();
        var session = TempSaves.PlayedFarm();
        saves.Repository.Save(1, session.State);
        string backup = SaveRepository.Serialize(saves.Repository.Load(1).State!);

        saves.Repository.Import(3, backup);
        var restored = saves.Repository.Load(3);

        Assert.Equal(LoadStatus.Ok, restored.Status);
        Assert.Equal(NightRunner.Digest(session.State), NightRunner.Digest(restored.State!));
        Assert.True(saves.Repository.Exists(1)); // the original is untouched
    }

    [Theory]
    [InlineData("")]
    [InlineData("not json at all")]
    [InlineData("{}")]
    [InlineData("{\"schema\": 999}")]
    public void ThingsThatAreNotBackups_AreRefused_AndNothingIsWritten(string text)
    {
        using var saves = new TempSaves();

        Assert.ThrowsAny<Exception>(() => saves.Repository.Parse(text));
        Assert.False(saves.Repository.Exists(2));
    }

    [Fact]
    public void RestoringOverAFullSlot_KeepsTheOldFarmInTheBackupsFolder()
    {
        using var saves = new TempSaves();
        saves.Repository.Save(2, TempSaves.PlayedFarm(seed: 11).State);
        string incoming = SaveRepository.Serialize(TempSaves.PlayedFarm(seed: 22).State);

        string? kept = saves.Repository.Delete(2, "before restore");
        saves.Repository.Import(2, incoming);

        Assert.NotNull(kept);
        Assert.True(File.Exists(kept));
        Assert.Equal(22UL, saves.Repository.Load(2).State!.Seed);
    }

    [Fact]
    public void TheSharedFile_HoldsOnlyTheFarm_NoPathsOrDeviceDetails()
    {
        string json = SaveRepository.Serialize(TempSaves.PlayedFarm().State);

        Assert.DoesNotContain(Path.GetTempPath().Replace("\\", "\\\\"), json);
        Assert.DoesNotContain("Users", json);
        Assert.DoesNotContain("@", json);
    }
}
