using Umbrine.Access.Contracts;

namespace Umbrine.Server;

internal sealed class CurrentAccount : IInvitationRecipient
{
    private ApplicationUser? user;

    public string? VerifiedEmail { get; private set; }

    internal ApplicationUser RequireUser() =>
        user
        ?? throw new InvalidOperationException(
            "The authenticated account has not been established."
        );

    internal void Establish(ApplicationUser account, string? verifiedEmail)
    {
        ArgumentNullException.ThrowIfNull(account);

        if (user is not null)
            throw new InvalidOperationException(
                "An account can only be established once in a request scope."
            );

        user = account;
        VerifiedEmail = verifiedEmail;
    }
}
