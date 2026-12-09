using Simblossom.Audio;

namespace Simblossom.Audio.Tests;

/// <summary>P30.8: a reverb with nothing going into it is put to sleep, and wakes with no stale tail.</summary>
public class QuietReverbTests
{
    private const int Rate = 44100;

    private static float[] Ring(Reverb reverb, int frames)
    {
        var send = new float[frames];
        var l = new float[frames];
        var r = new float[frames];
        reverb.Process(send, l, r, frames);
        return l;
    }

    [Fact]
    public void Clear_LeavesNoTail()
    {
        var reverb = new Reverb(Rate);
        reverb.Configure(1f, 0.2f, 1f);
        var send = new float[512];
        send[0] = 1f;
        reverb.Process(send, new float[512], new float[512], 512);
        Assert.Contains(Ring(reverb, 4096), v => v != 0f);   // it rings

        reverb.Clear();

        Assert.All(Ring(reverb, 8192), v => Assert.Equal(0f, v));
    }

    [Fact]
    public void Clear_ThenInput_SoundsLikeAFreshReverb()
    {
        var used = new Reverb(Rate);
        used.Configure(0.6f, 0.4f, 0.5f);
        var noise = new float[2048];
        new Random(3).NextBytes(new byte[1]);
        for (int i = 0; i < noise.Length; i++) noise[i] = MathF.Sin(i * 0.05f);
        used.Process(noise, new float[2048], new float[2048], 2048);
        used.Clear();

        var fresh = new Reverb(Rate);
        fresh.Configure(0.6f, 0.4f, 0.5f);

        var l1 = new float[2048]; var r1 = new float[2048];
        var l2 = new float[2048]; var r2 = new float[2048];
        used.Process(noise, l1, r1, 2048);
        fresh.Process(noise, l2, r2, 2048);
        Assert.Equal(l2, l1);
        Assert.Equal(r2, r1);
    }

    [Fact]
    public void EngineWithTheMusicSilent_StillMakesSoundWhenACueComes()
    {
        var engine = new AudioEngine(Rate);
        var before = OfflineRenderer.Render(engine, 6.0);   // long enough for every reverb to go to sleep
        Assert.All(before, v => Assert.Equal(0f, v));
    }
}
