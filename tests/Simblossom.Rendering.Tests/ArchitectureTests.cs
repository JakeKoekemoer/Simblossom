using System.Reflection;
using Simblossom.Rendering;

namespace Simblossom.Rendering.Tests;

public class ArchitectureTests
{
    private static readonly Assembly Rendering = typeof(RenderingAssembly).Assembly;

    [Fact]
    public void Rendering_DoesNotReferenceDomainOrEngine()
    {
        string[] banned = ["Simblossom.Domain", "Simblossom.Engine", "Simblossom.Infrastructure", "Simblossom.Audio"];

        var offenders = Rendering.GetReferencedAssemblies()
            .Where(a => banned.Contains(a.Name))
            .Select(a => a.Name)
            .ToArray();

        Assert.Empty(offenders);
    }

    [Fact]
    public void Rendering_ReferencesNoMauiControlsOrAndroid()
    {
        // Microsoft.Maui.Graphics is the one MAUI assembly allowed here (SPEC §3.2).
        var offenders = Rendering.GetReferencedAssemblies()
            .Where(a => (a.Name!.StartsWith("Microsoft.Maui", StringComparison.Ordinal) && a.Name != "Microsoft.Maui.Graphics")
                        || a.Name.StartsWith("Mono.Android", StringComparison.Ordinal))
            .Select(a => a.Name)
            .ToArray();

        Assert.Empty(offenders);
    }
}
