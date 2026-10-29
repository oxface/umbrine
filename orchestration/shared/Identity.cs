using Aspire.Hosting;
using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.JavaScript;

namespace Umbrine.Orchestration;

internal static class Identity
{
    internal static void Configure(
        IDistributedApplicationBuilder builder,
        IResourceBuilder<ProjectResource> server,
        IResourceBuilder<ViteAppResource> organizationPortal,
        IResourceBuilder<ViteAppResource> personnelPortal,
        IResourceBuilder<ViteAppResource> hiringPortal,
        AppHostProfile profile
    )
    {
        var clientSecret = Infrastructure.AddSecret(builder, "oidc-client-secret", profile);
        var portalEndpoint = organizationPortal.GetEndpoint(
            "http",
            KnownNetworkIdentifiers.LocalhostNetwork
        );
        var personnelEndpoint = personnelPortal.GetEndpoint(
            "http",
            KnownNetworkIdentifiers.LocalhostNetwork
        );
        var hiringEndpoint = hiringPortal.GetEndpoint(
            "http",
            KnownNetworkIdentifiers.LocalhostNetwork
        );
        var identity = builder
            .AddKeycloak(
                "identity",
                port: profile.IdentityHttpPort,
                adminPassword: Infrastructure.AddSecret(builder, "keycloak-password", profile)
            )
            .WithImageTag("26.8.0")
            .WithEndpoint("management", endpoint => endpoint.Port = profile.IdentityManagementPort)
            .WithEnvironment(
                "UMBRINE_HIRING_CALLBACK",
                ReferenceExpression.Create($"{hiringEndpoint}/signin-oidc")
            )
            .WithEnvironment(
                "UMBRINE_HIRING_LOGOUT_CALLBACK",
                ReferenceExpression.Create($"{hiringEndpoint}/signout-callback-oidc")
            )
            .WithEnvironment(
                "UMBRINE_PERSONNEL_CALLBACK",
                ReferenceExpression.Create($"{personnelEndpoint}/signin-oidc")
            )
            .WithEnvironment(
                "UMBRINE_PERSONNEL_LOGOUT_CALLBACK",
                ReferenceExpression.Create($"{personnelEndpoint}/signout-callback-oidc")
            )
            .WithRealmImport(Path.Combine(builder.AppHostDirectory, "Keycloak"))
            .WithEnvironment("UMBRINE_CLIENT_SECRET", clientSecret)
            .WithEnvironment(
                "UMBRINE_CALLBACK",
                ReferenceExpression.Create($"{portalEndpoint}/signin-oidc")
            )
            .WithEnvironment(
                "UMBRINE_LOGOUT_CALLBACK",
                ReferenceExpression.Create($"{portalEndpoint}/signout-callback-oidc")
            );

        if (profile.PersistData)
        {
            identity.WithDataVolume("apphost-a4ac690c39-identity-data");
        }

        server
            .WithEnvironment(
                "Oidc__Authority",
                ReferenceExpression.Create($"{identity.GetEndpoint("http")}/realms/umbrine")
            )
            .WithEnvironment("Oidc__ClientId", "umbrine-customer")
            .WithEnvironment("Oidc__TrustLocalEmail", "true")
            .WithEnvironment("Oidc__ClientSecret", clientSecret)
            .WaitFor(identity);
    }
}
