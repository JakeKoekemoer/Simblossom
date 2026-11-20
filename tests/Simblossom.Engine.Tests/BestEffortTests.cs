using Simblossom.Contracts;
using Xunit;

namespace Simblossom.Engine.Tests;

/// <summary>The edge of the app (haptics, audio, saving a preference) must never end the game: a failing extra is skipped and reported.</summary>
public class BestEffortTests
{
    [Fact]
    public void ARunThatWorksReturnsTrueAndRunsOnce()
    {
        var effort = new BestEffort();
        int runs = 0;
        Assert.True(effort.Run(() => runs++));
        Assert.Equal(1, runs);
        Assert.Equal(0, effort.Failures);
        Assert.False(effort.GivenUp);
    }

    [Fact]
    public void AnyExceptionIsSwallowedAndReported()
    {
        var reported = new List<Exception>();
        var effort = new BestEffort(onError: reported.Add);
        // PermissionException, SecurityException, InvalidOperationException, whatever the platform throws: none may escape.
        Assert.False(effort.Run(() => throw new UnauthorizedAccessException("no VIBRATE permission")));
        Assert.False(effort.Run(() => throw new InvalidOperationException()));
        Assert.Equal(2, reported.Count);
        Assert.IsType<UnauthorizedAccessException>(reported[0]);
    }

    [Fact]
    public void ARunThatWorksClearsTheFailureCount()
    {
        var effort = new BestEffort(giveUpAfter: 3);
        effort.Run(() => throw new Exception());
        effort.Run(() => throw new Exception());
        Assert.Equal(2, effort.Failures);
        Assert.True(effort.Run(() => { }));
        Assert.Equal(0, effort.Failures);
        Assert.False(effort.GivenUp);
    }

    [Fact]
    public void AfterTooManyFailuresInARowItStopsTryingAndDoesNotRunTheAction()
    {
        var effort = new BestEffort(giveUpAfter: 3);
        for (int i = 0; i < 3; i++) effort.Run(() => throw new Exception());
        Assert.True(effort.GivenUp);

        int runs = 0;
        Assert.False(effort.Run(() => runs++));
        Assert.Equal(0, runs);
    }

    [Fact]
    public void AReportThatThrowsDoesNotEscapeEither()
    {
        var effort = new BestEffort(onError: _ => throw new InvalidOperationException("the log itself failed"));
        Assert.False(effort.Run(() => throw new Exception()));
    }

    [Fact]
    public void NothingIsSwallowedThatIsNotRecoverable()
    {
        var effort = new BestEffort();
        Assert.Throws<OutOfMemoryException>(() => effort.Run(() => throw new OutOfMemoryException()));
    }

    [Fact]
    public void TheValueFormReturnsTheFallbackOnFailure()
    {
        var effort = new BestEffort();
        Assert.Equal(7, effort.Run(() => 7, fallback: -1));
        Assert.Equal(-1, effort.Run<int>(() => throw new Exception(), fallback: -1));
    }

    [Fact]
    public void EachHandlerOfAnEventRunsEvenWhenAnEarlierOneThrows()
    {
        var effort = new BestEffort();
        int ran = 0;
        Action? handlers = () => throw new InvalidOperationException();
        handlers += () => ran++;
        effort.Raise(handlers);
        Assert.Equal(1, ran);
    }
}
