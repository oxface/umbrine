using Aspire.Hosting;
using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.JavaScript;

namespace Umbrine.Orchestration;

internal static class Mail
{
    /// <summary>Adds the Mailpit relay that receives every local and test email.</summary>
    internal static IResourceBuilder<MailPitContainerResource> AddRelay(
        IDistributedApplicationBuilder builder,
        AppHostProfile profile
    ) =>
        builder
            .AddMailPit("mail", httpPort: profile.MailHttpPort, smtpPort: profile.MailSmtpPort)
            .WithImageTag("v1.27.4");

    internal static IResourceBuilder<MailPitContainerResource> Configure(
        IDistributedApplicationBuilder builder,
        IResourceBuilder<ProjectResource> worker,
        IResourceBuilder<ProjectResource> server,
        IResourceBuilder<ViteAppResource> organizationPortal,
        IResourceBuilder<ViteAppResource> growthPortal,
        IResourceBuilder<ViteAppResource> personnelPortal,
        IResourceBuilder<ViteAppResource> employeePortal,
        IResourceBuilder<ViteAppResource> projectsPortal,
        IResourceBuilder<ViteAppResource> hiringPortal,
        AppHostProfile profile
    )
    {
        var mail = AddRelay(builder, profile);
        var smtp = mail.GetEndpoint("smtp");
        ConfigureSmtp(worker, smtp, "invitations@umbrine.local")
            .WithEnvironment(
                "Email__PublicOrigin",
                organizationPortal.GetEndpoint("http", KnownNetworkIdentifiers.LocalhostNetwork)
            )
            .WaitFor(mail);

        ConfigureSmtp(server, smtp, "notifications@umbrine.local")
            .WithEnvironment("ReviewReminderEmail__Enabled", "true")
            .WithEnvironment(
                "ReviewReminderEmail__OrganizationOrigin",
                organizationPortal.GetEndpoint("http", KnownNetworkIdentifiers.LocalhostNetwork)
            )
            .WithEnvironment(
                "ReviewReminderEmail__GrowthOrigin",
                growthPortal.GetEndpoint("http", KnownNetworkIdentifiers.LocalhostNetwork)
            )
            .WithEnvironment(
                "ReviewReminderEmail__PersonnelOrigin",
                personnelPortal.GetEndpoint("http", KnownNetworkIdentifiers.LocalhostNetwork)
            )
            .WithEnvironment(
                "ReviewReminderEmail__EmployeeOrigin",
                employeePortal.GetEndpoint("http", KnownNetworkIdentifiers.LocalhostNetwork)
            )
            .WithEnvironment(
                "ReviewReminderEmail__ProjectsOrigin",
                projectsPortal.GetEndpoint("http", KnownNetworkIdentifiers.LocalhostNetwork)
            )
            .WithEnvironment(
                "ReviewReminderEmail__HiringOrigin",
                hiringPortal.GetEndpoint("http", KnownNetworkIdentifiers.LocalhostNetwork)
            );
        if (profile == AppHostProfile.EndToEnd)
            server.WithEnvironment("ReviewReminderEmail__ScanInterval", "00:00:02");

        return mail;
    }

    private static IResourceBuilder<ProjectResource> ConfigureSmtp(
        IResourceBuilder<ProjectResource> service,
        EndpointReference smtp,
        string from
    ) =>
        service
            .WithEnvironment("Email__SmtpHost", smtp.Property(EndpointProperty.Host))
            .WithEnvironment("Email__SmtpPort", smtp.Property(EndpointProperty.Port))
            .WithEnvironment("Email__RequireStartTls", "false")
            .WithEnvironment("Email__FromAddress", from);
}
