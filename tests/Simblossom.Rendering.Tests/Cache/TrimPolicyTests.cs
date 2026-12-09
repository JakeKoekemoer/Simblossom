using Simblossom.Rendering.Cache;

namespace Simblossom.Rendering.Tests.Cache;

/// <summary>
/// P30.4 (Finding 6): Android's trim levels mix two scales (in front and short of memory: 5, 10, 15; out of sight: 20 and up), so "level >= 10 then
/// empty, else level >= 20 then a quarter" could never keep a quarter. Each level is its own case now.
/// </summary>
public class TrimPolicyTests
{
    private const long Budget = 64L * 1024 * 1024;
    private const long Full = Budget;

    [Theory]
    [InlineData(TrimPolicy.RunningModerate, Full, Full)]               // 5: in front, memory getting low: keep everything
    [InlineData(TrimPolicy.RunningLow, Full, Budget / 2)]              // 10: in front, low: half
    [InlineData(TrimPolicy.RunningCritical, Full, 0L)]                 // 15: in front, critical: nothing
    [InlineData(TrimPolicy.UiHidden, Full, Budget / 4)]                // 20: went to the background: a quarter
    [InlineData(TrimPolicy.Background, Full, 0L)]                      // 40: may be closed soon: nothing
    [InlineData(TrimPolicy.Moderate, Full, 0L)]                        // 60
    [InlineData(TrimPolicy.Complete, Full, 0L)]                        // 80
    public void EachLevel_KeepsItsOwnShare(int level, long held, long expected) =>
        Assert.Equal(expected, TrimPolicy.KeepBytes(level, Budget, held));

    [Fact]
    public void GoingToTheBackground_KeepsAQuarter_NotNothing()
    {
        // The bug: UiHidden (20) is above RunningLow (10), so a ">= RunningLow" test caught it first and emptied the cache.
        Assert.NotEqual(0L, TrimPolicy.KeepBytes(TrimPolicy.UiHidden, Budget, Full));
    }

    [Fact]
    public void NeverKeepsMoreThanIsHeld()
    {
        long small = 3L * 1024 * 1024;
        Assert.Equal(small, TrimPolicy.KeepBytes(TrimPolicy.UiHidden, Budget, small));
        Assert.Equal(small, TrimPolicy.KeepBytes(TrimPolicy.RunningLow, Budget, small));
        Assert.Equal(0L, TrimPolicy.KeepBytes(TrimPolicy.Background, Budget, small));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    public void UnknownLowLevels_KeepEverything(int level) =>
        Assert.Equal(Full, TrimPolicy.KeepBytes(level, Budget, Full));

    [Theory]
    [InlineData(17, 0L)]                  // between critical and hidden: treated as critical
    [InlineData(30, Budget / 4)]          // between hidden and background: treated as hidden
    [InlineData(100, 0L)]                 // above complete
    public void LevelsBetweenTheNamedOnes_FollowTheLevelBelow(int level, long expected) =>
        Assert.Equal(expected, TrimPolicy.KeepBytes(level, Budget, Full));

    [Fact]
    public void LowMemoryCallback_EmptiesTheCache() =>
        Assert.Equal(0L, TrimPolicy.KeepOnLowMemory);
}
