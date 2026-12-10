using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Contracts;
using Umbrine.Personnel.Contracts;
using Umbrine.Personnel.Persistence;

namespace Umbrine.Personnel.Probation;

internal sealed partial class Probations
{
    public async Task<IReadOnlyList<ProbationPreset>> ListPresetsAsync(
        CancellationToken cancellationToken
    )
    {
        await EnsureCanReadPresetsAsync(cancellationToken);
        var rows = await db
            .ProbationPresets.AsNoTracking()
            .OrderBy(x => x.Name)
            .ThenBy(x => x.Id)
            .ToArrayAsync(cancellationToken);
        return rows.Select(ToPreset).ToArray();
    }

    public async Task<IReadOnlyList<ProbationSubject>> ListSubjectsAsync(
        CancellationToken cancellationToken
    )
    {
        var actor = await GetActorAsync(cancellationToken);
        actor.Require(ProbationPermissions.Prepare);
        var ownRecords = PeopleQueries.SubjectPersonIds(db, actor.Id);
        var subjects = RecordedPeople.Where(x =>
            x.ResponsibleHrUserIds.Contains(actor.Id) && !ownRecords.Contains(x.Id)
        );
        var employment = db.Set<EmploymentPeriodRow>().AsNoTracking();
        var openPeriods = employment.Where(x => x.EndOn == null);
        return await (
            from subject in subjects
            join period in openPeriods on subject.Id equals period.PersonId into periods
            from period in periods.DefaultIfEmpty()
            orderby subject.RecordedProfile!.DisplayName, subject.Id
            select new ProbationSubject(
                subject.Slug,
                subject.RecordedProfile!.DisplayName,
                period != null || employment.Any(x => x.PersonId == subject.Id),
                period == null ? null : new ProbationEmploymentPeriod(period.Id, period.StartOn)
            )
        ).ToArrayAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ProbationMember>> ListMembersAsync(
        CancellationToken cancellationToken
    )
    {
        var actor = await GetActorAsync(cancellationToken);
        actor.Require(ProbationPermissions.Prepare);
        if (
            (
                await responsibilities.ListResponsiblePersonIdsAsync(actor.Id, cancellationToken)
            ).Count == 0
        )
            return [];

        return (await members.ListActiveAsync(cancellationToken))
            .Select(x => new ProbationMember(x.UserId, x.DisplayName))
            .ToArray();
    }

    public async Task<IReadOnlyList<ProbationProfile>> ListProfilesAsync(
        string? search,
        CancellationToken cancellationToken
    )
    {
        await EnsureCanReadPresetsAsync(cancellationToken);
        var result = await profiles.ListAsync(new(0, 50), search, cancellationToken);
        return result.Items.Select(x => new ProbationProfile(x.Slug, x.Revision, x.Name)).ToArray();
    }

    public async Task<ProbationPreset> CreatePresetAsync(
        ProbationPresetSettings settings,
        CancellationToken cancellationToken
    )
    {
        var actor = await GetActorAsync(cancellationToken);
        actor.Require(ProbationPermissions.MaintainPresets);
        var name = await ValidatePresetAsync(settings, cancellationToken);
        var row = new ProbationPresetRow
        {
            OrganizationId = db.RequiredOrganization,
            Id = Guid.CreateVersion7(clock.GetUtcNow()),
            Name = name,
            DurationDays = settings.DurationDays,
        };
        row.SetPlan(settings.Plan);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        db.ProbationPresets.Add(row);
        var preset = ToPreset(row);
        StageAudit("probation-preset", row.Id, "probation-preset.created", preset);
        await SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return preset;
    }

    public async Task<ProbationPreset> SavePresetAsync(
        Guid id,
        SaveProbationPreset request,
        CancellationToken cancellationToken
    )
    {
        var actor = await GetActorAsync(cancellationToken);
        actor.Require(ProbationPermissions.MaintainPresets);
        var row = await db.ProbationPresets.SingleOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new ProbationNotFoundException();
        if (row.Version != request.ExpectedVersion)
            throw new PersonnelConflictException();

        var name = await ValidatePresetAsync(request.Settings, cancellationToken);

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        row.Name = name;
        row.DurationDays = request.Settings.DurationDays;
        row.SetPlan(request.Settings.Plan);
        row.Version++;
        var preset = ToPreset(row);
        StageAudit("probation-preset", row.Id, "probation-preset.revised", preset);
        await SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return preset;
    }

    private async Task<string> ValidatePresetAsync(
        ProbationPresetSettings settings,
        CancellationToken cancellationToken
    )
    {
        if (settings is null)
            throw new PersonnelValidationException("personnel.probation.preset-invalid");

        var name = ProbationRules.RequireText(
            settings.Name,
            160,
            "personnel.probation.preset-invalid"
        );
        if (settings.DurationDays is < 1 or > 730)
            throw new PersonnelValidationException("personnel.probation.preset-invalid");

        ProbationRules.ValidatePlan(settings.Plan, settings.DurationDays);
        await ValidateProfileAsync(settings.Plan.Review, cancellationToken);
        return name;
    }

    private async Task ValidateProfileAsync(
        ProbationReviewPlan plan,
        CancellationToken cancellationToken
    )
    {
        if (plan.Scope == ProbationReviewScope.FullJobProfile)
        {
            var profile = await profiles.GetAsync(
                plan.ProfileSlug!,
                plan.ProfileRevision!.Value,
                cancellationToken
            );
            if (profile.Content.Requirements.Count == 0)
                throw new PersonnelValidationException("personnel.probation.profile-empty");
        }
    }

    private async Task EnsureCanReadPresetsAsync(CancellationToken cancellationToken)
    {
        var actor = await GetActorAsync(cancellationToken);
        if (
            !(
                actor.Has(ProbationPermissions.MaintainPresets)
                || actor.Has(ProbationPermissions.Prepare)
            )
        )
            throw new AccessDeniedException();
    }

    private static ProbationPreset ToPreset(ProbationPresetRow row) =>
        new(row.Id, row.Version, new(row.Name, row.DurationDays, row.ReadPlan()));
}
