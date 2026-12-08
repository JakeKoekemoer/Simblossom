using System.Reflection;
using Simblossom.Audio;

namespace Simblossom.Audio.Tests;

public class ArchitectureTests
{
    private static readonly Assembly Audio = typeof(AudioAssembly).Assembly;

    [Fact]
    public void Audio_ReferencesOnlyTheRuntimeAndMeltySynth()
    {
        var offenders = Audio.GetReferencedAssemblies()
            .Where(a => a.Name != "MeltySynth"
                        && a.Name != "netstandard"
                        && !a.Name!.StartsWith("System", StringComparison.Ordinal))
            .Select(a => a.Name)
            .ToArray();

        Assert.Empty(offenders);
    }
}
