using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Contracts;
using Umbrine.Growth.Contracts;
using Umbrine.Growth.Framework;

namespace Umbrine.Growth.PerformanceReviews;

internal sealed partial class PerformanceReviews
{
    public async Task<Umbrine.Contracts.PagedResult<SkillSummary>> SkillsAsync(
        Umbrine.Contracts.PageRequest page,
        string? search,
        CancellationToken cancellationToken
    )
    {
        if (
            !await permissions.IsAllowedAsync(
                PerformanceReviewPermissions.Prepare,
                cancellationToken
            )
        )
            throw new AccessDeniedException();
        var query =
            from skill in db.Skills.AsNoTracking()
            join revision in db.SkillRevisions.AsNoTracking()
                on new { SkillId = skill.Id, Number = skill.PublishedNumber } equals new
                {
                    revision.SkillId,
                    Number = (int?)revision.Number,
                }

            where
                !skill.IsArchived
                && revision.IsPublished
                && (
                    search == null
                    || EF.Functions.ILike(
                        revision.Name,
                        "%"
                            + search.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_")
                            + "%",
                        "\\"
                    )
                )
            select new
            {
                skill.Slug,
                revision.Name,
                skill.PublishedNumber,
                skill.Version,
                skill.IsArchived,
            };
        return new(
            await query
                .OrderBy(x => x.Name)
                .ThenBy(x => x.Slug)
                .Skip(page.Offset)
                .Take(page.PageSize)
                .Select(x => new SkillSummary(
                    x.Slug,
                    x.Name,
                    false,
                    x.PublishedNumber,
                    x.Version,
                    x.IsArchived
                ))
                .ToArrayAsync(cancellationToken),
            page.PageIndex,
            page.PageSize,
            await query.CountAsync(cancellationToken)
        );
    }

    public async Task<SkillRevision> SkillAsync(
        string slug,
        int revision,
        CancellationToken cancellationToken
    )
    {
        if (
            !await permissions.IsAllowedAsync(
                PerformanceReviewPermissions.Prepare,
                cancellationToken
            )
        )
            throw new AccessDeniedException();
        var skill = await db
            .Skills.AsNoTracking()
            .SingleOrDefaultAsync(x => x.Slug == slug && !x.IsArchived, cancellationToken)
            ?? throw new GrowthNotFoundException();
        var definition = await db
            .SkillRevisions.AsNoTracking()
            .SingleOrDefaultAsync(
                x => x.SkillId == skill.Id && x.Number == revision && x.IsPublished,
                cancellationToken
            )
            ?? throw new GrowthNotFoundException();
        return new(definition.Number, definition.ToDraft(), true);
    }

    public async Task<PerformanceReviewDetail> SavePreparationAsync(
        Guid id,
        SaveReviewPreparation request,
        CancellationToken cancellationToken
    )
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var result = await SavePreparationCoreAsync(id, request, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return result;
    }

    // Requires the caller's transaction; locks the review and flushes business/audit changes without committing.
    private async Task<PerformanceReviewDetail> SavePreparationCoreAsync(
        Guid id,
        SaveReviewPreparation request,
        CancellationToken cancellationToken
    )
    {
        var row = await LockAsync(id, cancellationToken);
        var access = await AdmitAsync(row, cancellationToken);
        if (!access.Prepare)
            throw new AccessDeniedException();
        row.EnsureVersion(request.ExpectedVersion);
        if (row.State != PerformanceReviewState.Draft)
            throw new GrowthConflictException();
        var content = request.Content;
        ValidatePreparation(content);
        if (
            await AnySubjectAccountAsync(
                row.PersonId,
                content.CoordinatorUserIds.Select(x => (Guid?)x),
                cancellationToken
            )
        )
            throw new GrowthValidationException("growth.review.independent-reviewers-required");

        row.Title = content.Title;
        row.Reason = content.Reason;
        row.IsPartial = content.IsPartial;
        row.DueOn = content.DueOn;
        var currentProfile = await ResolveProfileAsync(content.CurrentProfile, cancellationToken);
        var targetProfile = await ResolveProfileAsync(content.TargetProfile, cancellationToken);
        row.CurrentProfile =
            currentProfile == null ? null : JsonSerializer.SerializeToDocument(currentProfile);
        row.TargetProfile =
            targetProfile == null ? null : JsonSerializer.SerializeToDocument(targetProfile);
        row.ConsolidatorUserId = content.ConsolidatorUserId;
        row.ApproverUserId = content.ApproverUserId;
        row.CoordinatorUserIds = content.CoordinatorUserIds.Distinct().ToArray();
        var activeMembers = (await members.ListActiveAsync(cancellationToken)).ToDictionary(x =>
            x.UserId
        );
        foreach (
            var stage in row.Stages.Where(x => !content.Stages.Any(s => s.Key == x.Key)).ToArray()
        )
            row.Stages.Remove(stage);
        foreach (
            var participant in row
                .Participants.Where(x =>
                    !content.Stages.Any(s =>
                        s.Key == x.StageKey && s.Participants.Any(p => p.UserId == x.UserId)
                    )
                )
                .ToArray()
        )
            row.Participants.Remove(participant);
        for (var position = 0; position < content.Stages.Count; position++)
        {
            var item = content.Stages[position];
            var stage = row.Stages.SingleOrDefault(x => x.Key == item.Key);
            if (stage is null)
            {
                stage = new()
                {
                    OrganizationId = row.OrganizationId,
                    ReviewId = row.Id,
                    Key = item.Key,
                };
                row.Stages.Add(stage);
            }

            stage.Name = item.Name;
            stage.Position = position;
            foreach (var member in item.Participants)
            {
                if (!activeMembers.TryGetValue(member.UserId, out var candidate))
                    throw new GrowthValidationException("growth.review.member-unavailable");
                var participant = row.Participants.SingleOrDefault(x =>
                    x.StageKey == item.Key && x.UserId == member.UserId
                );
                if (participant is null)
                {
                    participant = new()
                    {
                        OrganizationId = row.OrganizationId,
                        ReviewId = row.Id,
                        Id = Guid.CreateVersion7(clock.GetUtcNow()),
                        StageKey = item.Key,
                        UserId = member.UserId,
                        Name = candidate.DisplayName,
                    };
                    row.Participants.Add(participant);
                }

                participant.Required = member.Required;
            }
        }

        await PinScopeAsync(row, content.Skills, cancellationToken);
        row.Version++;
        var detail = await PersistAsync(
            row,
            access,
            "review.preparation-saved",
            "",
            cancellationToken
        );
        return detail;
    }

    private async Task PinScopeAsync(
        PerformanceReview row,
        IReadOnlyList<ReviewSkillSelection> selections,
        CancellationToken cancellationToken
    )
    {
        foreach (
            var scope in row
                .Skills.Where(x => !selections.Any(s => s.SkillSlug == x.SkillSlug))
                .ToArray()
        )
            row.Skills.Remove(scope);
        foreach (var selection in selections)
        {
            var retained = row.Skills.SingleOrDefault(x => x.SkillSlug == selection.SkillSlug);
            if (
                retained is not null
                && retained.Revision == selection.Revision
                && retained.TargetLevelKey == selection.TargetLevelKey
                && retained.PointKeys.Order().SequenceEqual(selection.PointKeys.Order())
            )
                continue;

            var skill = await db.Skills.SingleOrDefaultAsync(
                x => x.Slug == selection.SkillSlug && !x.IsArchived,
                cancellationToken
            ) ?? throw new GrowthValidationException("growth.review.skill-unavailable");
            var revision = await db.SkillRevisions.SingleOrDefaultAsync(
                x => x.SkillId == skill.Id && x.Number == selection.Revision && x.IsPublished,
                cancellationToken
            ) ?? throw new GrowthValidationException("growth.review.published-rubric-required");
            var definition = revision.ToDraft();
            var target = definition.Levels.SingleOrDefault(x => x.Key == selection.TargetLevelKey)
                ?? throw new GrowthValidationException("growth.review.target-level-required");
            var allPoints = definition
                .Levels.SelectMany(x => x.Points)
                .Select(x => x.Key)
                .ToHashSet();
            if (
                selection.PointKeys.Distinct().Count() != selection.PointKeys.Count
                || selection.PointKeys.Any(x => !allPoints.Contains(x))
            )
                throw new GrowthValidationException("growth.review.point-outside-scope");
            var scope = row.Skills.SingleOrDefault(x => x.SkillSlug == selection.SkillSlug);
            if (scope is null)
            {
                scope = new()
                {
                    OrganizationId = row.OrganizationId,
                    ReviewId = row.Id,
                    SkillSlug = skill.Slug,
                };
                row.Skills.Add(scope);
            }

            scope.SkillId = skill.Id;
            scope.Revision = revision.Number;
            scope.Name = definition.Name;
            scope.TargetLevelKey = target.Key;
            scope.PointKeys = selection.PointKeys.ToArray();
            scope.Definition = JsonSerializer.SerializeToDocument(definition);
            var tags = await db
                .SkillTags.Where(x => x.SkillId == skill.Id)
                .Join(
                    db.Tags,
                    a => a.TagId,
                    t => t.Id,
                    (a, t) => new SkillTag(t.Id, t.Name, t.Group, t.Version)
                )
                .ToArrayAsync(cancellationToken);
            scope.Classification = JsonSerializer.SerializeToDocument(tags);
        }
    }

    private static void ValidatePreparation(ReviewPreparation content)
    {
        if (
            content.Title.Length > 300
            || content.Reason.Length > 8000
            || content.Stages.Count > 24
            || content.Skills.Count > 500
            || content.CoordinatorUserIds.Count > 100
            || content.Stages.Select(x => x.Key).Distinct().Count() != content.Stages.Count
            || content.Skills.Select(x => x.SkillSlug).Distinct().Count() != content.Skills.Count
            || content.Stages.Any(x =>
                string.IsNullOrWhiteSpace(x.Key)
                || x.Key.Length > 100
                || x.Name.Length > 300
                || x.Participants.Count > 100
                || x.Participants.Select(p => p.UserId).Distinct().Count() != x.Participants.Count
            )
        )
            throw new GrowthValidationException("growth.review.preparation-invalid");
    }

    public async Task<PerformanceReviewDetail> InitiateAsync(
        Guid id,
        long expectedVersion,
        CancellationToken cancellationToken
    )
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var row = await LockAsync(id, cancellationToken);
        var access = await AdmitAsync(row, cancellationToken);
        if (!access.Prepare)
            throw new AccessDeniedException();
        row.EnsureVersion(expectedVersion);
        if (row.State != PerformanceReviewState.Draft)
            throw new GrowthConflictException();
        if (
            string.IsNullOrWhiteSpace(row.Title)
            || row.Skills.Count == 0
            || row.Stages.Count == 0
            || row.Stages.Any(s =>
                string.IsNullOrWhiteSpace(s.Name)
                || !row.Participants.Any(p => p.StageKey == s.Key && p.Required)
            )
            || row.ConsolidatorUserId == null
            || row.ApproverUserId == null
        )
            throw new GrowthValidationException("growth.review.preparation-incomplete");
        var subject = (await people.ListAsync(cancellationToken)).SingleOrDefault(x =>
            x.Id == row.PersonId && x.IsAvailable
        ) ?? throw new GrowthValidationException("growth.review.person-unavailable");
        foreach (var participant in row.Participants)
        {
            participant.IsSelfAssessment = participant.UserId == subject.UserId;
            var permission =
                participant.UserId == subject.UserId
                    ? GrowthPermissions.ManageOwnRoadmap
                    : PerformanceReviewPermissions.Contribute;
            // Only the current link self-assesses; a formerly linked account cannot assess the person.
            if (
                (
                    !participant.IsSelfAssessment
                    && await IsSubjectAccountAsync(
                        row.PersonId,
                        participant.UserId,
                        cancellationToken
                    )
                )
                || !await readiness.IsReadyAsync(participant.UserId, permission, cancellationToken)
            )
                throw new GrowthValidationException("growth.review.participant-not-ready");
            if (
                participant.UserId == subject.UserId
                && row.Participants.Any(x =>
                    x.StageKey == participant.StageKey && x.UserId != participant.UserId
                )
            )
                throw new GrowthValidationException("growth.review.self-assessment-separate-stage");
        }

        if (
            await AnySubjectAccountAsync(
                row.PersonId,
                [
                    row.ConsolidatorUserId,
                    row.ApproverUserId,
                    .. row.CoordinatorUserIds.Select(x => (Guid?)x),
                ],
                cancellationToken
            )
            || !await readiness.IsReadyAsync(
                row.ConsolidatorUserId.Value,
                PerformanceReviewPermissions.Consolidate,
                cancellationToken
            )
            || !await readiness.IsReadyAsync(
                row.ApproverUserId.Value,
                PerformanceReviewPermissions.Approve,
                cancellationToken
            )
        )
            throw new GrowthValidationException("growth.review.independent-reviewers-required");
        await LockReviewPersonAsync(row.PersonId, cancellationToken);
        if (
            await db
                .PerformanceReviews.IgnoreAutoIncludes()
                .AnyAsync(
                    x =>
                        x.Id != id
                        && x.PersonId == row.PersonId
                        && x.State != PerformanceReviewState.Draft
                        && x.State != PerformanceReviewState.Closed
                        && x.State != PerformanceReviewState.Cancelled,
                    cancellationToken
                )
        )
            throw new GrowthValidationException("growth.review.already-active");
        await AssembleSourcesAsync(row, access, cancellationToken);
        row.MoveTo(PerformanceReviewState.Assessing);
        row.EmployeePreparationPrivate = false;
        row.ActiveStage = 0;
        row.Version++;
        var detail = await PersistAsync(row, access, "review.initiated", "", cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return detail;
    }
}
