using Gloaming.ActorIdentity;
using Umbrine.Access.Contracts;
using Umbrine.Inference;
using Umbrine.Inference.Allowance;

namespace Umbrine.Server.Inference;

/// <summary>Authorizes customer reads and opt-out changes without exposing workforce funding operations.</summary>
internal sealed class CustomerInferenceAllowance(
    IOrganizationAccess organizations,
    IOrganizationInferenceAllowance allowances,
    IInferenceChatClients clients,
    IActorContextAccessor actors
)
{
    internal async Task<OrganizationInferenceAllowanceOverview> GetAsync(
        CancellationToken cancellationToken
    )
    {
        var organization = await organizations.GetAsync(cancellationToken);
        return Describe(
            await allowances.GetAsync(organization.Id, cancellationToken),
            organization.CanAdminister
        );
    }

    internal async Task<OrganizationInferenceAllowanceOverview> ChangeAsync(
        ChangeOrganizationInferenceSetting change,
        CancellationToken cancellationToken
    )
    {
        var organization = await organizations.GetAsync(cancellationToken);
        if (!organization.CanAdminister)
            throw new AccessDeniedException();

        var result = await allowances.ChangeAsync(
            organization.Id,
            change,
            actors.Current,
            cancellationToken
        );
        return Describe(result, organization.CanAdminister);
    }

    private OrganizationInferenceAllowanceOverview Describe(
        OrganizationInferenceAllowanceOverview overview,
        bool canManage
    ) =>
        overview with
        {
            IsAvailable = overview.IsAvailable && clients.IsAvailable,
            CanManage = canManage,
        };
}
