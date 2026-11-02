using Microsoft.EntityFrameworkCore;
using Umbrine.Hiring.Criteria;
using Umbrine.Hiring.Persistence;

namespace Umbrine.Hiring.Interviewers;

internal static class InterviewerQueries
{
    internal static IQueryable<InterviewerExpertise> Registry(HiringDbContext db) =>
        db.InterviewerExpertise.AsNoTracking();

    internal static IQueryable<InterviewerExpertise> ExpertiseFor(
        HiringDbContext db,
        IEnumerable<Guid> personIds
    ) => Registry(db).Where(x => personIds.Contains(x.PersonId));

    internal static IQueryable<CriterionRubric> Rubrics(
        HiringDbContext db,
        string[] criterionSlugs
    ) =>
        from criterion in db.Criteria.AsNoTracking()
        join revision in db.Revisions.AsNoTracking()
            on new { criterion.OrganizationId, CriterionId = criterion.Id } equals new
            {
                revision.OrganizationId,
                revision.CriterionId,
            }
        where criterionSlugs.Contains(criterion.Slug)
        select new CriterionRubric { Slug = criterion.Slug, Revision = revision };

    internal sealed record CriterionRubric
    {
        public required string Slug { get; init; }
        public required CriterionRevisionRow Revision { get; init; }
    }
}
