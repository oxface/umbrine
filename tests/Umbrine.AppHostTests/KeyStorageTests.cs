using Aspire.Hosting;
using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.Testing;

namespace Umbrine.AppHostTests;

public sealed class KeyStorageTests
{
    [Fact]
    public async Task CustomerTopology_KeyStorage_WorkerReceivesOnlyInvitationRing()
    {
        // Inspect composition only: publish-mode values never start containers.
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var builder =
            await DistributedApplicationTestingBuilder.CreateAsync<Projects.Umbrine_E2E_AppHost>(
                ["--environment=Development"],
                cancellationToken
            );

        var worker = await EnvironmentAsync(builder, "worker");
        var server = await EnvironmentAsync(builder, "server");

        Assert.Contains("ConnectionStrings__InvitationProtection", worker.Keys);
        Assert.DoesNotContain("ConnectionStrings__DataProtection", worker.Keys);
        Assert.Contains("ConnectionStrings__DataProtection", server.Keys);
        Assert.Contains("ConnectionStrings__InvitationProtection", server.Keys);
        Assert.NotEqual(
            server["ConnectionStrings__DataProtection"],
            server["ConnectionStrings__InvitationProtection"]
        );
        Assert.Equal(
            server["ConnectionStrings__InvitationProtection"],
            worker["ConnectionStrings__InvitationProtection"]
        );
    }

    private static async Task<Dictionary<string, string>> EnvironmentAsync(
        IDistributedApplicationTestingBuilder builder,
        string name
    )
    {
        var resource = Assert.Single(builder.Resources.OfType<ProjectResource>(), project =>
            project.Name == name
        );
        var variables = new Dictionary<string, object>();
        var context = new EnvironmentCallbackContext(
            new DistributedApplicationExecutionContext(DistributedApplicationOperation.Publish),
            resource,
            variables,
            TestContext.Current.CancellationToken
        );
        foreach (var callback in resource.Annotations.OfType<EnvironmentCallbackAnnotation>())
            await callback.Callback(context);

        return variables.ToDictionary(
            variable => variable.Key,
            variable =>
                variable.Value is IManifestExpressionProvider expression
                    ? expression.ValueExpression
                    : variable.Value.ToString() ?? ""
        );
    }
}
