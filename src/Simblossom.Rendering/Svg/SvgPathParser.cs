using System.Globalization;
using System.Numerics;

namespace Simblossom.Rendering.Svg;

/// <summary>
/// Our own SVG path-data reader (SPEC §3.4, Appendix E3). Handles M L H V C S Q T A Z in both cases, implicit
/// repeats, numbers packed without separators, and arc flags written as single digits ("a5 5 0 015 5").
/// The result is absolute segments with arcs already turned into cubics. Unknown commands throw: nothing is skipped silently.
/// </summary>
public static class SvgPathParser
{
    public static List<PathSegment> Parse(string d)
    {
        var output = new List<PathSegment>();
        if (string.IsNullOrWhiteSpace(d)) return output;

        var reader = new Reader(d);
        Vector2 current = default, subpathStart = default, lastControl = default;
        char command = '\0', previous = '\0';

        while (true)
        {
            reader.SkipSeparators();
            if (reader.AtEnd) break;

            char c = reader.Peek();
            if (char.IsLetter(c) && c != 'e' && c != 'E')
            {
                command = c;
                reader.Advance();
                if (output.Count == 0 && command != 'M' && command != 'm')
                    throw new FormatException($"Path data must start with a move command, not '{command}'.");
            }
            else if (command == '\0')
            {
                throw new FormatException("Path data must start with a move command.");
            }
            else if (command is 'Z' or 'z')
            {
                throw new FormatException($"Unexpected number after close path at position {reader.Position}.");
            }
            else if (command == 'M') command = 'L'; // implicit repeat after a move is a line
            else if (command == 'm') command = 'l';

            bool relative = char.IsLower(command);
            Vector2 origin = relative ? current : default;

            switch (char.ToUpperInvariant(command))
            {
                case 'M':
                {
                    current = origin + reader.ReadPoint();
                    subpathStart = current;
                    output.Add(PathSegment.Move(current));
                    break;
                }
                case 'L':
                {
                    current = origin + reader.ReadPoint();
                    output.Add(PathSegment.Line(current));
                    break;
                }
                case 'H':
                {
                    float x = reader.ReadNumber();
                    current = new Vector2(relative ? current.X + x : x, current.Y);
                    output.Add(PathSegment.Line(current));
                    break;
                }
                case 'V':
                {
                    float y = reader.ReadNumber();
                    current = new Vector2(current.X, relative ? current.Y + y : y);
                    output.Add(PathSegment.Line(current));
                    break;
                }
                case 'Q':
                {
                    Vector2 control = origin + reader.ReadPoint();
                    Vector2 end = origin + reader.ReadPoint();
                    output.Add(PathSegment.Quad(control, end));
                    lastControl = control;
                    current = end;
                    break;
                }
                case 'T':
                {
                    Vector2 control = previous is 'Q' or 'T' ? 2 * current - lastControl : current;
                    Vector2 end = origin + reader.ReadPoint();
                    output.Add(PathSegment.Quad(control, end));
                    lastControl = control;
                    current = end;
                    break;
                }
                case 'C':
                {
                    Vector2 c1 = origin + reader.ReadPoint();
                    Vector2 c2 = origin + reader.ReadPoint();
                    Vector2 end = origin + reader.ReadPoint();
                    output.Add(PathSegment.Cubic(c1, c2, end));
                    lastControl = c2;
                    current = end;
                    break;
                }
                case 'S':
                {
                    Vector2 c1 = previous is 'C' or 'S' ? 2 * current - lastControl : current;
                    Vector2 c2 = origin + reader.ReadPoint();
                    Vector2 end = origin + reader.ReadPoint();
                    output.Add(PathSegment.Cubic(c1, c2, end));
                    lastControl = c2;
                    current = end;
                    break;
                }
                case 'A':
                {
                    float rx = reader.ReadNumber();
                    float ry = reader.ReadNumber();
                    float rotation = reader.ReadNumber();
                    bool largeArc = reader.ReadFlag();
                    bool sweep = reader.ReadFlag();
                    Vector2 end = origin + reader.ReadPoint();
                    ArcConverter.Append(output, current, rx, ry, rotation, largeArc, sweep, end);
                    current = end;
                    break;
                }
                case 'Z':
                {
                    output.Add(PathSegment.ClosePath);
                    current = subpathStart;
                    break;
                }
                default:
                    throw new FormatException($"Unknown path command '{command}' at position {reader.Position}.");
            }

            previous = char.ToUpperInvariant(command);
        }

        return output;
    }

    private ref struct Reader(string text)
    {
        private readonly ReadOnlySpan<char> _text = text;
        private int _pos = 0;

        public readonly int Position => _pos;

        public readonly bool AtEnd => _pos >= _text.Length;

        public readonly char Peek() => _text[_pos];

        public void Advance() => _pos++;

        public void SkipSeparators()
        {
            while (_pos < _text.Length && (char.IsWhiteSpace(_text[_pos]) || _text[_pos] == ',')) _pos++;
        }

        public Vector2 ReadPoint()
        {
            float x = ReadNumber();
            float y = ReadNumber();
            return new Vector2(x, y);
        }

        /// <summary>An arc flag is exactly one character, 0 or 1, and may be glued to what follows.</summary>
        public bool ReadFlag()
        {
            SkipSeparators();
            if (AtEnd) throw new FormatException("Path data ended inside an arc command.");
            char c = _text[_pos];
            if (c != '0' && c != '1') throw new FormatException($"Arc flag must be 0 or 1, found '{c}' at position {_pos}.");
            _pos++;
            return c == '1';
        }

        public float ReadNumber()
        {
            SkipSeparators();
            int start = _pos;
            if (_pos < _text.Length && (_text[_pos] == '-' || _text[_pos] == '+')) _pos++;

            bool digits = false, dot = false;
            while (_pos < _text.Length)
            {
                char c = _text[_pos];
                if (char.IsAsciiDigit(c)) { digits = true; _pos++; }
                else if (c == '.' && !dot) { dot = true; _pos++; }
                else break;
            }

            if (digits && _pos < _text.Length && (_text[_pos] == 'e' || _text[_pos] == 'E'))
            {
                int mark = _pos;
                _pos++;
                if (_pos < _text.Length && (_text[_pos] == '-' || _text[_pos] == '+')) _pos++;
                int expStart = _pos;
                while (_pos < _text.Length && char.IsAsciiDigit(_text[_pos])) _pos++;
                if (_pos == expStart) _pos = mark; // not an exponent after all
            }

            if (!digits)
            {
                string found = start < _text.Length ? _text[start].ToString() : "end of data";
                throw new FormatException($"Expected a number at position {start}, found '{found}'.");
            }

            return float.Parse(_text[start.._pos], NumberStyles.Float, CultureInfo.InvariantCulture);
        }
    }
}
