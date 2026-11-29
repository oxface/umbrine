using System.Reflection;
using Umbrine.Access;
using Umbrine.Growth;
using Umbrine.Handbook;
using Umbrine.Hiring.Criteria.Authoring;
using Umbrine.Personnel;
using Umbrine.Projects;
using Umbrine.TimeReporting;

namespace Umbrine.ArchitectureTests;

public sealed class ModuleBoundaryTests
{
    private static readonly Assembly[] Implementations =
    [
        typeof(AccessRegistration).Assembly,
        typeof(PersonnelRegistration).Assembly,
        typeof(GrowthRegistration).Assembly,
        typeof(HandbookRegistration).Assembly,
        typeof(CriterionDraftAgent).Assembly,
        typeof(ProjectsRegistration).Assembly,
        typeof(TimeReportingRegistration).Assembly,
    ];

    private static readonly Assembly[] Contracts =
    [
        .. Implementations.Select(assembly =>
            Assembly.Load(assembly.GetName().Name + ".Contracts")
        ),
    ];

    [Fact]
    public void Contracts_ModuleDependencies_ExcludePersistenceHttpAndImplementations()
    {
        var implementations = Implementations.Select(x => x.GetName().Name).ToHashSet();
        foreach (var assembly in Contracts)
        {
            Assert.DoesNotContain(
                assembly.GetReferencedAssemblies(),
                reference =>
                    reference.Name!.StartsWith(
                        "Microsoft.EntityFrameworkCore",
                        StringComparison.Ordinal
                    )
                    || reference.Name.StartsWith("Microsoft.AspNetCore", StringComparison.Ordinal)
                    || reference.Name.StartsWith("Npgsql", StringComparison.Ordinal)
                    || implementations.Contains(reference.Name)
            );
        }
    }

    [Fact]
    public void Implementation_ModuleDependencies_ExcludeHttpHostsAndPeerImplementations()
    {
        var implementations = Implementations.Select(x => x.GetName().Name).ToHashSet();
        foreach (var assembly in Implementations)
        {
            Assert.DoesNotContain(
                assembly.GetReferencedAssemblies(),
                reference =>
                    reference.Name!.StartsWith("Microsoft.AspNetCore", StringComparison.Ordinal)
                    || reference.Name.StartsWith("Aspire.", StringComparison.Ordinal)
                    || reference.Name == typeof(Program).Assembly.GetName().Name
                    || implementations.Contains(reference.Name)
            );
        }
    }

    [Fact]
    public void Implementation_ExportedTypes_KeepRowsAndContractImplementationsPrivate()
    {
        var operations = Contracts
            .SelectMany(x => x.GetExportedTypes())
            .Where(x => x.IsInterface)
            .ToArray();
        foreach (var assembly in Implementations)
        {
            var types = assembly.GetExportedTypes();
            Assert.DoesNotContain(
                types,
                type => type.Name.EndsWith("Row", StringComparison.Ordinal)
            );
            Assert.DoesNotContain(
                types,
                type => operations.Any(operation => operation.IsAssignableFrom(type))
            );
        }
    }
}
