using Simblossom.Contracts;
using Xunit;

namespace Simblossom.Engine.Tests;

public class SettingsPresenterTests
{
    // Every row the old Settings screen had, by id: none may be lost when the rows move into tabs (P15.1).
    private static readonly string[] OldIds =
    [
        "music", "musicvolume", "sound", "soundvolume", "voices", "voicevolume", "largetext", "reducedeffects", "iconlabels",
        "haptics", "lefthanded", "strongoutlines", "pace", "backup", "restore", "crashreports", "credits", "tips", "guide",
    ];

    // 0.2.0 adds the Tuning tab (B30).
    private static readonly string[] TuningIds = ["everynumber", "resettuning"];

    // P30.19 adds the crop bars switch.
    private static readonly string[] NewIds = ["cropbars"];

    [Fact]
    public void EveryOldRowIsOnExactlyOneTab()
    {
        var all = SettingsPresenter.AllRowIds.ToList();
        Assert.Equal(all.Count, all.Distinct().Count());
        foreach (var id in OldIds) Assert.Contains(id, all);
        foreach (var id in TuningIds) Assert.Contains(id, all);
        foreach (var id in NewIds) Assert.Contains(id, all);
        Assert.Equal(OldIds.Length + TuningIds.Length + NewIds.Length, all.Count);
    }

    [Fact]
    public void TabsAreNamedInWords() => Assert.All(SettingsPresenter.Tabs, t => Assert.False(string.IsNullOrWhiteSpace(t.Title)));

    [Fact]
    public void TabsHaveRowsAndUniqueIds()
    {
        Assert.Equal(SettingsPresenter.Tabs.Count, SettingsPresenter.Tabs.Select(t => t.Id).Distinct().Count());
        Assert.All(SettingsPresenter.Tabs, t => Assert.NotEmpty(SettingsPresenter.Rows(t.Id)));
    }

    [Fact]
    public void UnknownTabFallsBackToTheFirst()
    {
        Assert.Equal(SettingsPresenter.DefaultTab, SettingsPresenter.Normalise("nope"));
        Assert.Equal(SettingsPresenter.DefaultTab, SettingsPresenter.Normalise(null));
        Assert.Equal("help", SettingsPresenter.Normalise("help"));
    }

    [Fact]
    public void OnlyPaceNeedsAnOpenFarmAndSaysWhy()
    {
        var needs = SettingsPresenter.Tabs.SelectMany(t => SettingsPresenter.Rows(t.Id)).Where(r => r.NeedsFarm).Select(r => r.Id).ToList();
        Assert.Equal(["pace"], needs);
        var pace = SettingsPresenter.Rows(SettingsPresenter.GameTab).Single(r => r.Id == "pace");
        Assert.Equal(SettingsPresenter.NoFarmReason, SettingsPresenter.Detail(pace, farmOpen: false, "own"));
        Assert.Equal("own", SettingsPresenter.Detail(pace, farmOpen: true, "own"));
        var music = SettingsPresenter.Rows(SettingsPresenter.SoundTab)[0];
        Assert.Equal("own", SettingsPresenter.Detail(music, farmOpen: false, "own"));
    }

    [Fact]
    public void SelectedTabIsSpokenAsSelected()
    {
        var tab = SettingsPresenter.Tabs[1];
        Assert.Contains("selected", SettingsPresenter.TabDescription(tab, true));
        Assert.DoesNotContain("selected", SettingsPresenter.TabDescription(tab, false));
    }

    [Fact]
    public void PaceDetailNamesTheMode()
    {
        Assert.StartsWith("Relaxed", SettingsPresenter.PaceDetail(true));
        Assert.StartsWith("Classic", SettingsPresenter.PaceDetail(false));
    }
}
