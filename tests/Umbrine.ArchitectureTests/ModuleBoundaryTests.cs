using System.Reflection;
using Umbrine.Access;
using Umbrine.Growth;
using Umbrine.Handbook;
using Umbrine.Hiring.Criteria.Authoring;
using Umbrine.Inference;
using Umbrine.Personnel;
using Umbrine.Projects;
using Umbrine.TimeReporting;

namespace Umbrine.ArchitectureTests;

public sealed class ModuleBoundaryTests
{
    internal static readonly Assembly[] Implementations =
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
            Assert.DoesNotContain(assembly.GetReferencedAssemblies(), reference =>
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
            Assert.DoesNotContain(assembly.GetReferencedAssemblies(), reference =>
                reference.Name!.StartsWith("Microsoft.AspNetCore", StringComparison.Ordinal)
                || reference.Name.StartsWith("Aspire.", StringComparison.Ordinal)
                || reference.Name == typeof(Program).Assembly.GetName().Name
                || implementations.Contains(reference.Name)
            );
        }
    }

    [Fact]
    public void Implementation_InferenceClients_AreOnlyCreatedMetered()
    {
        var create = typeof(IInferenceChatClients).GetMethod(nameof(IInferenceChatClients.Create))!;
        var violations = Implementations
            .SelectMany(assembly => assembly.GetTypes())
            .SelectMany(type =>
                type.GetMethods(Flags).Cast<MethodBase>().Concat(type.GetConstructors(Flags))
            )
            .Where(method => Calls(method, create))
            .Select(method => $"{method.DeclaringType}.{method.Name}")
            .ToArray();

        Assert.Empty(violations);
    }

    [Fact]
    public void Implementation_InferenceClientScan_DetectsUnmeteredCreation()
    {
        var create = typeof(IInferenceChatClients).GetMethod(nameof(IInferenceChatClients.Create))!;
        var probe = typeof(ModuleBoundaryTests).GetMethod(
            nameof(UnmeteredProbe),
            BindingFlags.NonPublic | BindingFlags.Static
        )!;

        Assert.True(Calls(probe, create));
    }

    private const BindingFlags Flags =
        BindingFlags.Instance
        | BindingFlags.Static
        | BindingFlags.Public
        | BindingFlags.NonPublic
        | BindingFlags.DeclaredOnly;

    private static object UnmeteredProbe(IInferenceChatClients clients) => clients.Create("model");

    // Scans the IL for call and callvirt operands that resolve to the target; an operand that
    // does not resolve is not a call.
    private static bool Calls(MethodBase method, MethodInfo target)
    {
        var il = method.GetMethodBody()?.GetILAsByteArray();
        if (il is null)
            return false;

        for (var index = 0; index + 4 < il.Length; index++)
        {
            if (il[index] is not (0x28 or 0x6F))
                continue;

            try
            {
                var token = BitConverter.ToInt32(il, index + 1);
                var candidate = method.Module.ResolveMethod(
                    token,
                    method.DeclaringType!.IsGenericType
                        ? method.DeclaringType.GetGenericArguments()
                        : null,
                    method.IsGenericMethod ? method.GetGenericArguments() : null
                );
                if (
                    candidate is not null
                    && candidate.MetadataToken == target.MetadataToken
                    && candidate.Module == target.Module
                )
                    return true;
            }
            catch (ArgumentException) { }
            catch (BadImageFormatException) { }
        }

        return false;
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
            Assert.DoesNotContain(types, type =>
                type.Name.EndsWith("Row", StringComparison.Ordinal)
            );
            Assert.DoesNotContain(types, type =>
                operations.Any(operation => operation.IsAssignableFrom(type))
            );
        }
    }
}
