using System.Text.Json;
using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.Testing;

namespace Umbrine.AppHostTests;

public sealed class IdentityImportTests
{
    [Fact]
    public async Task LocalIdentity_PersistedData_MountsCurrentRealmImportsSeparately()
    {
        // Inspect composition only: never start containers or open the developer database.
        await using var builder =
            await DistributedApplicationTestingBuilder.CreateAsync<Projects.Umbrine_Local_AppHost>(
                ["--Inference:Enabled=false"],
                TestContext.Current.CancellationToken
            );
        var identity = Assert.Single(builder.Resources.OfType<KeycloakResource>());
        var mounts = identity.Annotations.OfType<ContainerMountAnnotation>().ToArray();
        Assert.Contains(
            mounts,
            mount => mount.Target == "/opt/keycloak/data" && mount.Type == ContainerMountType.Volume
        );
        var imports = Assert.Single(mounts, mount => mount.Target == "/opt/keycloak/data/import");
        Assert.Equal(ContainerMountType.BindMount, imports.Type);
        Assert.True(imports.IsReadOnly);
        Assert.Equal(Path.Combine(builder.AppHostDirectory, "Keycloak"), imports.Source);
        Assert.True(File.Exists(Path.Combine(imports.Source!, "umbrine-workforce-realm.json")));
    }

    [Theory]
    [InlineData("local")]
    [InlineData("e2e")]
    public void RealmImports_FileNames_MatchDeclaredRealms(string profile)
    {
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(root.FullName, "Umbrine.slnx")))
            root =
                root.Parent ?? throw new InvalidOperationException("Cannot locate solution root.");

        var imports = Path.Combine(root.FullName, "orchestration", profile, "Keycloak");
        var realms = new List<string>();
        foreach (var file in Directory.EnumerateFiles(imports, "*.json"))
        {
            using var document = JsonDocument.Parse(File.ReadAllText(file));
            var realm = document.RootElement.GetProperty("realm").GetString()!;
            Assert.Equal($"{realm}-realm.json", Path.GetFileName(file));
            realms.Add(realm);
        }

        Assert.Contains("umbrine", realms);
        Assert.Contains("umbrine-workforce", realms);
    }
}
