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
        IResourceBuilder<ViteAppResource> employeePortal,
        IResourceBuilder<ViteAppResource> projectsPortal,
        IResourceBuilder<ProjectResource> operations,
        IResourceBuilder<ViteAppResource> operatorPortal,
        IResourceBuilder<MailPitContainerResource> mail,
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
        var employeeEndpoint = employeePortal.GetEndpoint(
            "http",
            KnownNetworkIdentifiers.LocalhostNetwork
        );
        var projectsEndpoint = projectsPortal.GetEndpoint(
            "http",
            KnownNetworkIdentifiers.LocalhostNetwork
        );
        var growthEndpoint = growthPortal.GetEndpoint(
            "http",
            KnownNetworkIdentifiers.LocalhostNetwork
        );
        var identity = AddKeycloak(builder, profile)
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

        ConfigureCustomerRealm(
            identity,
            server,
            clientSecret,
            mail,
            portalEndpoint,
            personnelEndpoint,
            hiringEndpoint,
            growthEndpoint,
            employeeEndpoint,
            projectsEndpoint
        );
    }

    internal static IResourceBuilder<KeycloakResource> AddKeycloak(
        IDistributedApplicationBuilder builder,
        AppHostProfile profile
    ) =>
        builder
            .AddKeycloak(
                "identity",
                port: profile.IdentityHttpPort,
                adminPassword: Infrastructure.AddSecret(builder, "keycloak-password", profile)
            )
            .WithImageTag("26.8.0")
            .WithEndpoint("management", endpoint => endpoint.Port = profile.IdentityManagementPort);

    internal static void ConfigureCustomerRealm(
        IResourceBuilder<KeycloakResource> identity,
        IResourceBuilder<ProjectResource> server,
        IResourceBuilder<ParameterResource> clientSecret,
        IResourceBuilder<MailPitContainerResource> mail,
        EndpointReference organization,
        EndpointReference personnel,
        EndpointReference hiring,
        EndpointReference growth,
        EndpointReference employee,
        EndpointReference projects
    )
    {
        // Self-registration proves mailbox ownership through Keycloak's verification email; the
        // server accepts only that email_verified claim as invitation-recipient proof.
        var smtp = mail.GetEndpoint("smtp", KnownNetworkIdentifiers.DefaultAspireContainerNetwork);

        // A healthy process alone does not prove the required realm was imported.
        identity
            .WithHttpHealthCheck(
                "/realms/umbrine/.well-known/openid-configuration",
                endpointName: "http"
            )
            .WithEnvironment("UMBRINE_CLIENT_SECRET", clientSecret)
            .WithEnvironment("UMBRINE_SMTP_HOST", smtp.Property(EndpointProperty.Host))
            .WithEnvironment("UMBRINE_SMTP_PORT", smtp.Property(EndpointProperty.Port));
        foreach (
            var (prefix, endpoint) in new[]
            {
                ("UMBRINE", organization),
                ("UMBRINE_PERSONNEL", personnel),
                ("UMBRINE_HIRING", hiring),
                ("UMBRINE_GROWTH", growth),
                ("UMBRINE_EMPLOYEE", employee),
                ("UMBRINE_PROJECTS", projects),
            }
        )
        {
            identity
                .WithEnvironment(
                    $"{prefix}_CALLBACK",
                    ReferenceExpression.Create($"{endpoint}/signin-oidc")
                )
                .WithEnvironment(
                    $"{prefix}_LOGOUT_CALLBACK",
                    ReferenceExpression.Create($"{endpoint}/signout-callback-oidc")
                );
        }

        server
            .WithEnvironment(
                "Oidc__Authority",
                ReferenceExpression.Create($"{identity.GetEndpoint("http")}/realms/umbrine")
            )
            .WithEnvironment("Oidc__ClientId", "umbrine-customer")
            .WithEnvironment("Oidc__ClientSecret", clientSecret)
            .WaitFor(identity);
    }
}
