using Simblossom.Rendering.Assets;

namespace Simblossom.Rendering.Tests.Assets;

/// <summary>
/// P30.6 (Finding 2c): the SoundFont (32 MB) was copied into a MemoryStream with no starting size, which doubles as it grows, so loading it
/// allocated about three times its size. When the length is known the bytes go into one array of exactly that size.
/// </summary>
public class AssetStreamsTests
{
    /// <summary>Like an Android AssetManager stream: not seekable, no length, and it hands over a few bytes at a time.</summary>
    private sealed class DribbleStream(byte[] data, int chunk) : Stream
    {
        private int _at;
        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => _at; set => throw new NotSupportedException(); }
        public override void Flush() { }
        public override int Read(byte[] buffer, int offset, int count)
        {
            int n = Math.Min(Math.Min(count, chunk), data.Length - _at);
            Array.Copy(data, _at, buffer, offset, n);
            _at += n;
            return n;
        }
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }

    private static byte[] Sample(int length)
    {
        var bytes = new byte[length];
        new Random(7).NextBytes(bytes);
        return bytes;
    }

    [Fact]
    public void KnownLength_GivesTheBytes_InAnArrayOfExactlyThatSize()
    {
        var data = Sample(100_000);
        var result = AssetStreams.ReadAll(new DribbleStream(data, 4096), data.Length);

        Assert.Equal(data.Length, result.Length);
        Assert.Equal(data, result);
    }

    [Fact]
    public void KnownLength_ReadsAStreamThatAnswersInTinyPieces()
    {
        var data = Sample(5_000);
        Assert.Equal(data, AssetStreams.ReadAll(new DribbleStream(data, 7), data.Length));
    }

    [Fact]
    public void UnknownLength_StillReadsEverything()
    {
        var data = Sample(70_001);
        Assert.Equal(data, AssetStreams.ReadAll(new DribbleStream(data, 4096), -1));
    }

    [Fact]
    public void LongerThanSaid_KeepsEverything()
    {
        var data = Sample(10_000);
        Assert.Equal(data, AssetStreams.ReadAll(new DribbleStream(data, 512), 6_000));
    }

    [Fact]
    public void ShorterThanSaid_IsAnErrorNotAHalfFilledArray()
    {
        var data = Sample(1_000);
        Assert.Throws<EndOfStreamException>(() => AssetStreams.ReadAll(new DribbleStream(data, 512), 5_000));
    }

    [Fact]
    public void EmptyStream_GivesAnEmptyArray()
    {
        Assert.Empty(AssetStreams.ReadAll(new DribbleStream([], 16), 0));
        Assert.Empty(AssetStreams.ReadAll(new DribbleStream([], 16), -1));
    }

    [Fact]
    public void KnownLength_AllocatesAboutTheFileSize_NotThreeTimesIt()
    {
        var data = Sample(8 * 1024 * 1024);
        var stream = new DribbleStream(data, 64 * 1024);

        long before = GC.GetAllocatedBytesForCurrentThread();
        var result = AssetStreams.ReadAll(stream, data.Length);
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.Equal(data.Length, result.Length);
        Assert.True(allocated < data.Length * 1.1, $"allocated {allocated:N0} bytes for {data.Length:N0}");
    }

    [Fact]
    public void TheOldWay_AllocatedMuchMore_ForComparison()
    {
        var data = Sample(8 * 1024 * 1024);
        var stream = new DribbleStream(data, 64 * 1024);

        long before = GC.GetAllocatedBytesForCurrentThread();
        var copy = new MemoryStream();
        stream.CopyTo(copy);
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.True(allocated > data.Length * 1.5, $"allocated {allocated:N0} bytes for {data.Length:N0}");
    }
}
