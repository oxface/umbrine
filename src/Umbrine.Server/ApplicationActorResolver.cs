using System.Security.Claims;
using Gloaming.ActorIdentity;
using Gloaming.ActorIdentity.AspNetCore;
using Umbrine.Access.Contracts;

namespace Umbrine.Server;

internal sealed record InvitationRecipientPolicy(bool TrustLocalEmail, string? Authority);

internal sealed class ApplicationActorResolver(
    IAccountDirectory accounts,
    CurrentAccount current,
    InvitationRecipientPolicy policy
) : IHttpActorContextResolver
{
    public async ValueTask<ActorContext?> ResolveAsync(
        HttpContext context,
        CancellationToken cancellationToken
    )
    {
        var identity = ReadIdentity(context.User, policy);
        if (identity is null)
            return null;

        var user = await accounts.FindOrRegisterAsync(
            identity.Identity,
            identity.Name,
            cancellationToken
        );
        current.Establish(user, identity.VerifiedEmail);

        return new ActorContext(Actor.Human(new ActorId(user.Id.ToString("D"))));
    }

    internal static SignInIdentity? ReadIdentity(
        ClaimsPrincipal principal,
        InvitationRecipientPolicy policy
    )
    {
        var identities = principal.Identities.Where(x => x.IsAuthenticated).ToArray();
        if (identities.Length != 1)
            return null;
        var issuers = identities[0].FindAll("iss").ToArray();
        var subjects = identities[0].FindAll("sub").ToArray();
        if (
            issuers.Length != 1
            || subjects.Length != 1
            || string.IsNullOrWhiteSpace(issuers[0].Value)
            || string.IsNullOrWhiteSpace(subjects[0].Value)
        )
            return null;

        var emails = identities[0].FindAll("email").ToArray();
        var verified = identities[0].FindAll("email_verified").ToArray();
        var verifiedEmail =
            emails.Length == 1
            && (
                (
                    policy.TrustLocalEmail
                    && string.Equals(issuers[0].Value, policy.Authority, StringComparison.Ordinal)
                )
                || (
                    verified.Length == 1
                    && bool.TryParse(verified[0].Value, out var isVerified)
                    && isVerified
                )
            )
                ? emails[0].Value
                : null;
        return new(
            new ExternalIdentity(issuers[0].Value, subjects[0].Value),
            identities[0].FindFirst("name")?.Value,
            verifiedEmail
        );
    }

    internal sealed record SignInIdentity(
        ExternalIdentity Identity,
        string? Name,
        string? VerifiedEmail
    );
}
