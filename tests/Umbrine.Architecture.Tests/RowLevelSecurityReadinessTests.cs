using System.Text.RegularExpressions;

namespace Umbrine.ArchitectureTests;

/// <summary>
/// Source-level guard for the rules of ADR 0013 that keep module contexts under PostgreSQL
/// row-level security, or ready for it where it is not enforced yet. Each rule scans <c>src/</c>,
/// skipping build output and generated migrations, and ignores line comments.
/// </summary>
public sealed partial class RowLevelSecurityReadinessTests
{
    private const string AbsenceReportingWriterPath =
        "src/Modules/TimeReporting/Umbrine.TimeReporting/Persistence/AbsenceReportingWriter.cs";

    /// <summary>
    /// The one case that adopts another context's transaction. It couples two modules, so ADR 0013
    /// plans no second one.
    /// </summary>
    private static readonly Dictionary<string, string> AllowedAdoptions = new()
    {
        [AbsenceReportingWriterPath] =
            "Records a TimeReporting reconciliation atomically on the Personnel absence "
            + "transaction. Gloaming accepts it only for the same organization.",
    };

    private static readonly string[] RlsModules =
    [
        "Personnel",
        "Growth",
        "Hiring",
        "Handbook",
        "Projects",
        "TimeReporting",
    ];

    [GeneratedRegex(@"\bUseTransaction(Async)?\s*\(")]
    private static partial Regex TransactionAdoption();

    /// <summary>
    /// Typed module context construction. The module contexts are public, so a host can hand-build
    /// one; this scans all of <c>src/</c>. An optional <c>global::</c> and namespace qualifier may
    /// precede the type name. Target-typed <c>new(...)</c>, aliases and reflection are not detected.
    /// </summary>
    [GeneratedRegex(
        @"\bnew\s+(?:global\s*::\s*)?(?:[A-Za-z_]\w*\s*\.\s*)*(Personnel|Growth|Hiring|Handbook|Projects|TimeReporting)DbContext\s*\("
            + @"|\bDbContextOptionsBuilder\s*<\s*(?:global\s*::\s*)?(?:[A-Za-z_]\w*\s*\.\s*)*(Personnel|Growth|Hiring|Handbook|Projects|TimeReporting)DbContext\s*>"
    )]
    private static partial Regex TypedHandBuiltModuleContext();

    /// <summary>
    /// Untyped options built from a connection. Scoped to the six module folders so the Access and
    /// Inference contexts, which keep no policies, are not flagged.
    /// </summary>
    [GeneratedRegex(@"\bUseNpgsql\s*\(\s*connection\b")]
    private static partial Regex UntypedConnectionOptions();

    /// <summary>A named <c>tenantKey:</c> argument that is not a literal null or default.</summary>
    [GeneratedRegex(@"\btenantKey\s*:(?>\s*)(?!(null|default)\b)")]
    private static partial Regex NonNullTenantKeyArgument();

    [GeneratedRegex(@"\bIgnoreQueryFilters\s*\(")]
    private static partial Regex FilterBypass();

    [GeneratedRegex(@"\bnew\s+(?:[A-Za-z_]\w*\s*\.\s*)*AuditEntry\s*\(")]
    private static partial Regex AuditEntryConstruction();

    [Fact]
    public void Source_TransactionAdoption_IsLimitedToAllowListedWriter()
    {
        var violations = Find(TransactionAdoption(), _ => true)
            .Where(path => !AllowedAdoptions.ContainsKey(path))
            .ToArray();

        Assert.True(
            violations.Length == 0,
            "A new UseTransaction/UseTransactionAsync call couples two modules in one transaction, "
                + "and Gloaming refuses one that no protected context began. See ADR 0013. "
                + string.Join(", ", violations)
        );
    }

    [Fact]
    public void Source_HandBuiltModuleContexts_AreLimitedToDesignTimeFactories()
    {
        var violations = HandBuiltModuleContexts()
            .Where(path => !path.EndsWith("DesignTimeFactory.cs", StringComparison.Ordinal))
            .ToArray();

        Assert.True(
            violations.Length == 0,
            "Module contexts must be resolved from dependency injection so they receive the "
                + "module's registered options (including RLS setup). See ADR 0013. "
                + string.Join(", ", violations)
        );
    }

    [Fact]
    public void Source_AllowListedAdoptions_StillNeedTheirEntry()
    {
        var current = Find(TransactionAdoption(), _ => true).ToHashSet();
        var stale = AllowedAdoptions.Keys.Where(path => !current.Contains(path)).ToArray();

        Assert.True(
            stale.Length == 0,
            "Remove allow-list entries that no longer adopt a transaction: "
                + string.Join(", ", stale)
        );
    }

    [Fact]
    public void Source_IgnoreQueryFilters_IsNotUsed()
    {
        var violations = Find(FilterBypass(), _ => true).ToArray();

        Assert.True(
            violations.Length == 0,
            "IgnoreQueryFilters bypasses the tenant ownership filters, which row-level security "
                + "does not replace. See ADR 0013. "
                + string.Join(", ", violations)
        );
    }

    [Fact]
    public void Source_ModuleAuditEntries_NameTheirTenantKey()
    {
        var missing = new List<string>();
        foreach (var (path, text) in Sources().Where(source => InRlsModule(source.Path)))
        {
            foreach (var match in AuditEntryConstruction().Matches(text).Cast<Match>())
            {
                var call = BalancedCall(text, match.Index + match.Length - 1);
                if (!NonNullTenantKeyArgument().IsMatch(call))
                    missing.Add($"{path}:{LineOf(text, match.Index)}");
            }
        }

        Assert.True(
            missing.Count == 0,
            "A null audit tenant_key is invisible under the history policy. "
                + "Pass a tenantKey: that is not a literal null for every module audit entry. "
                + "See ADR 0013. "
                + string.Join(", ", missing)
        );
    }

    private static IEnumerable<string> HandBuiltModuleContexts() =>
        Find(TypedHandBuiltModuleContext(), _ => true)
            .Concat(Find(UntypedConnectionOptions(), InRlsModule))
            .Distinct(StringComparer.Ordinal);

    private static bool InRlsModule(string path) =>
        RlsModules.Any(module =>
            path.StartsWith($"src/Modules/{module}/", StringComparison.Ordinal)
        );

    private static IEnumerable<string> Find(Regex pattern, Func<string, bool> inScope) =>
        Sources()
            .Where(source => inScope(source.Path) && pattern.IsMatch(source.Text))
            .Select(source => source.Path)
            .Distinct(StringComparer.Ordinal);

    private static string BalancedCall(string text, int openParenthesis)
    {
        var depth = 0;
        for (var index = openParenthesis; index < text.Length; index++)
        {
            depth +=
                text[index] == '(' ? 1
                : text[index] == ')' ? -1
                : 0;
            if (depth == 0)
                return text[openParenthesis..(index + 1)];
        }

        return text[openParenthesis..];
    }

    private static int LineOf(string text, int index) => text.AsSpan(0, index).Count('\n') + 1;

    private static IEnumerable<(string Path, string Text)> Sources()
    {
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(root.FullName, "Umbrine.slnx")))
            root = root.Parent
                ?? throw new InvalidOperationException("Cannot locate solution root.");

        var source = Path.Combine(root.FullName, "src");
        foreach (var file in Directory.EnumerateFiles(source, "*.cs", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(root.FullName, file).Replace('\\', '/');
            var segments = relative.Split('/');
            if (segments.Any(part => part is "bin" or "obj" or "Migrations"))
                continue;

            yield return (relative, LineComment().Replace(File.ReadAllText(file), string.Empty));
        }
    }

    [GeneratedRegex(@"(?<!:)//[^\r\n]*")]
    private static partial Regex LineComment();
}
