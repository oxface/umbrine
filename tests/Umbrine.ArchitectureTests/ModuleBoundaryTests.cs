using Umbrine.Access;
using Umbrine.Access.Contracts;
using Umbrine.Access.Persistence;
using Umbrine.Growth;
using Umbrine.Growth.Contracts;
using Umbrine.Growth.Persistence;
using Umbrine.Handbook;
using Umbrine.Handbook.Contracts;
using Umbrine.Handbook.Persistence;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Criteria.Authoring;
using Umbrine.Personnel;
using Umbrine.Personnel.Contracts;
using Umbrine.Personnel.Persistence;

namespace Umbrine.ArchitectureTests;

public sealed class ModuleBoundaryTests
{
    [Fact]
    public void ContractsDoNotDependOnPersistenceOrHttpOrImplementation()
    {
        foreach (
            var assembly in new[]
            {
                typeof(IOrganizationAccess).Assembly,
                typeof(IPeople).Assembly,
                typeof(ISkills).Assembly,
                typeof(IHandbookReader).Assembly,
                typeof(CriterionDraft).Assembly,
            }
        )
        {
            var references = assembly.GetReferencedAssemblies().Select(x => x.Name!);
            Assert.DoesNotContain(
                references,
                x =>
                    x.StartsWith("Microsoft.EntityFrameworkCore", StringComparison.Ordinal)
                    || x.StartsWith("Microsoft.AspNetCore", StringComparison.Ordinal)
                    || x.StartsWith("Npgsql", StringComparison.Ordinal)
                    || x == typeof(AccessRegistration).Assembly.GetName().Name
                    || x == typeof(PersonnelRegistration).Assembly.GetName().Name
                    || x == typeof(GrowthRegistration).Assembly.GetName().Name
                    || x == typeof(HandbookRegistration).Assembly.GetName().Name
                    || x == typeof(CriterionDraftAgent).Assembly.GetName().Name
            );
        }
    }

    [Fact]
    public void BusinessImplementationDoesNotDependOnHttpOrHost()
    {
        foreach (
            var assembly in new[]
            {
                typeof(AccessRegistration).Assembly,
                typeof(PersonnelRegistration).Assembly,
                typeof(GrowthRegistration).Assembly,
                typeof(HandbookRegistration).Assembly,
                typeof(CriterionDraftAgent).Assembly,
            }
        )
            Assert.DoesNotContain(
                assembly.GetReferencedAssemblies(),
                x =>
                    x.Name!.StartsWith("Microsoft.AspNetCore", StringComparison.Ordinal)
                    || x.Name == typeof(Program).Assembly.GetName().Name
            );
        Assert.DoesNotContain(
            typeof(PersonnelRegistration).Assembly.GetReferencedAssemblies(),
            x => x.Name == typeof(AccessRegistration).Assembly.GetName().Name
        );
        Assert.DoesNotContain(
            typeof(HandbookRegistration).Assembly.GetReferencedAssemblies(),
            x => x.Name == typeof(AccessRegistration).Assembly.GetName().Name
        );
        Assert.DoesNotContain(
            typeof(AccessRegistration).Assembly.GetReferencedAssemblies(),
            x => x.Name == typeof(PersonnelRegistration).Assembly.GetName().Name
        );
        Assert.DoesNotContain(
            typeof(CriterionDraftAgent).Assembly.GetReferencedAssemblies(),
            x =>
                x.Name == typeof(AccessRegistration).Assembly.GetName().Name
                || x.Name == typeof(PersonnelRegistration).Assembly.GetName().Name
        );
    }

    [Fact]
    public void PersistenceRowsAndOperationImplementationsArePrivateToTheModule()
    {
        var types = typeof(AccessDbContext)
            .Assembly.GetExportedTypes()
            .Concat(typeof(PersonnelDbContext).Assembly.GetExportedTypes())
            .Concat(typeof(GrowthDbContext).Assembly.GetExportedTypes())
            .Concat(typeof(HandbookDbContext).Assembly.GetExportedTypes())
            .Concat(typeof(CriterionDraftAgent).Assembly.GetExportedTypes())
            .ToArray();
        Assert.DoesNotContain(types, x => x.Name.EndsWith("Row", StringComparison.Ordinal));
        Assert.DoesNotContain(types, x => typeof(IOrganizationAccess).IsAssignableFrom(x));
        Assert.DoesNotContain(types, x => typeof(IAccountDirectory).IsAssignableFrom(x));
        Assert.DoesNotContain(types, x => typeof(IOrganizationMemberDirectory).IsAssignableFrom(x));
        Assert.DoesNotContain(types, x => typeof(IPeople).IsAssignableFrom(x));
        Assert.DoesNotContain(types, x => typeof(ISkills).IsAssignableFrom(x));
        Assert.DoesNotContain(types, x => typeof(ITargetProfiles).IsAssignableFrom(x));
        Assert.DoesNotContain(types, x => typeof(IHandbookReader).IsAssignableFrom(x));
        Assert.DoesNotContain(types, x => typeof(IHandbookAuthoring).IsAssignableFrom(x));
        Assert.DoesNotContain(
            typeof(GrowthRegistration).Assembly.GetReferencedAssemblies(),
            x =>
                x.Name == typeof(AccessRegistration).Assembly.GetName().Name
                || x.Name == typeof(PersonnelRegistration).Assembly.GetName().Name
                || x.Name == typeof(CriterionDraftAgent).Assembly.GetName().Name
        );
    }
}
