using Simblossom.Audio;

namespace Simblossom.Audio.Tests;

/// <summary>The farm has its own piece for each season; everywhere else sounds the same all year.</summary>
public class SeasonTests
{
    private static GameAudio Audio() => new(new NullAudioOutput(), new FixedAudioSettings());

    [Fact]
    public void TheFarm_PlaysThePieceOfTheSeason()
    {
        var audio = Audio();
        audio.SetSeason(MusicSeason.Autumn);

        audio.SetPlace(MusicPlace.Farm);

        Assert.Equal("Farm Autumn", audio.NowPlaying);
    }

    [Fact]
    public void ANewSeason_ChangesTheFarmsPiece_WhileItPlays()
    {
        var audio = Audio();
        audio.SetPlace(MusicPlace.Farm);
        Assert.Equal("Farm Spring", audio.NowPlaying);

        audio.SetSeason(MusicSeason.Winter);

        Assert.Equal("Farm Winter", audio.NowPlaying);
        Assert.Equal(MusicPlace.Farm, audio.Place);
    }

    [Fact]
    public void ElsewhereTheSeasonWaitsUntilTheFarmIsBack()
    {
        var audio = Audio();
        audio.SetPlace(MusicPlace.Village);

        audio.SetSeason(MusicSeason.Summer);
        Assert.Equal("Village", audio.NowPlaying);

        audio.SetPlace(MusicPlace.Farm);
        Assert.Equal("Farm Summer", audio.NowPlaying);
    }

    [Fact]
    public void TheFarmsSoundNumbers_AreNamedForTheWholeYear()
    {
        var farm = AudioTuning.Numbers().Where(n => n.Key.StartsWith("audio:music.Farm.", StringComparison.Ordinal)).ToList();

        Assert.Equal(3, farm.Count);
        Assert.All(farm, n => Assert.StartsWith("The farm, all seasons:", n.Name));
    }

    [Fact]
    public void BeforeAnyPlaceIsChosen_NothingPlays()
    {
        var audio = Audio();

        audio.SetSeason(MusicSeason.Summer);

        Assert.Null(audio.NowPlaying);
    }
}
