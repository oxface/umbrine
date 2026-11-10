using Microsoft.EntityFrameworkCore;
using Umbrine.Hiring.Contracts.InterviewMethods;
using Umbrine.Hiring.Persistence;

namespace Umbrine.Hiring.InterviewMethods;

internal static class InterviewMethodQueries
{
    /// <summary>Loads organization style and only the admitted current author's personal method.</summary>
    /// <remarks>The caller must admit the current human to its business feature first. This grants no library access.</remarks>
    internal static async Task<InterviewMethodContext> GetContextAsync(
        HiringDbContext db,
        Guid currentAuthorId,
        CancellationToken cancellationToken
    )
    {
        var organization = await db
            .OrganizationInterviewMethods.AsNoTracking()
            .SingleOrDefaultAsync(cancellationToken);
        var personal = await db
            .PersonalInterviewMethods.AsNoTracking()
            .SingleOrDefaultAsync(row => row.OwnerId == currentAuthorId, cancellationToken);
        return new(organization?.Instructions ?? "", personal?.Instructions ?? "");
    }
}
