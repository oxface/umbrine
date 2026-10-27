using ArchUnitNET.Domain;
using ArchUnitNET.Loader;
using ArchUnitNET.xUnitV3;
using Umbrine.Access;
using Umbrine.Access.Contracts;
using Umbrine.Access.Persistence;
using static ArchUnitNET.Fluent.ArchRuleDefinition;

namespace Umbrine.ArchitectureTests;

public sealed class ModuleBoundaryTests
{
    private static readonly Architecture Architecture = new ArchLoader()
        .LoadAssemblies(
            typeof(Program).Assembly,
            typeof(AccessRegistration).Assembly,
            typeof(IOrganizationAccess).Assembly,
            typeof(Microsoft.EntityFrameworkCore.DbContext).Assembly,
            typeof(Microsoft.AspNetCore.Http.HttpContext).Assembly
        )
        .Build();

    [Fact]
    public void ContractsDoNotDependOnPersistenceOrHttpOrImplementation()
    {
        Types()
            .That()
            .ResideInAssembly(typeof(IOrganizationAccess).Assembly)
            .Should()
            .NotDependOnAny(Types().That().ResideInAssembly(typeof(AccessRegistration).Assembly))
            .Check(Architecture);
        var references = typeof(IOrganizationAccess)
            .Assembly.GetReferencedAssemblies()
            .Select(x => x.Name!);
        Assert.DoesNotContain(
            references,
            x =>
                x.StartsWith("Microsoft.EntityFrameworkCore", StringComparison.Ordinal)
                || x.StartsWith("Microsoft.AspNetCore", StringComparison.Ordinal)
                || x.StartsWith("Npgsql", StringComparison.Ordinal)
        );
    }

    [Fact]
    public void BusinessImplementationDoesNotDependOnHttpOrHost()
    {
        Types()
            .That()
            .ResideInAssembly(typeof(AccessRegistration).Assembly)
            .Should()
            .NotDependOnAny(Types().That().ResideInAssembly(typeof(Program).Assembly))
            .Check(Architecture);
        Assert.DoesNotContain(
            typeof(AccessRegistration).Assembly.GetReferencedAssemblies(),
            x => x.Name!.StartsWith("Microsoft.AspNetCore", StringComparison.Ordinal)
        );
    }

    [Fact]
    public void PersistenceRowsAndOperationImplementationsArePrivateToTheModule()
    {
        var types = typeof(AccessDbContext).Assembly.GetExportedTypes();
        Assert.DoesNotContain(types, x => x.Name.EndsWith("Row", StringComparison.Ordinal));
        Assert.DoesNotContain(types, x => typeof(IOrganizationAccess).IsAssignableFrom(x));
        Assert.DoesNotContain(types, x => typeof(IAccountDirectory).IsAssignableFrom(x));
    }
}
