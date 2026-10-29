using Aspire.Hosting;
using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.JavaScript;

namespace Umbrine.Orchestration;

internal static class Mail
{
    internal static void Configure(
        IDistributedApplicationBuilder builder,
        IResourceBuilder<ProjectResource> worker,
        IResourceBuilder<ViteAppResource> portal,
        AppHostProfile profile
    )
    {
        var mail = builder
            .AddMailPit("mail", httpPort: profile.MailHttpPort, smtpPort: profile.MailSmtpPort)
            .WithImageTag("v1.27.4");
        var smtp = mail.GetEndpoint("smtp");
        worker
            .WithEnvironment("Email__SmtpHost", smtp.Property(EndpointProperty.Host))
            .WithEnvironment("Email__SmtpPort", smtp.Property(EndpointProperty.Port))
            .WithEnvironment("Email__RequireStartTls", "false")
            .WithEnvironment("Email__FromAddress", "invitations@umbrine.local")
            .WithEnvironment(
                "Email__PublicOrigin",
                portal.GetEndpoint("http", KnownNetworkIdentifiers.LocalhostNetwork)
            )
            .WaitFor(mail);
    }
}
