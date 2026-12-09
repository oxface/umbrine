using System.Reflection;
using Umbrine.Access.Contracts;
using Umbrine.Server.Notifications;

namespace Umbrine.ArchitectureTests;

public sealed class WorkflowNoticeSubjectTests
{
    private static readonly Type[] Sources =
    [
        .. ModuleBoundaryTests
            .Implementations.SelectMany(assembly => assembly.GetTypes())
            .Where(type =>
                type is { IsClass: true, IsAbstract: false }
                && typeof(IWorkflowNoticeSource).IsAssignableFrom(type)
            )
            .OrderBy(type => type.FullName, StringComparer.Ordinal),
    ];

    [Fact]
    public void Unit_NoticeSources_ModuleAssemblies_AreDiscovered()
    {
        Assert.NotEmpty(Sources);
    }

    [Fact]
    public void Unit_NoticeSources_EveryImplementation_DeclaresItsKindCatalogue()
    {
        var undeclared = Sources
            .Where(source => source.GetCustomAttribute<WorkflowNoticeKindsAttribute>() is null)
            .Select(source => source.FullName)
            .ToArray();

        Assert.True(
            undeclared.Length == 0,
            "Declare [WorkflowNoticeKinds(typeof(...))] on: " + string.Join(", ", undeclared)
        );
    }

    [Fact]
    public void Unit_NoticeKindCatalogues_AreConstantsOwnedByOneSource()
    {
        var kinds = Catalogues()
            .SelectMany(catalogue => KindsOf(catalogue).Select(kind => (catalogue, kind)))
            .ToArray();

        Assert.All(Catalogues(), catalogue =>
            Assert.All(
                catalogue.GetFields(
                    BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static
                ),
                field =>
                    Assert.True(
                        field is { IsLiteral: true, IsInitOnly: false }
                            && field.FieldType == typeof(string),
                        $"{catalogue.Name}.{field.Name} must be a const string."
                    )
            )
        );
        Assert.All(kinds, item => Assert.False(string.IsNullOrWhiteSpace(item.kind)));

        var shared = kinds
            .GroupBy(item => item.kind, StringComparer.Ordinal)
            .Where(group => group.Count() > 1)
            .Select(group => group.Key)
            .ToArray();
        Assert.True(
            shared.Length == 0,
            "Kinds declared by more than one catalogue: " + string.Join(", ", shared)
        );
    }

    [Fact]
    public void Unit_NoticeKindCatalogues_EveryKind_HasAnEmailSubject()
    {
        var missing = Catalogues()
            .SelectMany(catalogue =>
                KindsOf(catalogue)
                    .Where(kind => WorkflowNotices.SubjectFor(kind) is null)
                    .Select(kind => $"{kind} ({catalogue.Name})")
            )
            .ToArray();

        Assert.True(
            missing.Length == 0,
            "Add an email subject in WorkflowNotices.Subjects for: " + string.Join(", ", missing)
        );
    }

    [Fact]
    public void Unit_EmailSubjects_OnlyExistForCataloguedKinds()
    {
        var catalogued = Catalogues().SelectMany(KindsOf).ToHashSet(StringComparer.Ordinal);
        var stale = WorkflowNotices
            .Subjects.Keys.Where(kind => !catalogued.Contains(kind))
            .Order(StringComparer.Ordinal)
            .ToArray();

        Assert.True(
            stale.Length == 0,
            "Email subjects without a catalogued kind: " + string.Join(", ", stale)
        );
    }

    [Theory]
    [InlineData("")]
    [InlineData("time.unmapped-kind")]
    public void Unit_EmailSubject_UnmappedKind_ReturnsNullInsteadOfThrowing(string kind)
    {
        Assert.Null(WorkflowNotices.SubjectFor(kind));
    }

    private static Type[] Catalogues() =>
        [
            .. Sources
                .Select(source => source.GetCustomAttribute<WorkflowNoticeKindsAttribute>())
                .OfType<WorkflowNoticeKindsAttribute>()
                .Select(attribute => attribute.Catalogue)
                .Distinct(),
        ];

    private static string[] KindsOf(Type catalogue) =>
        [
            .. catalogue
                .GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static)
                .Where(field => field is { IsLiteral: true } && field.FieldType == typeof(string))
                .Select(field => (string)field.GetRawConstantValue()!),
        ];
}
