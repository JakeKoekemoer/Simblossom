# Audio (short)

The music is played on sampled instruments: MeltySynth (MIT) reading the GeneralUser GS SoundFont (see `THIRD-PARTY-NOTICES.md`).
The sound effects, ambience and character voices are still calculated by the game's own synthesiser. If the SoundFont cannot be
read, that synthesiser plays the music too, with a stand-in patch for each instrument.

## The soundtrack (P27)

Nine pieces, each two to three minutes before it comes round, each in `src/Simblossom.Audio/Music/`.

| Place | Piece | Key and time | Tempo | Instruments |
|---|---|---|---|---|
| Farm, spring | Morning Dew | G major, 4/4 | 92 | recorder (as tin whistle), fiddle, nylon guitar, double bass, harp, cello, strings, shaker |
| Farm, summer | Long Afternoon | D major, 4/4 | 104 | fiddle, flute, steel guitar, banjo, double bass, hand drums |
| Farm, autumn | Falling Leaves | E dorian, 3/4 | 96 | clarinet, accordion, cello, nylon guitar, double bass |
| Farm, winter | Quiet Snow | C major, 4/4 | 72 | celesta, flute, harp, piano, soft strings |
| Village | Market Lane Waltz | D major, 3/4 | 112 | accordion, fiddle, guitar, double bass |
| Market | Saturday Jig | A major, 6/8 | 112 | fiddle, recorder, steel guitar, double bass, hand drum, tambourine |
| Evening | Lullaby for the Field | F major, 3/4 | 58 | piano, cello, harp, soft strings |
| Intro city | The Last Commute | A minor, 4/4 | 66 | piano, clarinet, soft strings |
| Finale | A Different Kind of Success | G major, 4/4 | 84 | piano, oboe, flute, harp, strings, cello |

The four farm pieces open on the same four-note figure (autumn bends it into its mode), and the finale is the spring tune again,
so the game ends on the melody it started with. The intro's first page is the farm in spring.

### Writing and changing a piece

A piece is a `Song`: instruments, then sections one after another, each with its chords. A tune is plain text
(`G4:2 {A4}B4:6 | r:4 D5:4`: pitch and length in units, bars checked); accompaniments are worked out from the chords
(`Pick`, `Strum`, `Roll`, `Waltz`, `WaltzBass`, `Jig`, `Bass`, `Pad`, `Arpeggio`, `Beat`). `Song.Build` adds what a player would:
small differences in timing and strength, accents, a swell over each phrase, vibrato, the sustain pedal. It is seeded, so a piece
is the same every time.

To hear them on the PC (WAV files in `artifacts/music/`):

```powershell
.\scripts\audio\render-previews.ps1
```

The game's season picks the farm piece (`GameAudio.SetSeason`). The sound numbers in Settings (speed, key, echo) still work; the
farm's three change all four seasons in proportion. The little sounds and chimes follow the key and mode of the piece playing.

### Sound effects

The effects that are notes (taps, panels, harvest, coins, errors, notices, fishing catches, cooking, stars, the bell-flowers and
wind chime) are played on marimba, harp, kalimba, glockenspiel, celesta and vibraphone, by a second small band on the effects
volume. Each cue keeps its synthesiser version for when there is no SoundFont. Noise, animal and water sounds are unchanged.

`Composer` and the written tunes in `MusicProfiles` are the previous soundtrack. The game no longer plays them (a profile still
gives each place its standard speed and key, its echo and its ambience); only tests use `Composer`.

**Checks:** `PieceTests` hold every piece to its length, its instruments being in the SoundFont and in their ranges, every part
being audible in the game, a clean join where it loops, a sensible level without clipping, and the chimes being in key. They cannot
tell whether it is pleasant: that is what the previews are for.

## Character voices (rebuilt 13 Nov)

Every line of dialogue is voiced. There are no recordings and no speech engine: the same library that makes the tones makes the voices.

**The first version (12 Nov) was a garbled mess**, in the owner's words. It tried to imitate speech: a buzzing pulse through ringing
filters, with bursts and hisses of noise for the consonants, at more than ten syllables a second. It has been replaced.

**The second version is a sing-song babble**, the kind cosy games use: every syllable of the text becomes one soft, clear note, so a
line sounds like someone humming the shape of the sentence. You cannot make out words; they are on screen.

How a line becomes sound (`Speech.cs`, calculated off the main thread and kept for next time):

1. The text is cut into words and syllables. A comma is a short pause, a full stop a longer one. A question lifts over its last
   syllable, a statement falls, an exclamation jumps up; the line drifts gently downwards as it goes.
2. Each syllable is one note made only of pure tones (the harmonics of its pitch, like every instrument in the music). The vowel
   decides which harmonics are strong, so an "ee" is bright and an "oh" is dark, and it nudges the pitch: an "ee" sits higher than an "oo".
3. A consonant is a short dip in loudness, deep for a "p" or a "t", shallow and dull for an "m" or an "l". It is never a hiss or a click.
   There is no noise source anywhere in the voice, and nothing that can ring.
4. Pitch, loudness and tone colour always glide to their next value, so nothing jumps. The pace is calm: about six or seven syllables
   a second. A line is capped at twenty-eight syllables and trails off.

A voice is one line of numbers in `Voices`: pitch, how far the pitch moves, brightness, hollowness (a woody tone), speed, vibrato,
expression and softness.

| Voice | Pitch | Speed | Character |
|---|---|---|---|
| Shopkeeper | 140 Hz | 0.90 | warm, low, unhurried |
| Cafe owner | 250 Hz | 1.00 | bright, with a lilt |
| School cook | 215 Hz | 1.25 | quick and crisp |
| Care worker | 235 Hz | 0.84 | soft, slow, mellow |
| Delivery driver | 125 Hz | 1.12 | low, clear, brisk |
| Neighbouring grower | 155 Hz | 0.80 | slow, woody, wavering |
| Market regular | 200 Hz | 1.05 | bright, very expressive |
| Farmer (woman / non-binary / man) | 225 / 180 / 135 Hz | 1.00 | follows the face chosen in the creator |

The narrator and letters have no voice. In a story scene the neighbour voices each line; the farmer's thoughts and the option the
player picks are voiced in the farmer's voice (a little softer), and a neighbour's reply waits until the farmer has finished. Resident
chats and the shopkeeper speak when they open and each time you press Chat or give a gift. Leaving the screen, pressing Next or closing
the scene fades the voice out at once.

**Mixing:** voices are a fourth channel with their own level, apart from the music and the sound effects, and they do not step back
when the dialogue ducks the music. Settings has "Character voices" and "Voices volume" (default on, 80). Turning voices off mid-line
silences it.

**Checks:** `SpeechTests` measure what the synthesis claims: each voice sits at its pitch and a question ends higher than a statement
(autocorrelation); an "i" is brighter than an "o", a bright voice has stronger upper harmonics, a hollow one weaker even harmonics
(spectral energy); a brisk cook is quicker than the slow care worker and commas pause. The new ones are about being clean: every
sounding moment of every voice is a clearly pitched tone (never noise), almost nothing sounds above 5.5 kHz (no hiss), no sample jumps
out of line with its neighbours (no clicks), and every voice speaks at four to nine syllables a second (no gabble).
`VoiceEngineTests` run the lines through the mixer. On the emulator the old `P16-voices.ps1` check (removed Dec 2026, not yet replaced: see `docs/testing/E2E.md` §8) proved the voice engine is
asked, plays and obeys in chats and scenes.

I cannot listen to it. Those checks prove it is clean and calm; they cannot prove it is pleasant. Please listen and tell me which
voices to change.
