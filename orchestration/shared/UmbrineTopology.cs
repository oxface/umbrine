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
        IResourceBuilder<ProjectResource> worker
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
        Mail.Configure(builder, worker, organizationPortal, profile);
        Identity.Configure(builder, server, organizationPortal, profile);
    }
}
