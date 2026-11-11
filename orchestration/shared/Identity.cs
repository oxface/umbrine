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
        IResourceBuilder<ViteAppResource> growthPortal,
        IResourceBuilder<ProjectResource> operations,
        IResourceBuilder<ViteAppResource> operatorPortal,
        AppHostProfile profile
    )
    {
        var workforceSecret = Infrastructure.AddSecret(builder, "workforce-client-secret", profile);
        var workforcePassword = Infrastructure.AddSecret(
            builder,
            "workforce-admin-password",
            profile
        );
        var workforceEndpoint = operatorPortal.GetEndpoint(
            "http",
            KnownNetworkIdentifiers.LocalhostNetwork
        );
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
        var growthEndpoint = growthPortal.GetEndpoint(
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
            // A healthy process alone does not prove the required realms were imported.
            .WithHttpHealthCheck(
                "/realms/umbrine/.well-known/openid-configuration",
                endpointName: "http"
            )
            .WithHttpHealthCheck(
                "/realms/umbrine-workforce/.well-known/openid-configuration",
                endpointName: "http"
            )
            .WithEnvironment("UMBRINE_WORKFORCE_SECRET", workforceSecret)
            .WithEnvironment("UMBRINE_WORKFORCE_PASSWORD", workforcePassword)
            .WithEnvironment(
                "UMBRINE_WORKFORCE_CALLBACK",
                ReferenceExpression.Create($"{workforceEndpoint}/signin-oidc")
            )
            .WithEnvironment(
                "UMBRINE_WORKFORCE_LOGOUT",
                ReferenceExpression.Create($"{workforceEndpoint}/signout-callback-oidc")
            )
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
            .WithEnvironment(
                "UMBRINE_GROWTH_CALLBACK",
                ReferenceExpression.Create($"{growthEndpoint}/signin-oidc")
            )
            .WithEnvironment(
                "UMBRINE_GROWTH_LOGOUT_CALLBACK",
                ReferenceExpression.Create($"{growthEndpoint}/signout-callback-oidc")
            )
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
            // The persisted /data volume shadows image-layer copies from WithRealmImport.
            // Mount imports independently so newly added realms are visible on every restart.
            identity
                .WithDataVolume("apphost-a4ac690c39-identity-data")
                .WithBindMount(
                    Path.Combine(builder.AppHostDirectory, "Keycloak"),
                    "/opt/keycloak/data/import",
                    isReadOnly: true
                );
        }
        else
        {
            identity.WithRealmImport(Path.Combine(builder.AppHostDirectory, "Keycloak"));
        }

        operations
            .WithEnvironment(
                "Oidc__Authority",
                ReferenceExpression.Create(
                    $"{identity.GetEndpoint("http")}/realms/umbrine-workforce"
                )
            )
            .WithEnvironment("Oidc__ClientId", "umbrine-workforce")
            .WithEnvironment("Oidc__ClientSecret", workforceSecret)
            .WaitFor(identity);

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
