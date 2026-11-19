namespace Umbrine.Testing;

internal sealed class HostedTestRun : IDisposable
{
    private readonly DirectoryInfo privateDirectory;

    public HostedTestRun(string repository, string suite, string? group = null)
    {
        var id =
            Environment.GetEnvironmentVariable("UMBRINE_TEST_RUN_ID")
            ?? Guid.NewGuid().ToString("N");
        if (
            id.Length is 0 or > 100
            || !id.All(character => char.IsAsciiLetterOrDigit(character) || character == '-')
        )
            throw new InvalidOperationException(
                "UMBRINE_TEST_RUN_ID must use only letters, digits and hyphens."
            );

        Reports = Directory
            .CreateDirectory(
                Path.Combine(repository, ".artifacts", "test-runs", id, group ?? "", suite)
            )
            .FullName;
        privateDirectory = Directory.CreateTempSubdirectory($"umbrine-{suite}-");
    }

    public string Reports { get; }

    public string PrivateDirectory => privateDirectory.FullName;

    public void Dispose() => privateDirectory.Delete(recursive: true);
}
