using System.Collections;

namespace Simblossom.Rendering.Svg;

/// <summary>
/// A colour swap that turns every colour into one ink colour: the shape of something not yet discovered (an unlearned
/// dish, Appendix D "Kitchen"). The approved art is not changed.
/// </summary>
public sealed class Silhouette(SvgColor ink) : IReadOnlyDictionary<SvgColor, SvgColor>
{
    /// <summary>The ink the kitchen screen uses.</summary>
    public static Silhouette Ink { get; } = new(new SvgColor(0x4A, 0x37, 0x2B));

    public SvgColor this[SvgColor key] => ink;

    public bool TryGetValue(SvgColor key, out SvgColor value)
    {
        value = ink;
        return true;
    }

    public bool ContainsKey(SvgColor key) => true;

    // The compiler only looks colours up; the set of keys is "every colour", which is never listed.
    public int Count => 0;
    public IEnumerable<SvgColor> Keys => [];
    public IEnumerable<SvgColor> Values => [];
    public IEnumerator<KeyValuePair<SvgColor, SvgColor>> GetEnumerator() => Enumerable.Empty<KeyValuePair<SvgColor, SvgColor>>().GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
