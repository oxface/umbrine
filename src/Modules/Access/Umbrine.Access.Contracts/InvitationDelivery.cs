namespace Umbrine.Access.Contracts;

public sealed record InvitationEmail(
    string Recipient,
    string OrganizationName,
    string Token,
    DateTimeOffset ExpiresAt
);

// Host adapters protect retained secrets and perform SMTP. Business transactions never send mail.
public interface IInvitationEmailProtector
{
    string Protect(InvitationEmail email);
    InvitationEmail Unprotect(string ciphertext);
}

public interface IInvitationEmailSender
{
    Task SendAsync(Guid deliveryId, InvitationEmail email, CancellationToken cancellationToken);
}
