using System.Security.Claims;
using Gloaming.ActorIdentity;
using Gloaming.ActorIdentity.AspNetCore;
using Umbrine.Access.Contracts;

namespace Umbrine.Server;

internal sealed class ApplicationActorResolver(IAccountDirectory accounts, CurrentAccount current)
    : IHttpActorContextResolver
{
    public async ValueTask<ActorContext?> ResolveAsync(
        HttpContext context,
        CancellationToken cancellationToken
    )
    {
        var identities = context.User.Identities.Where(x => x.IsAuthenticated).ToArray();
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
        var user = await accounts.FindOrRegisterAsync(
            new ExternalIdentity(issuers[0].Value, subjects[0].Value),
            identities[0].FindFirst("name")?.Value,
            cancellationToken
        );
        current.Establish(user);

        return new ActorContext(Actor.Human(new ActorId(user.Id.ToString("D"))));
    }
}
