namespace Simblossom.Rendering.Assets;

/// <summary>
/// P30.6 (Finding 2c): reading a file out of the package without wasting memory. A <see cref="MemoryStream"/> with no starting size doubles as
/// it grows, so a 32 MB SoundFont passed through 16 and 32 MB buffers and cost about three times its size. When the length is known, the bytes
/// go straight into one array of exactly that size.
/// </summary>
public static class AssetStreams
{
    /// <summary>
    /// Everything in <paramref name="source"/>, which is <paramref name="expectedLength"/> bytes long (or -1 when that is not known: the bytes are
    /// then collected as they arrive). A stream that ends early is an error; one that has more than was said still gives all of it.
    /// </summary>
    public static byte[] ReadAll(Stream source, long expectedLength)
    {
        if (expectedLength < 0 || expectedLength > Array.MaxLength) return CopyAll(source);

        var bytes = new byte[expectedLength];
        int filled = 0;
        while (filled < bytes.Length)
        {
            int n = source.Read(bytes, filled, bytes.Length - filled);
            if (n == 0) throw new EndOfStreamException($"The stream ended after {filled:N0} of {expectedLength:N0} bytes.");
            filled += n;
        }

        int next = source.ReadByte();
        if (next < 0) return bytes;

        // More than it said: keep it all (rare, and never the big files, whose length comes from the package itself).
        using var rest = new MemoryStream();
        rest.WriteByte((byte)next);
        source.CopyTo(rest);
        var all = new byte[bytes.Length + rest.Length];
        Buffer.BlockCopy(bytes, 0, all, 0, bytes.Length);
        rest.Position = 0;
        rest.ReadExactly(all, bytes.Length, (int)rest.Length);
        return all;
    }

    private static byte[] CopyAll(Stream source)
    {
        using var copy = new MemoryStream();
        source.CopyTo(copy);
        return copy.ToArray();
    }
}
