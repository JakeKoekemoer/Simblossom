using System.Reflection;
using Simblossom.Domain;

namespace Simblossom.Domain.Tests;

public class ArchitectureTests
{
    private static readonly Assembly Domain = typeof(DomainAssembly).Assembly;

    [Fact]
    public void Domain_ReferencesNoOtherSimblossomProject()
    {
        var offenders = Domain.GetReferencedAssemblies()
            .Where(a => a.Name!.StartsWith("Simblossom", StringComparison.Ordinal))
            .Select(a => a.Name)
            .ToArray();

        Assert.Empty(offenders);
    }

    [Fact]
    public void Domain_ReferencesNoMauiOrAndroidAssembly()
    {
        var offenders = Domain.GetReferencedAssemblies()
            .Where(a => a.Name!.StartsWith("Microsoft.Maui", StringComparison.Ordinal)
                        || a.Name.StartsWith("Mono.Android", StringComparison.Ordinal)
                        || a.Name.StartsWith("Xamarin", StringComparison.Ordinal))
            .Select(a => a.Name)
            .ToArray();

        Assert.Empty(offenders);
    }

    [Fact]
    public void Domain_AssemblyIsNamedAsExpected()
    {
        Assert.Equal(DomainAssembly.Name, Domain.GetName().Name);
    }
}
