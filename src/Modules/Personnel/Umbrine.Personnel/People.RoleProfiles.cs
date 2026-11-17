using Umbrine.Contracts;
using Umbrine.Growth.Contracts;
using Umbrine.Personnel.Contracts;

namespace Umbrine.Personnel;

internal sealed partial class People : IPersonRoleProfiles
{
    public async Task<PersonRoleAssignments> GetRolesAsync(
        string slug,
        CancellationToken cancellationToken
    )
    {
        await EnsureCanViewPeopleAsync(cancellationToken);
        return Roles(await GetRequiredPersonAsync(slug, cancellationToken));
    }

    Task<PersonRoleAssignments> IPersonRoleProfiles.GetAsync(
        string personSlug,
        CancellationToken cancellationToken
    ) => GetRolesAsync(personSlug, cancellationToken);

    public async Task<PagedResult<PersonRoleProfileReference>> ProfilesAsync(
        PageRequest page,
        string? search,
        CancellationToken cancellationToken
    )
    {
        await RequireRoleAssignmentAsync(cancellationToken);
        var profiles = await roleProfiles.ListAsync(page, search, cancellationToken);
        return new(
            profiles
                .Items.Select(x => new PersonRoleProfileReference(x.Slug, x.Revision, x.Name))
                .ToArray(),
            profiles.PageIndex,
            profiles.PageSize,
            profiles.TotalCount
        );
    }

    public async Task<PersonRoleAssignments> AssignAsync(
        string personSlug,
        AssignPersonRoleProfile request,
        CancellationToken cancellationToken
    )
    {
        await RequireRoleAssignmentAsync(cancellationToken);
        if (
            string.IsNullOrWhiteSpace(request.Reason)
            || request.Reason.Length > 4000
            || request.JobTitle.Length > 200
            || request.CareerLevel.Length > 100
            || request.EndsOn < request.StartsOn
        )
            throw new PersonnelValidationException("personnel.role.invalid");
        var profile = await roleProfiles.GetAsync(
            request.ProfileSlug,
            request.Revision,
            cancellationToken
        );
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var row = await GetRequiredPersonAsync(personSlug, cancellationToken);
        EnsureVersionMatches(row, request.ExpectedVersion);
        if (row.RecordedProfile is null)
            throw new PersonnelValidationException("personnel.role.applied-required");
        var assignments = Roles(row).Assignments;
        if (
            assignments.Count >= 500
            || assignments.Any(x =>
                x.Profile.Slug == profile.Reference.Slug
                && x.StartsOn <= (request.EndsOn ?? DateOnly.MaxValue)
                && request.StartsOn <= (x.EndsOn ?? DateOnly.MaxValue)
            )
        )
            throw new PersonnelValidationException("personnel.role.overlap");
        var assignment = new PersonRoleAssignment(
            Guid.CreateVersion7(clock.GetUtcNow()),
            new(profile.Reference.Slug, profile.Reference.Revision, profile.Reference.Name),
            request.JobTitle.Trim(),
            request.CareerLevel.Trim(),
            request.StartsOn,
            request.EndsOn
        );
        row.AddRoleAssignment(
            new Persistence.PersonRoleAssignmentRow
            {
                OrganizationId = row.OrganizationId,
                PersonId = row.Id,
                Id = assignment.Id,
                Position = row.RoleAssignments.Count,
                ProfileSlug = assignment.Profile.Slug,
                ProfileRevision = assignment.Profile.Revision,
                ProfileName = assignment.Profile.Name,
                JobTitle = assignment.JobTitle,
                CareerLevel = assignment.CareerLevel,
                StartsOn = assignment.StartsOn,
                EndsOn = assignment.EndsOn,
            }
        );
        row.Version++;
        StageHistoryEntry(
            row,
            "person.role-assigned",
            new PersonRoleAssignmentChangedV1(row.Version, assignment, request.Reason.Trim())
        );
        await SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Roles(row);
    }

    public async Task<PersonRoleAssignments> EndAsync(
        string personSlug,
        Guid assignmentId,
        EndPersonRoleProfile request,
        CancellationToken cancellationToken
    )
    {
        await RequireRoleAssignmentAsync(cancellationToken);
        if (string.IsNullOrWhiteSpace(request.Reason) || request.Reason.Length > 4000)
            throw new PersonnelValidationException("personnel.role.invalid");
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var row = await GetRequiredPersonAsync(personSlug, cancellationToken);
        EnsureVersionMatches(row, request.ExpectedVersion);
        var assignments = Roles(row).Assignments;
        var assignment =
            assignments.SingleOrDefault(x => x.Id == assignmentId)
            ?? throw new PersonNotFoundException();
        if (assignment.EndsOn != null || request.EndsOn < assignment.StartsOn)
            throw new PersonnelValidationException("personnel.role.invalid");
        assignment = assignment with { EndsOn = request.EndsOn };
        row.RoleAssignments.Single(x => x.Id == assignmentId).EndsOn = request.EndsOn;
        row.Version++;
        StageHistoryEntry(
            row,
            "person.role-ended",
            new PersonRoleAssignmentChangedV1(row.Version, assignment, request.Reason.Trim())
        );
        await SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Roles(row);
    }

    private static PersonRoleAssignments Roles(Persistence.PersonRow row) =>
        new(
            row.Version,
            row.RoleAssignments.OrderBy(x => x.Position)
                .Select(x => new PersonRoleAssignment(
                    x.Id,
                    new(x.ProfileSlug, x.ProfileRevision, x.ProfileName),
                    x.JobTitle,
                    x.CareerLevel,
                    x.StartsOn,
                    x.EndsOn
                ))
                .ToArray()
        );

    private async Task RequireRoleAssignmentAsync(CancellationToken cancellationToken)
    {
        await EnsureCanViewPeopleAsync(cancellationToken);
        if (
            !await permissions.IsAllowedAsync(
                PersonnelPermissions.AssignRoleProfile,
                cancellationToken
            )
        )
            throw new Umbrine.Access.Contracts.AccessDeniedException();
    }
}
