using System.Text.Json;
using Aspire.Hosting;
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
        Assert.Contains(mounts, mount =>
            mount.Target == "/opt/keycloak/data" && mount.Type == ContainerMountType.Volume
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
    public void CustomerRealm_SelfRegistration_RequiresMailboxVerification(string profile)
    {
        var realm = Path.Combine(SolutionRoot(), "orchestration", profile, "Keycloak");
        using var document = JsonDocument.Parse(
            File.ReadAllText(Path.Combine(realm, "umbrine-realm.json"))
        );
        var root = document.RootElement;

        Assert.True(root.GetProperty("registrationAllowed").GetBoolean());
        Assert.True(root.GetProperty("verifyEmail").GetBoolean());
        var smtp = root.GetProperty("smtpServer");
        Assert.Equal("${UMBRINE_SMTP_HOST}", smtp.GetProperty("host").GetString());
        Assert.Equal("${UMBRINE_SMTP_PORT}", smtp.GetProperty("port").GetString());
    }

    [Fact]
    public async Task LocalAppHost_CustomerIdentity_ProvesMailboxThroughMailRelay()
    {
        await using var builder =
            await DistributedApplicationTestingBuilder.CreateAsync<Projects.Umbrine_Local_AppHost>(
                ["--Inference:Enabled=false"],
                TestContext.Current.CancellationToken
            );

        await AssertMailboxProofAsync(builder);
    }

    [Fact]
    public async Task E2EAppHost_CustomerIdentity_ProvesMailboxThroughMailRelay()
    {
        await using var builder =
            await DistributedApplicationTestingBuilder.CreateAsync<Projects.Umbrine_E2E_AppHost>(
                ["--environment=Development"],
                TestContext.Current.CancellationToken
            );

        await AssertMailboxProofAsync(builder);
    }

    // Keycloak receives the relay for verification mail; the server receives no setting that
    // could accept an unverified address as invitation-recipient proof.
    private static async Task AssertMailboxProofAsync(IDistributedApplicationTestingBuilder builder)
    {
        var identity = Assert.Single(builder.Resources.OfType<KeycloakResource>());
        var identityEnvironment = await EnvironmentAsync(identity);
        foreach (
            var (name, property) in new[]
            {
                ("UMBRINE_SMTP_HOST", EndpointProperty.Host),
                ("UMBRINE_SMTP_PORT", EndpointProperty.Port),
            }
        )
        {
            var smtp = Assert.IsType<EndpointReferenceExpression>(identityEnvironment[name]);
            Assert.Equal(property, smtp.Property);
            Assert.Equal("mail", smtp.Endpoint.Resource.Name);
            Assert.Equal("smtp", smtp.Endpoint.EndpointName);
            Assert.Equal(
                KnownNetworkIdentifiers.DefaultAspireContainerNetwork,
                smtp.Endpoint.ContextNetworkID
            );
        }

        var server = Assert.Single(builder.Resources.OfType<ProjectResource>(), resource =>
            resource.Name == "server"
        );
        var serverEnvironment = await EnvironmentAsync(server);
        Assert.Contains("Oidc__Authority", serverEnvironment.Keys);
        Assert.DoesNotContain(serverEnvironment.Keys, name =>
            name.Contains("TrustLocalEmail", StringComparison.OrdinalIgnoreCase)
        );
    }

    // Read the declared values without allocating endpoints or starting resources.
    private static async Task<Dictionary<string, object>> EnvironmentAsync(IResource resource)
    {
        var context = new EnvironmentCallbackContext(
            new DistributedApplicationExecutionContext(DistributedApplicationOperation.Publish),
            resource,
            [],
            TestContext.Current.CancellationToken
        );
        foreach (var callback in resource.Annotations.OfType<EnvironmentCallbackAnnotation>())
            await callback.Callback(context);

        return context.EnvironmentVariables;
    }

    [Theory]
    [InlineData("local")]
    [InlineData("e2e")]
    public void RealmImports_FileNames_MatchDeclaredRealms(string profile)
    {
        var imports = Path.Combine(SolutionRoot(), "orchestration", profile, "Keycloak");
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

    private static string SolutionRoot()
    {
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(root.FullName, "Umbrine.slnx")))
            root = root.Parent
                ?? throw new InvalidOperationException("Cannot locate solution root.");

        return root.FullName;
    }
}
