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

## Character voices (added 12 Nov)

Every line of dialogue is spoken. There are no recordings and no speech engine: the same synthesiser library that makes the tones makes
the voices, so what you hear is a made-up murmur, a "Sims-style" babble that follows the shape of the sentence. You can never make out
the words; they are on screen.

**How a line becomes sound** (`Speech.cs`, calculated off the main thread and kept for next time):

1. The text is cut into words and syllables, with a pause after a comma and a longer one after a full stop. A question mark lifts the
   pitch over the last syllables; a full stop lets it fall; an exclamation pushes it up and louder.
2. Each syllable is a vowel with consonants round it. The vowel is a pulse train at the speaker's pitch (a little vibrato and drift)
   run through formant filters, so an "i" is bright, an "o" is dark and an "a" is open. Consonants are short bands of noise
   (a hiss for "s", a burst for "p" and "t", a hum for "m" and "n").
3. A voice is a small profile: pitch, how much the pitch moves, vocal-tract size (formant scale), speed, breathiness, roughness, vibrato,
   how expressive, and nasal. The same line in the same voice is always the same sound.
4. Long lines are capped at forty syllables (a few seconds) so a paragraph never drones; the sound is faded in and out so it never clicks.

| Voice | Pitch | Speed | Character |
|---|---|---|---|
| Shopkeeper | 118 Hz | 0.90 | warm, low, unhurried |
| Cafe owner | 215 Hz | 1.00 | bright, a little fluttery |
| School cook | 185 Hz | 1.28 | quick and clipped |
| Care worker | 205 Hz | 0.84 | soft, slow, breathy |
| Delivery driver | 100 Hz | 1.12 | low, rough, brisk |
| Neighbouring grower | 135 Hz | 0.80 | slow, gravelly, wavering |
| Market regular | 170 Hz | 1.05 | nasal, bright, very expressive |
| Farmer (woman / non-binary / man) | 198 / 158 / 122 Hz | 1.00 | follows the face chosen in the creator |

The narrator and letters have no voice. In a story scene the neighbour speaks each line; the farmer's thoughts and the option the
player picks are spoken in the farmer's voice (a little softer), and a neighbour's reply waits until the farmer has finished. Resident
chats and the shopkeeper speak when they open and each time you press Chat or give a gift. Leaving the screen, pressing Next or closing
the scene fades the voice out at once.

**Mixing:** voices are a fourth channel with their own level, apart from the music and the sound effects, and they do not step back
when the dialogue ducks the music (that is what lets you hear them over it). Settings, "Character voices" and "Voices volume"
(default on, 80). Turning voices off mid-line silences it.

**Checks:** `SpeechTests` measure what the synthesis claims, by autocorrelation (each voice sits at its pitch, a question ends higher
than a statement), by spectral energy (an "i" is brighter than an "o", a smaller vocal tract is brighter, a breathy voice has more hiss)
and by length (a brisk cook is quicker than the slow care worker, commas pause). `VoiceEngineTests` run the lines through the mixer
(audible, finishes, narrator silent, switch and volume obey, a new line takes over, stopping fades without a click). On the emulator
`scripts/ui/checks/P16-voices.ps1` proves the voice engine is asked, plays and obeys in chats and scenes.

I cannot listen to it. Please listen and tell me which voices to change; each is one line of numbers in `Voices` (`Speech.cs`).
