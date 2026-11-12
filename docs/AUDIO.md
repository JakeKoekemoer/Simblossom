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
