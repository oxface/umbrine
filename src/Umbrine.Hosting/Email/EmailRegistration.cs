using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;
using Umbrine.Access.Contracts;

namespace Umbrine.Hosting.Email;

public static class EmailRegistration
{
    public static void AddInvitationEmail(this IHostApplicationBuilder builder)
    {
        builder.AddManagedEmail();
        builder
            .Services.AddOptions<ManagedEmailOptions>()
            .Validate(
                value => IsHttpsOrigin(value.PublicOrigin),
                "Configure Email:PublicOrigin as the HTTPS portal origin."
            );
        builder.Services.AddTransient<IInvitationEmailSender, SmtpInvitationEmailSender>();
    }

    public static void AddManagedEmail(this IHostApplicationBuilder builder)
    {
        builder
            .Services.AddOptions<ManagedEmailOptions>()
            .BindConfiguration("Email")
            .Validate(
                value =>
                    !string.IsNullOrWhiteSpace(value.SmtpHost)
                    && value.SmtpPort is > 0 and <= 65535,
                "Configure Email:SmtpHost and Email:SmtpPort."
            )
            .Validate(
                value => MailboxAddress.TryParse(value.FromAddress, out _),
                "Configure Email:FromAddress."
            )
            .ValidateOnStart();
        builder.Services.AddTransient(sp => new ManagedEmailSender(
            sp.GetRequiredService<IOptions<ManagedEmailOptions>>(),
            sp.GetRequiredService<ILogger<ManagedEmailSender>>()
        ));
    }

    public static bool IsHttpsOrigin(string? value) =>
        Uri.TryCreate(value, UriKind.Absolute, out var origin)
        && origin.Scheme == Uri.UriSchemeHttps
        && origin.AbsolutePath == "/"
        && string.IsNullOrEmpty(origin.UserInfo)
        && string.IsNullOrEmpty(origin.Query)
        && string.IsNullOrEmpty(origin.Fragment);
}
