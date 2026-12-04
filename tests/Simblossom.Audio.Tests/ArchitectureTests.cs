using System.Reflection;
using Simblossom.Audio;

namespace Simblossom.Audio.Tests;

public class ArchitectureTests
{
    private static readonly Assembly Audio = typeof(AudioAssembly).Assembly;

    [Fact]
    public void Audio_ReferencesNothingButTheRuntime()
    {
        var offenders = Audio.GetReferencedAssemblies()
            .Where(a => a.Name!.StartsWith("Simblossom", StringComparison.Ordinal)
                        || a.Name.StartsWith("Microsoft.Maui", StringComparison.Ordinal)
                        || a.Name.StartsWith("Mono.Android", StringComparison.Ordinal))
            .Select(a => a.Name)
            .ToArray();

        Assert.Empty(offenders);
    }
}
