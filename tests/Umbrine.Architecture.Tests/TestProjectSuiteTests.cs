using System.Xml.Linq;

namespace Umbrine.ArchitectureTests;

/// <summary>
/// The root test commands find test projects by the suffix of their name and use the build of the
/// solution. No command runs a test project without a known suffix or outside the solution.
/// </summary>
public sealed class TestProjectSuiteTests
{
    private static readonly string[] Suffixes = [".Tests", ".IntegrationTests", ".SystemTests"];

    // Runs on demand through `pnpm test:performance`, in no CI suite.
    private const string OnDemandProject = "Umbrine.PerformanceTests";

    [Fact]
    public void TestProjects_Names_SelectARootTestCommand()
    {
        var violations = TestProjects(RepositoryRoot())
            .Select(path => Path.GetFileNameWithoutExtension(path))
            .Where(name =>
                name != OnDemandProject
                && !Suffixes.Any(suffix => name.EndsWith(suffix, StringComparison.Ordinal))
            );

        Assert.Empty(violations);
    }

    [Fact]
    public void TestProjects_Solution_ContainsEveryProject()
    {
        var root = RepositoryRoot();
        var solution = XDocument
            .Load(Path.Combine(root, "Umbrine.slnx"))
            .Descendants("Project")
            .Select(project => Path.GetFullPath(project.Attribute("Path")!.Value, root))
            .ToHashSet(StringComparer.Ordinal);

        var missing = TestProjects(root)
            .Where(path => !solution.Contains(path))
            .Select(path => Path.GetRelativePath(root, path));

        Assert.Empty(missing);
    }

    private static string[] TestProjects(string root)
    {
        var projects = ProjectFiles(root)
            .Where(path =>
                XDocument
                    .Load(path)
                    .Descendants("PackageReference")
                    .Any(package => package.Attribute("Include")?.Value == "xunit.v3.mtp-v2")
            )
            .ToArray();
        Assert.NotEmpty(projects);
        return projects;
    }

    // Skips dependencies, build outputs and hidden folders, which can hold copies of projects.
    private static IEnumerable<string> ProjectFiles(string directory) =>
        Directory
            .EnumerateFiles(directory, "*.csproj")
            .Concat(
                Directory
                    .EnumerateDirectories(directory)
                    .Where(child =>
                        Path.GetFileName(child) is not ("node_modules" or "bin" or "obj")
                        && !Path.GetFileName(child).StartsWith('.')
                    )
                    .SelectMany(ProjectFiles)
            );

    private static string RepositoryRoot()
    {
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(root.FullName, "Umbrine.slnx")))
            root = root.Parent
                ?? throw new InvalidOperationException("Cannot locate the solution root.");

        return root.FullName;
    }
}
