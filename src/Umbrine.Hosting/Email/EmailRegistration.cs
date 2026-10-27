using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using MimeKit;
using Umbrine.Access.Contracts;

namespace Umbrine.Hosting.Email;

public static class EmailRegistration
{
    public static void AddInvitationEmail(this IHostApplicationBuilder builder)
    {
        var options = builder
            .Services.AddOptions<InvitationEmailOptions>()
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
            .Validate(
                value =>
                    Uri.TryCreate(value.PublicOrigin, UriKind.Absolute, out var origin)
                    && origin.Scheme == Uri.UriSchemeHttps
                    && origin.AbsolutePath == "/"
                    && string.IsNullOrEmpty(origin.UserInfo)
                    && string.IsNullOrEmpty(origin.Query)
                    && string.IsNullOrEmpty(origin.Fragment),
                "Configure Email:PublicOrigin as the HTTPS portal origin."
            );
        options.ValidateOnStart();

        builder.Services.AddTransient<IInvitationEmailSender, SmtpInvitationEmailSender>();
    }
}
