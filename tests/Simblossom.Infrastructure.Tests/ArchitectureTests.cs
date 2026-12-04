using System.Reflection;
using Simblossom.Infrastructure;

namespace Simblossom.Infrastructure.Tests;

public class ArchitectureTests
{
    private static readonly Assembly Infrastructure = typeof(InfrastructureAssembly).Assembly;

    [Fact]
    public void Infrastructure_ReferencesOnlyDomainAndContracts()
    {
        string[] allowed = ["Simblossom.Domain", "Simblossom.Contracts"];

        var offenders = Infrastructure.GetReferencedAssemblies()
            .Where(a => (a.Name!.StartsWith("Simblossom", StringComparison.Ordinal) && !allowed.Contains(a.Name))
                        || a.Name.StartsWith("Microsoft.Maui", StringComparison.Ordinal))
            .Select(a => a.Name)
            .ToArray();

        Assert.Empty(offenders);
    }
}
