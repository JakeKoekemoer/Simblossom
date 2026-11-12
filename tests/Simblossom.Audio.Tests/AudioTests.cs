using Simblossom.Audio;

namespace Simblossom.Audio.Tests;

public class MusicProfileTests
{
    private static readonly string[] PopBlocksTimbres =
    [
        "PureTone", "SpectrumBell", "RoundBell", "GlassChime", "SoftPluck", "BrightPluck", "WoodenMarimba", "WoodNote", "WarmPad", "SoftBass",
        "AirNoise", "Whoosh", "Swell", "ClockPulse", "Thump", "Tick", "Bloop",
    ];

    private static IEnumerable<string> InstrumentsOf(MusicProfile p) => [p.LeadPatch, p.ChordPatch, p.BassPatch, p.CounterPatch];

    [Fact]
    public void ThereAreSixPlaces_EachWithItsOwnKeyModeMeterAndTempo()
    {
        Assert.Equal(6, MusicProfiles.All.Count);
        Assert.Equal((7, 92, 4), (MusicProfiles.Farm.RootMidi % 12, MusicProfiles.Farm.TempoBpm, MusicProfiles.Farm.BeatsPerBar));            // G major, 4/4
        Assert.Equal((2, 112, 3), (MusicProfiles.Village.RootMidi % 12, MusicProfiles.Village.TempoBpm, MusicProfiles.Village.BeatsPerBar)); // D major waltz
        Assert.Equal((9, 112, 2), (MusicProfiles.Market.RootMidi % 12, MusicProfiles.Market.TempoBpm, MusicProfiles.Market.BeatsPerBar));   // A major jig in 6/8
        Assert.Equal((5, 58, 3), (MusicProfiles.Evening.RootMidi % 12, MusicProfiles.Evening.TempoBpm, MusicProfiles.Evening.BeatsPerBar)); // F major lullaby
        Assert.Equal((9, 66, 4), (MusicProfiles.IntroCity.RootMidi % 12, MusicProfiles.IntroCity.TempoBpm, MusicProfiles.IntroCity.BeatsPerBar)); // A minor
        Assert.Equal((7, 84, 4), (MusicProfiles.Finale.RootMidi % 12, MusicProfiles.Finale.TempoBpm, MusicProfiles.Finale.BeatsPerBar));    // G major, bigger
        Assert.True(MusicProfiles.IntroCity.Minor);
        Assert.All(MusicProfiles.All.Where(p => p.Place != MusicPlace.IntroCity), p => Assert.False(p.Minor));
        Assert.Equal(6, MusicProfiles.All.Select(p => p.Name).Distinct().Count());
    }

    [Fact]
    public void ThePlaces_UseDifferentTimeSignatures_AndStyles()
    {
        // A waltz, a jig and four-beat pieces: not six pieces in the same 4/4.
        Assert.Equal([2, 3, 4], MusicProfiles.All.Select(p => p.BeatsPerBar).Distinct().Order().ToArray());
        Assert.Equal(6, MusicProfiles.All.Select(p => p.Style).Distinct().Count());
        Assert.InRange(MusicProfiles.All.Select(p => p.TempoBpm).Distinct().Count(), 5, 6);
    }

    [Fact]
    public void EachPlace_NamesInstruments_ThatExist()
    {
        foreach (var p in MusicProfiles.All)
            foreach (string patch in InstrumentsOf(p)) Assert.Contains(patch, Patches.ById.Keys);
        Assert.NotNull(MusicProfiles.Farm.Ambience); // light birdsong
    }

    [Fact]
    public void TheBand_IsAFolkBand_NotThePopBlocksPadsAndBells()
    {
        // The soundtrack used to be PopBlocks' soft pad, bass, pluck and bells in every place. None of them plays any more.
        foreach (var p in MusicProfiles.All)
            foreach (string patch in InstrumentsOf(p)) Assert.DoesNotContain(patch, PopBlocksTimbres);

        var band = MusicProfiles.All.SelectMany(InstrumentsOf).ToHashSet();
        foreach (string wanted in new[] { "Whistle", "Fiddle", "Accordion", "NylonGuitar", "UprightBass", "MusicBox", "Harp", "FeltPiano" })
            Assert.Contains(wanted, band);
    }

    [Fact]
    public void EveryTune_AddsUpToItsBars_AndHasAChordForEveryBar()
    {
        foreach (var p in MusicProfiles.All)
        {
            int unitsPerBar = p.BeatsPerBar * p.UnitsPerBeat;
            var lengths = Composer.BarLengths(p.Melody);

            Assert.Equal(Composer.ParseChords(p.Chords).Length, lengths.Length);
            Assert.All(lengths, n => Assert.Equal(unitsPerBar, n));
            Assert.Equal(16, lengths.Length);
        }
    }

    [Fact]
    public void ForPlace_FindsTheProfile()
    {
        foreach (MusicPlace place in Enum.GetValues<MusicPlace>()) Assert.Equal(place, MusicProfiles.For(place).Place);
    }
}

public class ComposerTests
{
    private static MusicScore Score(MusicProfile p) => Composer.Compose(p);

    private static int[] BarPitches(MusicScore score, MusicProfile p, int bar) =>
        score.Events.Where(e => e.Layer == Layer.Melody && e.Start >= bar * score.TicksPerBar && e.Start < (bar + 1) * score.TicksPerBar).OrderBy(e => e.Start).Select(e => (int)e.Midi).ToArray();

    [Fact]
    public void TheSameProfile_GivesTheSameScore()
    {
        foreach (var profile in MusicProfiles.All)
        {
            var a = Composer.Compose(profile);
            var b = Composer.Compose(profile);

            Assert.Equal(a.Events.Length, b.Events.Length);
            Assert.True(a.Events.SequenceEqual(b.Events), profile.Name);
        }
    }

    [Fact]
    public void EveryScore_LoopsItsTuneAtItsTempoAndMeter()
    {
        foreach (var profile in MusicProfiles.All)
        {
            var score = Score(profile);

            Assert.Equal((16 * profile.Repeat, profile.BeatsPerBar, profile.TempoBpm), (score.Bars, score.BeatsPerBar, score.TempoBpm));
            Assert.InRange(score.LoopSeconds, 20, 110);
            Assert.All(score.Events, e => Assert.InRange(e.Start, 0, score.LoopTicks - 1));
            Assert.All(score.Events, e => Assert.True(e.Start + e.Duration <= score.LoopTicks + 8, $"{profile.Name}: a note runs past the loop"));
        }
    }

    [Fact]
    public void EveryMelodyNote_IsInTheMode()
    {
        foreach (var profile in MusicProfiles.All)
        {
            var score = Score(profile);
            var scalePitchClasses = profile.Scale.Select(s => (profile.RootMidi + s) % 12).ToHashSet();

            foreach (var note in score.Events.Where(e => e.Layer == Layer.Melody))
                Assert.Contains(note.Midi % 12, scalePitchClasses);
        }
    }

    [Fact]
    public void TheFarmTune_IsTheOneWrittenOut_NoteForNote()
    {
        var score = Score(MusicProfiles.Farm);
        var first = score.Events.Where(e => e.Layer == Layer.Melody && e.Start < score.TicksPerBar).OrderBy(e => e.Start).ToList();

        // Bar one of Morning Dew in G major: D B D E D (degrees 5 3 5 6 5), on 0, 2nd, 3rd, 4th and 6th eighths.
        Assert.Equal([74, 71, 74, 76, 74], first.Select(e => (int)e.Midi));
        Assert.Equal([0, 96, 144, 192, 288], first.Select(e => e.Start));
    }

    [Fact]
    public void ATune_ReturnsAndAnswers_NotARandomWalk()
    {
        var farm = Score(MusicProfiles.Farm);
        var p = MusicProfiles.Farm;

        // The verse comes back (bars 1, 5, 13), the middle contrasts (bar 9), the tune ends on the tonic.
        Assert.Equal(BarPitches(farm, p, 0), BarPitches(farm, p, 4));
        Assert.Equal(BarPitches(farm, p, 0), BarPitches(farm, p, 12));
        Assert.NotEqual(BarPitches(farm, p, 0), BarPitches(farm, p, 8));
        Assert.Equal(p.RootMidi % 12, BarPitches(farm, p, 7).Last() % 12);
    }

    [Fact]
    public void TheFinale_PlaysTheFarmsTuneAgain_WithTheWholeBand()
    {
        var farm = Score(MusicProfiles.Farm);
        var finale = Score(MusicProfiles.Finale);

        Assert.Equal(farm.Events.Where(e => e.Layer == Layer.Melody).Select(e => (int)e.Midi), finale.Events.Where(e => e.Layer == Layer.Melody).Select(e => (int)e.Midi));
        Assert.NotEqual(MusicProfiles.Farm.LeadPatch, MusicProfiles.Finale.LeadPatch);
        Assert.True(finale.Events.Count(e => e.Layer == Layer.Counter) > farm.Events.Count(e => e.Layer == Layer.Counter));
    }

    [Fact]
    public void EveryTune_UsesSeveralNoteLengths_AndTheCityPieceHasRests()
    {
        foreach (var profile in MusicProfiles.All)
        {
            var score = Score(profile);
            var lengths = score.Events.Where(e => e.Layer == Layer.Melody).Select(e => e.Duration).Distinct().Count();

            Assert.True(lengths >= 2, $"{profile.Name} has only {lengths} note length(s)");
        }
        // The lonely piano piece breathes: its tune has rests in it.
        Assert.Contains("r:", MusicProfiles.IntroCity.Melody);
    }

    [Fact]
    public void TheWaltz_IsBassThenTwoChords_InThreeBeats()
    {
        var village = Score(MusicProfiles.Village);

        for (int bar = 0; bar < 4; bar++)
        {
            int from = bar * village.TicksPerBar, to = from + village.TicksPerBar;
            var bass = village.Events.Where(e => e.Layer == Layer.Bass && e.Start >= from && e.Start < to).ToList();
            var chords = village.Events.Where(e => e.Layer == Layer.Pad && e.Start >= from && e.Start < to).ToList();

            Assert.Single(bass);                  // one bass note, on beat one
            Assert.Equal(6, chords.Count);        // two chords of three notes: beats two and three
            Assert.InRange(bass[0].Start - from, 0, 3);
        }
        Assert.Equal(3, village.BeatsPerBar);
    }

    [Fact]
    public void TheJig_StompsOnItsTwoBeats_InSixEight()
    {
        var market = Score(MusicProfiles.Market);

        Assert.Equal(2, market.BeatsPerBar);
        for (int bar = 0; bar < 4; bar++)
        {
            int from = bar * market.TicksPerBar, to = from + market.TicksPerBar;
            var stomps = market.Events.Where(e => e.Layer == Layer.Pulse && e.Patch == 5 && e.Start >= from && e.Start < to).ToList();
            Assert.Equal(2, stomps.Count);
            Assert.Equal([0, 3 * (MusicScore.TicksPerBeat / 3)], stomps.Select(e => e.Start - from));
            Assert.All(stomps, s => Assert.InRange((int)s.Midi, 30, 50)); // a low knock, not a hiss
        }
    }

    [Fact]
    public void TheFarm_FingerpicksEightNotesABar_OverAWalkingBass()
    {
        var farm = Score(MusicProfiles.Farm);

        for (int bar = 0; bar < 4; bar++)
        {
            int from = bar * farm.TicksPerBar, to = from + farm.TicksPerBar;
            Assert.Equal(8, farm.Events.Count(e => e.Layer == Layer.Pad && e.Start >= from && e.Start < to));
            Assert.Equal(2, farm.Events.Count(e => e.Layer == Layer.Bass && e.Start >= from && e.Start < to));
        }
    }

    [Fact]
    public void TheMinorKey_SoundsAMinorTriad()
    {
        var city = Score(MusicProfiles.IntroCity);
        var firstBar = city.Events.Where(e => e.Layer == Layer.Pad && e.Start < city.TicksPerBar).Select(e => ((int)e.Midi - 57 + 120) % 12).ToHashSet();

        Assert.Equal(new HashSet<int> { 0, 7, 3 }, firstBar); // A, E and C: A minor
    }

    [Fact]
    public void TheCounterInstrument_JoinsWhereTheProfileSaysAndNowhereElse()
    {
        var farm = Score(MusicProfiles.Farm);
        var village = Score(MusicProfiles.Village);
        var finale = Score(MusicProfiles.Finale);
        var evening = Score(MusicProfiles.Evening);

        int BarOf(MusicScore s, NoteEvent e) => e.Start / s.TicksPerBar;
        Assert.All(farm.Events.Where(e => e.Layer == Layer.Counter), e => Assert.Contains(BarOf(farm, e), new[] { 8, 9, 10, 11, 15 }));
        Assert.All(village.Events.Where(e => e.Layer == Layer.Counter), e => Assert.InRange(BarOf(village, e), 16, 31)); // the second time round
        Assert.Equal(16, finale.Events.Where(e => e.Layer == Layer.Counter).Select(e => BarOf(finale, e)).Distinct().Count());
        Assert.DoesNotContain(evening.Events, e => e.Layer == Layer.Counter);
    }

    [Fact]
    public void OnlyTheLullaby_PlaysWithoutPercussion()
    {
        foreach (var profile in MusicProfiles.All)
        {
            var score = Score(profile);
            Assert.Equal(profile.Percussion, score.Events.Any(e => e.Layer == Layer.Pulse));
        }
        Assert.Equal([MusicPlace.Evening], MusicProfiles.All.Where(p => !p.Percussion).Select(p => p.Place));
    }

    [Fact]
    public void LayerTargets_BringInTheStrandsThePlaceUses()
    {
        var farm = Composer.LayerTargets(MusicProfiles.Farm);
        var evening = Composer.LayerTargets(MusicProfiles.Evening);

        Assert.Equal(MusicScore.LayerCount, farm.Length);
        Assert.True(farm[(int)Layer.Pulse] > 0f && farm[(int)Layer.Counter] > 0f && farm[(int)Layer.Melody] > 0f);
        Assert.Equal(0f, evening[(int)Layer.Pulse]);
        Assert.Equal(0f, evening[(int)Layer.Counter]);
    }

    [Fact]
    public void BadTunes_AreRefusedByName()
    {
        Assert.Throws<FormatException>(() => Composer.ParseMelody("9:2"));
        Assert.Throws<FormatException>(() => Composer.ParseMelody("3"));
        Assert.Throws<FormatException>(() => Composer.ParseMelody("3:0"));
        Assert.Throws<FormatException>(() => Composer.ParseChords("I IX"));
    }
}

public class SfxTests
{
    [Fact]
    public void EverySoundHasACue()
    {
        foreach (Sound sound in Enum.GetValues<Sound>())
        {
            var cue = Sfx.For(sound);
            Assert.NotEmpty(cue.Notes);
            Assert.True(cue.TotalMs is > 20 and < 1500, $"{sound} lasts {cue.TotalMs} ms");
        }
        Assert.Equal(16, Enum.GetValues<Sound>().Length);
    }

    [Fact]
    public void KeyShift_NeverMovesMoreThanHalfAnOctave_AndIsZeroInC()
    {
        Assert.Equal(0f, Sfx.KeyShift(60));
        foreach (var p in MusicProfiles.All) Assert.InRange(Sfx.KeyShift(p.RootMidi), -6f, 6f);
        for (int root = 48; root < 72; root++) Assert.InRange(Sfx.KeyShift(root), -6f, 6f);
    }

    [Fact]
    public void EveryCue_RendersAudible_Finite_AndWellUnderTheLimit()
    {
        foreach (Sound sound in Enum.GetValues<Sound>())
        {
            var samples = OfflineRenderer.RenderCue(Sfx.For(sound));

            Assert.All(samples, s => Assert.True(float.IsFinite(s)));
            float peak = samples.Max(MathF.Abs);
            Assert.InRange(peak, 0.01f, 0.95f);
        }
    }

    [Fact]
    public void ErrorIsASoftLowTone_NotAHighBuzz()
    {
        var error = Sfx.For(Sound.Error);

        Assert.All(error.Notes, n => Assert.True(n.Midi < 60f));
        Assert.All(error.Notes, n => Assert.True(n.Velocity <= 0.45f));
    }
}

public class GameAudioTests
{
    private static float Rms(float[] samples, int from = 0)
    {
        double sum = 0;
        int n = 0;
        for (int i = from; i < samples.Length; i++) { sum += samples[i] * samples[i]; n++; }
        return n == 0 ? 0f : (float)Math.Sqrt(sum / n);
    }

    private static float[] RenderMusic(IAudioSettings settings, bool dialogue = false, double seconds = 4)
    {
        var audio = new GameAudio(new NullAudioOutput(), settings);
        audio.Start();
        audio.SetPlace(MusicPlace.Farm);
        return OfflineRenderer.Render(audio.Engine, seconds, dialogue ? [new OfflineRenderer.Step(0.0, _ => audio.SetDialogue(true))] : null);
    }

    [Fact]
    public void ThePlaceChanges_OnlyWhenItIsANewPlace()
    {
        var audio = new GameAudio(new NullAudioOutput(), new FixedAudioSettings());
        audio.Start();

        audio.SetPlace(MusicPlace.Farm);
        audio.SetPlace(MusicPlace.Farm);
        Assert.Equal(MusicPlace.Farm, audio.Place);
        audio.SetPlace(MusicPlace.Market);

        Assert.Equal(MusicPlace.Market, audio.Place);
    }

    [Fact]
    public void Music_IsAudible_WhenOn_AndSilent_WhenOff()
    {
        float on = Rms(RenderMusic(new FixedAudioSettings(Music: true)), 44100);
        float off = Rms(RenderMusic(new FixedAudioSettings(Music: false)), 44100);

        Assert.True(on > 0.002f, $"on = {on}");
        Assert.True(off < on * 0.05f, $"off = {off}, on = {on}");
    }

    [Fact]
    public void TheMusicVolume_ScalesTheLoudness()
    {
        float loud = Rms(RenderMusic(new FixedAudioSettings(MusicVolume: 100)), 44100);
        float quiet = Rms(RenderMusic(new FixedAudioSettings(MusicVolume: 30)), 44100);

        Assert.True(quiet < loud * 0.6f, $"quiet {quiet}, loud {loud}");
    }

    [Fact]
    public void Dialogue_StepsTheMusicBack()
    {
        float normal = Rms(RenderMusic(new FixedAudioSettings(), dialogue: false), 88200);
        float ducked = Rms(RenderMusic(new FixedAudioSettings(), dialogue: true), 88200);

        Assert.True(ducked < normal * 0.9f, $"ducked {ducked}, normal {normal}");
        Assert.True(ducked > normal * 0.3f, "it should step back, not vanish");
        Assert.Equal(0.62f, GameAudio.DialogueDuck);
    }

    [Fact]
    public void SoundEffects_PlayOnlyWhenSwitchedOn()
    {
        var on = new GameAudio(new NullAudioOutput(), new FixedAudioSettings(SoundEffects: true));
        var off = new GameAudio(new NullAudioOutput(), new FixedAudioSettings(SoundEffects: false));
        foreach (var a in new[] { on, off }) a.Start();

        on.Play(Sound.Coins);
        off.Play(Sound.Coins);
        OfflineRenderer.Render(on.Engine, 0.5);
        OfflineRenderer.Render(off.Engine, 0.5);

        Assert.True(on.Engine.CuesPlayed >= 1);
        Assert.Equal(0, off.Engine.CuesPlayed);
    }

    [Fact]
    public void WhenTheDeviceFails_StartSaysSo_AndNothingElseThrows()
    {
        var output = new NullAudioOutput { CanStart = false };
        var audio = new GameAudio(output, new FixedAudioSettings());

        Assert.False(audio.Start());
        audio.SetPlace(MusicPlace.Farm);
        audio.Play(Sound.Tap);
        audio.SetDialogue(true);
        audio.ApplySettings();
        audio.Pause();
        audio.Resume();
        audio.Dispose();
        audio.Play(Sound.Tap); // after dispose: still quiet, never a crash
    }

    [Fact]
    public void AudioFocus_IsOnlyHeld_WhileTheMusicCanBeHeard()
    {
        var output = new NullAudioOutput();
        var audio = new GameAudio(output, new FixedAudioSettings(Music: true));
        audio.Start();
        Assert.True(output.HoldsFocus);

        var muted = new NullAudioOutput();
        var quiet = new GameAudio(muted, new FixedAudioSettings(Music: false));
        quiet.Start();
        Assert.False(muted.HoldsFocus); // the player's own music keeps playing
    }

    [Fact]
    public void AnInterruption_MutesUntilTheAudioIsOursAgain()
    {
        var output = new NullAudioOutput();
        var audio = new GameAudio(output, new FixedAudioSettings());
        audio.Start();
        audio.SetPlace(MusicPlace.Farm);
        var script = new List<OfflineRenderer.Step>
        {
            new(0.5, _ => output.Raise(AudioInterruption.FocusLost)),
            new(3.0, _ => output.Raise(AudioInterruption.FocusGained)),
        };

        var samples = OfflineRenderer.Render(audio.Engine, 6, script);

        float during = Rms(samples[(2 * 44100 * 2)..(3 * 44100 * 2)]);
        float after = Rms(samples[(5 * 44100 * 2)..]);
        Assert.True(during < 0.0005f, $"during = {during}");
        Assert.True(after > 0.002f, $"after = {after}");
    }

    [Fact]
    public void EveryPlace_RendersFiniteMusic_UnderTheLimit()
    {
        foreach (var profile in MusicProfiles.All)
        {
            var audio = new GameAudio(new NullAudioOutput(), new FixedAudioSettings());
            audio.Start();
            audio.SetPlace(profile.Place);

            var samples = OfflineRenderer.Render(audio.Engine, 6);

            Assert.All(samples, s => Assert.True(float.IsFinite(s)));
            Assert.InRange(samples.Max(MathF.Abs), 0.01f, 1.0f);
            Assert.True(audio.Engine.ActiveVoices <= AudioEngine.VoiceLimit);
        }
    }
}
