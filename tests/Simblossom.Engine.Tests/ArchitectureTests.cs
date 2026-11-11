using System.Reflection;
using Simblossom.Engine;

namespace Simblossom.Engine.Tests;

public class ArchitectureTests
{
    private static readonly Assembly Engine = typeof(EngineAssembly).Assembly;

    [Fact]
    public void Engine_ReferencesOnlyDomainAndContracts()
    {
        string[] allowed = ["Simblossom.Domain", "Simblossom.Contracts"];

        var offenders = Engine.GetReferencedAssemblies()
            .Where(a => a.Name!.StartsWith("Simblossom", StringComparison.Ordinal) && !allowed.Contains(a.Name))
            .Select(a => a.Name)
            .ToArray();

        Assert.Empty(offenders);
    }

    [Fact]
    public void Engine_ReferencesNoMauiOrAndroidAssembly()
    {
        var offenders = Engine.GetReferencedAssemblies()
            .Where(a => a.Name!.StartsWith("Microsoft.Maui", StringComparison.Ordinal)
                        || a.Name.StartsWith("Mono.Android", StringComparison.Ordinal))
            .Select(a => a.Name)
            .ToArray();

        Assert.Empty(offenders);
    }

    [Fact]
    public void Contracts_ReferencesNoOtherSimblossomProject()
    {
        var contracts = typeof(Simblossom.Contracts.ContractsAssembly).Assembly;

        var offenders = contracts.GetReferencedAssemblies()
            .Where(a => a.Name!.StartsWith("Simblossom", StringComparison.Ordinal)
                        || a.Name.StartsWith("Microsoft.Maui", StringComparison.Ordinal))
            .Select(a => a.Name)
            .ToArray();

        Assert.Empty(offenders);
    }
}
