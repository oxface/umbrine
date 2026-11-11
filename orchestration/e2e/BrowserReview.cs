using Aspire.Hosting;
using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.JavaScript;
using Microsoft.Extensions.Configuration;

namespace Umbrine.E2E;

internal static class BrowserReview
{
    public static void Configure(IDistributedApplicationBuilder builder)
    {
        var repository = Path.GetFullPath("../..", builder.AppHostDirectory);
        var organization = builder.CreateResourceBuilder<ViteAppResource>("organization-portal");
        var personnel = builder.CreateResourceBuilder<ViteAppResource>("personnel-portal");
        var growth = builder.CreateResourceBuilder<ViteAppResource>("growth-portal");
        var hiring = builder.CreateResourceBuilder<ViteAppResource>("hiring-portal");
        var identity = builder.CreateResourceBuilder<ContainerResource>("identity");
        var review = builder
            .AddExecutable("browser-review", "node", repository, "eng/browser-review/setup.mjs")
            .WithEnvironment(
                "UMBRINE_REVIEW_ORGANIZATION_ORIGIN",
                organization.GetEndpoint("http", KnownNetworkIdentifiers.LocalhostNetwork)
            )
            .WithEnvironment(
                "UMBRINE_REVIEW_PERSONNEL_ORIGIN",
                personnel.GetEndpoint("http", KnownNetworkIdentifiers.LocalhostNetwork)
            )
            .WithEnvironment(
                "UMBRINE_REVIEW_HIRING_ORIGIN",
                hiring.GetEndpoint("http", KnownNetworkIdentifiers.LocalhostNetwork)
            )
            .WithEnvironment(
                "UMBRINE_REVIEW_IDENTITY_ORIGIN",
                identity.GetEndpoint("http", KnownNetworkIdentifiers.LocalhostNetwork)
            )
            .WaitFor(organization)
            .WaitFor(personnel)
            .WithEnvironment(
                "UMBRINE_REVIEW_GROWTH_ORIGIN",
                growth.GetEndpoint("http", KnownNetworkIdentifiers.LocalhostNetwork)
            )
            .WaitFor(growth)
            .WaitFor(hiring)
            .ExcludeFromManifest();

        if (!builder.Configuration.GetValue<bool>("BrowserReview:Seed"))
            review.WithExplicitStart();
    }
}
