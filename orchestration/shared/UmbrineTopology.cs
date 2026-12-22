using Aspire.Hosting;
using Aspire.Hosting.ApplicationModel;

namespace Umbrine.Orchestration;

public static class UmbrineTopology
{
    public static void Configure(
        IDistributedApplicationBuilder builder,
        AppHostProfile profile,
        IResourceBuilder<ProjectResource> server,
        IResourceBuilder<ProjectResource> migrator,
        IResourceBuilder<ProjectResource> worker,
        IResourceBuilder<ProjectResource> operations
    )
    {
        var infrastructure = Infrastructure.Add(builder, profile);
        CustomerApplications.ConfigureBackend(server, migrator, worker, infrastructure, profile);

        // Add each customer portal explicitly here, with its own application path and endpoint.
        var organizationPortal = CustomerApplications.AddOrganizationPortal(
            builder,
            server,
            profile
        );
        var personnelPortal = CustomerApplications.AddPersonnelPortal(builder, server, profile);
        var hiringPortal = CustomerApplications.AddHiringPortal(builder, server, profile);
        var growthPortal = CustomerApplications.AddGrowthPortal(builder, server, profile);
        var employeePortal = CustomerApplications.AddPortal(
            builder,
            server,
            "employee-portal",
            "apps/employee",
            profile.EmployeePortalHttpsPort
        );
        var projectsPortal = CustomerApplications.AddPortal(
            builder,
            server,
            "projects-portal",
            "apps/projects",
            profile.ProjectsPortalHttpsPort
        );
        var helpPortal = CustomerApplications.AddHelpPortal(builder, profile);
        helpPortal.WithEnvironment(
            "VITE_ORGANIZATION_ORIGIN",
            organizationPortal.GetEndpoint("http", KnownNetworkIdentifiers.LocalhostNetwork)
        );
        foreach (
            var portal in new[]
            {
                organizationPortal,
                personnelPortal,
                hiringPortal,
                growthPortal,
                employeePortal,
                projectsPortal,
            }
        )
        {
            portal.WithEnvironment(
                "VITE_HELP_ORIGIN",
                helpPortal.GetEndpoint("http", KnownNetworkIdentifiers.LocalhostNetwork)
            );
            portal.WithEnvironment(
                "VITE_ORGANIZATION_ORIGIN",
                organizationPortal.GetEndpoint("http", KnownNetworkIdentifiers.LocalhostNetwork)
            );
            portal.WithEnvironment(
                "VITE_PERSONNEL_ORIGIN",
                personnelPortal.GetEndpoint("http", KnownNetworkIdentifiers.LocalhostNetwork)
            );
            portal.WithEnvironment(
                "VITE_GROWTH_ORIGIN",
                growthPortal.GetEndpoint("http", KnownNetworkIdentifiers.LocalhostNetwork)
            );
            portal.WithEnvironment(
                "VITE_EMPLOYEE_ORIGIN",
                employeePortal.GetEndpoint("http", KnownNetworkIdentifiers.LocalhostNetwork)
            );
            portal.WithEnvironment(
                "VITE_HIRING_ORIGIN",
                hiringPortal.GetEndpoint("http", KnownNetworkIdentifiers.LocalhostNetwork)
            );
            portal.WithEnvironment(
                "VITE_PROJECTS_ORIGIN",
                projectsPortal.GetEndpoint("http", KnownNetworkIdentifiers.LocalhostNetwork)
            );
        }

        operations
            .WithReference(infrastructure.OperatorConnection, connectionName: "Operator")
            .WithReference(infrastructure.DataProtection, connectionName: "DataProtection")
            .WithEnvironment("ASPNETCORE_ENVIRONMENT", "Development")
            .WithEnvironment(
                "BrowserReview__Environment",
                profile == AppHostProfile.EndToEnd ? "e2e" : "local"
            )
            .WithHttpEndpoint(port: profile.OperatorHttpPort, name: "http")
            .WithHttpsEndpoint(port: profile.OperatorHttpsPort, name: "https")
            .WithHttpHealthCheck("/health")
            .WaitForCompletion(migrator);
        var operatorPortal = CustomerApplications.AddPortal(
            builder,
            operations,
            "operator-portal",
            "apps/operator",
            profile.OperatorPortalHttpsPort
        );
        operatorPortal.WithEnvironment(
            "VITE_HELP_ORIGIN",
            helpPortal.GetEndpoint("http", KnownNetworkIdentifiers.LocalhostNetwork)
        );

        var mail = Mail.Configure(
            builder,
            worker,
            server,
            organizationPortal,
            growthPortal,
            personnelPortal,
            employeePortal,
            projectsPortal,
            hiringPortal,
            profile
        );
        Identity.Configure(
            builder,
            server,
            organizationPortal,
            personnelPortal,
            hiringPortal,
            growthPortal,
            employeePortal,
            projectsPortal,
            operations,
            operatorPortal,
            mail,
            profile
        );
    }
}
