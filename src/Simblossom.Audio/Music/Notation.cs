using System.Globalization;
using System.Text.RegularExpressions;

namespace Simblossom.Audio.Music;

/// <summary>One written note: where it starts and how long it lasts in ticks, its pitch and how hard it is played.</summary>
internal readonly record struct Written(int Start, int Ticks, int Midi, int Velocity);

/// <summary>
/// The written form of a tune. Bars are separated by <c>|</c> and must add up. A note is a pitch and a length in units
/// (<c>G4:2</c>; one unit if not said), <c>r</c> is a rest, <c>_</c> holds the last note on, <c>[C4 E4 G4]</c> sounds notes
/// together, <c>{A4}G4</c> puts a grace note before the beat, <c>!</c> accents, <c>'</c> cuts short, and <c>pp p mp mf f ff</c>
/// set how hard everything after them is played.
/// </summary>
internal static partial class Notation
{
    private const int GraceTicks = 12;

    [GeneratedRegex(@"\G\s*(?:(?<dyn>pp|ff|mp|mf|p|f)(?=\s|$)|(?:\{(?<grace>[^}]*)\})?(?<body>\[[^\]]*\]|r|_|[A-G][#b]?\d)(?::(?<len>\d+(?:\.\d+)?))?(?<mark>[!']*)(?=\s|$))")]
    private static partial Regex Token();

    public static (IReadOnlyList<Written> Notes, int Bars) Read(string text, int unitTicks, int barTicks)
    {
        var notes = new List<Written>();
        var sounding = new List<int>(); // indexes of the notes a tie would hold on
        int velocity = 82;
        var bars = text.Trim().Trim('|').Split('|');

        for (int bar = 0; bar < bars.Length; bar++)
        {
            string line = bars[bar].Trim();
            int at = bar * barTicks;
            int end = at + barTicks;
            int read = 0;
            while (read < line.Length)
            {
                var m = Token().Match(line, read);
                if (!m.Success) throw Mistake(bar, $"cannot read '{line[read..].Trim()}'");
                read = m.Index + m.Length;

                if (m.Groups["dyn"].Success)
                {
                    velocity = Dynamic(m.Groups["dyn"].Value);
                    continue;
                }

                float units = m.Groups["len"].Success ? float.Parse(m.Groups["len"].Value, CultureInfo.InvariantCulture) : 1f;
                int ticks = (int)MathF.Round(units * unitTicks);
                string body = m.Groups["body"].Value;
                string mark = m.Groups["mark"].Value;

                if (body == "_")
                {
                    foreach (int i in sounding) notes[i] = notes[i] with { Ticks = at + ticks - notes[i].Start };
                }
                else
                {
                    sounding.Clear();
                    if (body != "r")
                    {
                        int hard = Math.Min(127, velocity + (mark.Contains('!') ? 14 : 0));
                        int length = mark.Contains('\'') ? Math.Max(1, ticks / 2) : ticks;
                        if (m.Groups["grace"].Success)
                            notes.Add(new Written(Math.Max(0, at - GraceTicks), GraceTicks, Pitch(m.Groups["grace"].Value, bar), Math.Max(1, hard - 18)));
                        foreach (var name in body.Trim('[', ']').Split(' ', StringSplitOptions.RemoveEmptyEntries))
                        {
                            sounding.Add(notes.Count);
                            notes.Add(new Written(at, length, Pitch(name, bar), hard));
                        }
                    }
                }
                at += ticks;
            }
            if (at != end) throw Mistake(bar, $"is {(at - (end - barTicks)) / (float)unitTicks} units long, not {barTicks / unitTicks}");
        }
        return (notes, bars.Length);
    }

    private static FormatException Mistake(int bar, string what) => new($"bar {bar + 1}: {what}");

    private static int Dynamic(string mark) => mark switch
    {
        "pp" => 44,
        "p" => 58,
        "mp" => 70,
        "mf" => 82,
        "f" => 96,
        _ => 110,
    };

    private static int Pitch(string name, int bar)
    {
        if (name.Length < 2 || !char.IsAsciiDigit(name[^1]) || Chord.ClassOf(name[..^1]) is not { } cls) throw Mistake(bar, $"'{name}' is not a note");
        return 12 * (name[^1] - '0' + 1) + cls;
    }
}

/// <summary>A chord symbol such as <c>G</c>, <c>Em7</c>, <c>Cadd9</c> or <c>D/F#</c>: its pitch classes and its bass.</summary>
internal sealed class Chord
{
    private Chord(string symbol, int[] classes, int bass)
    {
        Symbol = symbol;
        Classes = classes;
        Bass = bass;
    }

    public string Symbol { get; }

    /// <summary>Pitch classes (0 = C), root first.</summary>
    public int[] Classes { get; }

    public int Bass { get; }

    public int Root => Classes[0];

    public static int? ClassOf(string name)
    {
        if (name.Length == 0) return null;
        int cls = name[0] switch { 'C' => 0, 'D' => 2, 'E' => 4, 'F' => 5, 'G' => 7, 'A' => 9, 'B' => 11, _ => -1 };
        if (cls < 0) return null;
        return name[1..] switch { "" => cls, "#" => (cls + 1) % 12, "b" => (cls + 11) % 12, _ => null };
    }

    public static Chord Parse(string symbol)
    {
        var parts = symbol.Split('/');
        string head = parts[0];
        int split = head.Length > 1 && head[1] is '#' or 'b' ? 2 : 1;
        if (head.Length == 0 || ClassOf(head[..split]) is not { } root) throw new FormatException($"'{symbol}' is not a chord");

        int[] intervals = head[split..] switch
        {
            "" => [0, 4, 7],
            "m" => [0, 3, 7],
            "7" => [0, 4, 7, 10],
            "maj7" => [0, 4, 7, 11],
            "m7" => [0, 3, 7, 10],
            "6" => [0, 4, 7, 9],
            "m6" => [0, 3, 7, 9],
            "sus2" => [0, 2, 7],
            "sus4" => [0, 5, 7],
            "7sus4" => [0, 5, 7, 10],
            "add9" => [0, 4, 7, 2],
            "madd9" => [0, 3, 7, 2],
            "9" => [0, 4, 7, 10, 2],
            "maj9" => [0, 4, 7, 11, 2],
            "m9" => [0, 3, 7, 10, 2],
            "dim" => [0, 3, 6],
            _ => throw new FormatException($"'{symbol}' is not a chord"),
        };

        int bass = parts.Length > 1 ? ClassOf(parts[1]) ?? throw new FormatException($"'{symbol}' has no such bass note") : root;
        return new Chord(symbol, intervals.Select(i => (root + i) % 12).ToArray(), bass);
    }

    /// <summary>The chord's notes going up from <paramref name="from"/>.</summary>
    public int[] Tones(int from, int count)
    {
        var tones = new int[count];
        int midi = from;
        for (int i = 0; i < count; midi++)
            if (Classes.Contains(midi % 12)) tones[i++] = midi;
        return tones;
    }

    /// <summary>The bass note at or above <paramref name="low"/>.</summary>
    public int BassFrom(int low) => low + ((Bass - low) % 12 + 12) % 12;

    /// <summary>The chord note nearest to <paramref name="midi"/>.</summary>
    public int Nearest(int midi)
    {
        for (int d = 0; d < 12; d++)
        {
            if (Classes.Contains((midi - d) % 12)) return midi - d;
            if (Classes.Contains((midi + d) % 12)) return midi + d;
        }
        return midi;
    }
}
