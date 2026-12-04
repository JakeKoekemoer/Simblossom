# Audio (short)

Everything you hear is calculated: no recordings. The synthesiser, mixer, reverb and sequencer in `src/Simblossom.Audio` came from the owner's
PopBlocks project (SPEC 3.9); what is played on it, the music and the voices, is Simblossom's own.

## The soundtrack (changed 12 Nov)

The first soundtrack sounded exactly like PopBlocks: every place was a warm pad, a soft bass and a pentatonic melody that wandered up and down
a step at random over a lot of reverb, with only the key and tempo changed. It is now a countryside folk band playing written tunes.

| Place | Piece | Key and time | Tempo | Lead, band | Feel |
|---|---|---|---|---|---|
| Farm | Morning Dew | G major, 4/4 | 92 | whistle; fingerpicked guitar, upright bass, shaker; a fiddle drone in the middle | easy, outdoors, with birdsong |
| Village | Market Lane Waltz | D major, 3/4 | 112 | fiddle; accordion chords on 2 and 3, bass on 1; a guitar joins the second time round | a waltz |
| Market | Saturday Jig | A major, 6/8 | 112 | fiddle; strummed guitar, bass and fifth, boot stomps, clave; an accordion joins | a jig |
| Evening | Lullaby for the Field | F major, 3/4 | 58 | music box; harp arpeggios, one low bass note a bar | the quietest, no percussion |
| Intro city | The Last Commute | A minor, 4/4 | 66 | felt piano with rests; syncopated left hand, ticking clave | lonely, sparse |
| Finale | A Different Kind of Success | G major, 4/4 | 84 | fiddle plays the Farm's tune; strummed guitar, stomps, shaker, held accordion | the whole band |

Each tune is sixteen bars written out in `MusicProfiles` (scale degrees and lengths, so it can be read and changed): a verse, an answer, a
contrasting middle and the return. The Finale is the Farm's tune again, so the game ends on the melody it started with.
`Composer` turns a profile into a score: the written tune on the lead, the accompaniment for the place's style, the bass, a counter
instrument in the bars the profile names, and hand percussion. The same profile always gives the same score.

New instruments (`Patches`, same synthesiser, different recipes): nylon guitar, fiddle (twelve harmonics, bow rasp, vibrato), accordion
(three reeds a hair apart), tin whistle (a nearly pure tone with breath), upright bass, music box, harp, felt piano, shaker, clave,
boot stomp and a little bird chirp. None of the old PopBlocks pads, bells or plucks plays in the music (a test checks this).

I cannot listen to it: the checks are structural (the tunes repeat and answer, the meters and tempos differ, each style plays what it should,
the Finale plays the Farm's tune) and acoustic (finite, never clipping, sensible levels). Please listen and tell me what to change.
The tunes are plain text, so a note or a chord is a one-line edit.

### Variety (13 Nov)

The owner found the new soundtrack better but still very monotone: one instrument played the tune at one loudness over one pattern,
and the loop came round after sixteen bars. Now every tune plays at least twice before the loop starts again (the Market's jig three
times; only the short city piece once), and the arrangement changes every four bars. A profile's `Arrangement` is one letter per phrase:

| Letter | What happens for those four bars |
|---|---|
| t | the plain tune with the full band |
| q | quiet: no percussion, everyone softer |
| c | the other instrument takes the tune and the lead rests (the fiddle for the whistle, the guitar for the fiddle, a whistle for the music box) |
| h | harmony: the other instrument plays a third below the tune |
| o | ornamented: grace notes on the long notes, played out a little louder |

| Place | Loop | Arrangement |
|---|---|---|
| Farm | 32 bars, 83 s | `t t t t / c h o q`: the fiddle takes the verse, whistle and fiddle in thirds, the whistle ornaments the middle, a quiet close |
| Village | 32 bars, 51 s | `t t q t / c t h o` |
| Market | 48 bars, 51 s | `t t q t / h t c o / t h o q` |
| Evening | 32 bars, 99 s | `t t t t / o c t q` |
| Intro city | 16 bars, 58 s | `t t c q` |
| Finale | 32 bars, 91 s | `t t t t / h o c t` |

Two smaller things happen all the time: each four-bar phrase swells towards its third bar and falls away in the fourth, and in the
four-beat pieces the bass walks up two notes into the next phrase. Tests check each of these (the handed-over tune is the same notes,
the harmony is a third below and in the key, the grace notes leave the tune intact, the quiet phrase has no percussion, the phrase swells,
the bass lands a step below where it is going).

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
`VoiceEngineTests` run the lines through the mixer. On the emulator `scripts/ui/checks/P16-voices.ps1` proves the voice engine is
asked, plays and obeys in chats and scenes.

I cannot listen to it. Those checks prove it is clean and calm; they cannot prove it is pleasant. Please listen and tell me which
voices to change.
