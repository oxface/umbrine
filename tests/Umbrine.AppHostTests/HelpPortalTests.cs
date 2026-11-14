using Aspire.Hosting;
using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.JavaScript;
using Aspire.Hosting.Testing;

namespace Umbrine.AppHostTests;

public sealed class HelpPortalTests
{
    [Fact]
    public async Task Unit_HelpPortalComposition_HasNoBackendWaits()
    {
        await using var builder =
            await DistributedApplicationTestingBuilder.CreateAsync<Projects.Umbrine_Local_AppHost>(
                ["--Inference:Enabled=false"],
                TestContext.Current.CancellationToken
            );
        var help = Assert.Single(
            builder.Resources.OfType<ViteAppResource>(),
            resource => resource.Name == "help-portal"
        );
        Assert.Empty(help.Annotations.OfType<WaitAnnotation>());
    }
}
