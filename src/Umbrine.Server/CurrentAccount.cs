using Umbrine.Access.Contracts;

namespace Umbrine.Server;

internal sealed class CurrentAccount
{
    private ApplicationUser? user;

    internal ApplicationUser RequireUser() =>
        user
        ?? throw new InvalidOperationException(
            "The authenticated account has not been established."
        );

    internal void Establish(ApplicationUser account)
    {
        ArgumentNullException.ThrowIfNull(account);

        if (user is not null)
            throw new InvalidOperationException(
                "An account can only be established once in a request scope."
            );

        user = account;
    }
}
