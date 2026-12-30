using System.Net.Mail;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using Gloaming.ActorIdentity;
using Gloaming.Auditing.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Umbrine.Access.Contracts;
using Umbrine.Personnel.Contracts;
using Umbrine.Personnel.Onboarding;
using Umbrine.Personnel.Persistence;

namespace Umbrine.Personnel;

internal sealed partial class People(
    PersonnelDbContext db,
    IBusinessPermissions permissions,
    IOrganizationAccess organizations,
    IOrganizationMemberDirectory members,
    IOrganizationStructure organizationStructure,
    IImportedStructureDefinitions importedStructure,
    OnboardingManagerResults onboardingManagerResults,
    IPersonnelResponsibilities responsibilities,
    IActorContextAccessor actors,
    TimeProvider clock,
    Umbrine.Growth.Contracts.IConfirmedSkillLevels confirmedLevels,
    Umbrine.Growth.Contracts.IJobProfileDirectory jobProfiles
) : IPeople, IPersonnelBaselineImport
{
    public async Task<IReadOnlyList<PersonSummary>> ListAsync(CancellationToken cancellationToken)
    {
        await EnsureCanViewPeopleAsync(cancellationToken);

        return await PeopleQueries.Summaries(db).ToArrayAsync(cancellationToken);
    }

    public async Task<PersonDetail> GetAsync(string slug, CancellationToken cancellationToken)
    {
        await EnsureCanViewPeopleAsync(cancellationToken);

        return await GetPersonDetailAsync(
            await GetRequiredPersonAsync(slug, cancellationToken),
            cancellationToken
        );
    }

    public async Task<PersonDetail> CreateAsync(
        PersonProfile draft,
        CancellationToken cancellationToken
    )
    {
        await EnsureCanManagePeopleAsync(cancellationToken);
        draft = ValidateAndNormalizeProfile(draft);

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var now = clock.GetUtcNow();
        var row = new PersonRow
        {
            OrganizationId = db.RequiredOrganization,
            Id = Guid.CreateVersion7(now),
            Slug = CreatePersonSlug(draft.DisplayName),
            DraftProfile = draft,
        };
        db.People.Add(row);
        StageHistoryEntry(row, "person.created", new PersonCreatedV1(row.Version, draft));

        await SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return await GetPersonDetailAsync(row, cancellationToken);
    }

    public async Task<PersonDetail> SaveDraftAsync(
        string slug,
        SavePersonDraft draft,
        CancellationToken cancellationToken
    )
    {
        await EnsureCanManagePeopleAsync(cancellationToken);
        var profile = ValidateAndNormalizeProfile(draft.Profile);

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var row = await GetRequiredPersonAsync(slug, cancellationToken);
        EnsureVersionMatches(row, draft.ExpectedVersion);
        if (row.DraftProfile == profile)
            return await GetPersonDetailAsync(row, cancellationToken);

        row.DraftProfile = profile;
        row.Version++;
        StageHistoryEntry(row, "person.draft-saved", new PersonDraftSavedV1(row.Version, profile));

        await SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return await GetPersonDetailAsync(row, cancellationToken);
    }

    public async Task<PersonDetail> ApplyAsync(
        string slug,
        long expectedVersion,
        CancellationToken cancellationToken
    )
    {
        await EnsureCanManagePeopleAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var row = await GetRequiredPersonAsync(slug, cancellationToken);
        EnsureVersionMatches(row, expectedVersion);
        var profile = ReadRecordedProfile(row.DraftProfile);
        if (row.RecordedProfile == profile && row.DraftProfile == profile)
            return await GetPersonDetailAsync(row, cancellationToken);

        row.RecordedProfile = row.DraftProfile = profile;
        row.Version++;
        StageHistoryEntry(
            row,
            "person.profile-applied",
            new PersonProfileAppliedV1(row.Version, profile)
        );
        await SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return await GetPersonDetailAsync(row, cancellationToken);
    }

    public async Task<IReadOnlyList<PersonHistoryEntry>> HistoryAsync(
        string slug,
        CancellationToken cancellationToken
    )
    {
        await EnsureCanViewPeopleAsync(cancellationToken);
        var person = await GetRequiredPersonAsync(slug, cancellationToken);
        var key = person.Id.ToString("D");
        var rows = await db.Set<AuditRecord>()
            .AsNoTracking()
            .Where(x => x.SubjectKey == key)
            .OrderByDescending(x => x.OccurredAt)
            .ThenByDescending(x => x.Id)
            .Take(100)
            .ToArrayAsync(cancellationToken);
        var canViewDepartureDetails =
            rows.Any(x => x.Action == "employment.end-recorded")
            && await MayManageOffboardingAsync(person, cancellationToken);
        var canViewCorrectionEvidence =
            rows.Any(x => x.Action == "employment.correction-proposed")
            && (await GetCorrectionAuthorityAsync(person, cancellationToken)).CanReview;
        return rows.Select(x => new PersonHistoryEntry(
                x.Id,
                x.OccurredAt,
                x.ActorKey!,
                x.Action,
                x.SchemaVersion,
                (x.Action, x.SchemaVersion) switch
                {
                    ("person.responsible-hr-changed", 1) =>
                        x.Details.Deserialize<PersonResponsibleHrChangedV1>()!,
                    ("person.role-assigned" or "person.role-ended", 1) =>
                        x.Details.Deserialize<PersonJobProfileAssignmentChangedV1>()!,
                    ("person.created", 1) => x.Details.Deserialize<PersonCreatedV1>()!,
                    ("person.draft-saved", 1) => x.Details.Deserialize<PersonDraftSavedV1>()!,
                    ("person.profile-applied", 1) =>
                        x.Details.Deserialize<PersonProfileAppliedV1>()!,
                    ("person.profile-imported", 1) =>
                        x.Details.Deserialize<PersonProfileImportedV1>()!,
                    ("person.account-linked", 1) => x.Details.Deserialize<PersonAccountLinkedV1>()!,
                    ("person.account-unlinked", 1) =>
                        x.Details.Deserialize<PersonAccountUnlinkedV1>()!,
                    ("employment.confirmed-hire-recorded", 1) =>
                        x.Details.Deserialize<EmploymentRecordedV1>()!,
                    ("employment.existing-recorded", 1) =>
                        x.Details.Deserialize<ExistingEmploymentRecordedV1>()!,
                    ("employment.correction-proposed", 1) => canViewCorrectionEvidence
                        ? x.Details.Deserialize<EmploymentCorrectionProposedV1>()!
                        : x.Details.Deserialize<EmploymentCorrectionProposedV1>()! with
                        {
                            EvidenceReference = null,
                            Reason = null,
                        },
                    ("employment.correction-applied", 1) =>
                        x.Details.Deserialize<EmploymentCorrectionAppliedV1>()!,
                    ("employment.correction-withdrawn", 1) =>
                        x.Details.Deserialize<EmploymentCorrectionWithdrawnV1>()!,
                    ("employment.date-changed", 1) =>
                        x.Details.Deserialize<EmploymentDateChangedV1>()!,
                    ("employment.end-recorded", 1) => canViewDepartureDetails
                        ? x.Details.Deserialize<EmploymentEndRecordedV1>()!
                        : x.Details.Deserialize<EmploymentEndRecordedV1>()! with
                        {
                            Reason = null,
                            DepartureReason = null,
                        },
                    ("person.affiliation-imported", 1) =>
                        x.Details.Deserialize<PersonAffiliationImportedV1>()!,
                    ("person.manager-imported", 1) =>
                        x.Details.Deserialize<PersonManagerImportedV1>()!,
                    ("person.affiliation-changed", 1) =>
                        x.Details.Deserialize<PersonAffiliationChangedV1>()!,
                    ("person.reporting-line-changed", 1) =>
                        x.Details.Deserialize<PersonReportingLineChangedV1>()!,
                    _ => new UnknownPersonHistory(),
                }
            ))
            .ToArray();
    }

    /// <summary>Requires people viewing or management authority in the current organization.</summary>
    private async Task EnsureCanViewPeopleAsync(CancellationToken cancellationToken)
    {
        if (
            await permissions.IsAllowedAsync(PersonnelPermissions.Manage, cancellationToken)
            || await permissions.IsAllowedAsync(PersonnelPermissions.View, cancellationToken)
        )
            return;
        throw new AccessDeniedException();
    }

    private async Task EnsureCanManagePeopleAsync(CancellationToken cancellationToken)
    {
        if (!await permissions.IsAllowedAsync(PersonnelPermissions.Manage, cancellationToken))
            throw new AccessDeniedException();
    }

    private async Task<PersonRow> GetRequiredPersonAsync(
        string slug,
        CancellationToken cancellationToken
    ) =>
        await db.People.SingleOrDefaultAsync(x => x.Slug == slug, cancellationToken)
        ?? throw new PersonNotFoundException();

    private static void EnsureVersionMatches(PersonRow row, long expected)
    {
        if (row.Version != expected)
            throw new PersonnelConflictException();
    }

    private void StageHistoryEntry(PersonRow row, string action, PersonHistoryDetails details)
    {
        var now = clock.GetUtcNow();
        new EfAudit<PersonnelDbContext>(db).Stage(
            new AuditEntry(
                Guid.CreateVersion7(now),
                now,
                actors.Current,
                "personnel",
                action,
                "person",
                row.Id.ToString("D"),
                1,
                JsonSerializer.SerializeToElement(details, details.GetType()),
                tenantKey: row.OrganizationId.ToString("D")
            )
        );
    }

    private async Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException error)
            when (error.InnerException
                    is PostgresException
                    {
                        SqlState: PostgresErrorCodes.UniqueViolation,
                        ConstraintName: "ux_people_linked_account"
                    }
            )
        {
            throw new PersonAccountConflictException("personnel.account.already-linked");
        }
        catch (DbUpdateConcurrencyException error)
            when (error.GetBaseException()
                    is not PostgresException { SqlState: PostgresErrorCodes.SerializationFailure }
            )
        {
            throw new PersonnelConflictException();
        }
    }

    private async Task<PersonDetail> GetPersonDetailAsync(
        PersonRow row,
        CancellationToken cancellationToken
    )
    {
        PersonAccountLink? link = null;
        if (row.LinkedUserId is { } userId)
        {
            var member = await members.FindAsync(userId, cancellationToken);
            link = new PersonAccountLink(userId, member?.DisplayName, member?.IsActive ?? false);
        }

        var responsibleHr = new List<PersonResponsibleHr>();
        foreach (var hrUserId in row.ResponsibleHrUserIds)
        {
            var member = await members.FindAsync(hrUserId, cancellationToken);
            responsibleHr.Add(new(hrUserId, member?.DisplayName, member?.IsActive ?? false));
        }

        return new(
            row.Id,
            row.Slug,
            row.DraftProfile,
            row.RecordedProfile,
            link,
            responsibleHr
                .OrderBy(x => x.DisplayName, StringComparer.Ordinal)
                .ThenBy(x => x.UserId)
                .ToArray(),
            row.Version
        );
    }

    private static PersonProfile ReadRecordedProfile(PersonProfile draft)
    {
        var name = draft.DisplayName.Trim();
        var email = string.IsNullOrWhiteSpace(draft.ContactEmail)
            ? null
            : draft.ContactEmail.Trim();
        if (name.Length == 0)
            throw new PersonnelValidationException("personnel.profile.name-required");
        if (
            email is not null
            && (
                !MailAddress.TryCreate(email, out var address)
                || !string.Equals(address.Address, email, StringComparison.OrdinalIgnoreCase)
                || !address.Host.Contains('.', StringComparison.Ordinal)
            )
        )
            throw new PersonnelValidationException("personnel.profile.email-invalid");
        return new(name, email);
    }

    private static PersonProfile ValidateAndNormalizeProfile(PersonProfile draft)
    {
        if (draft.DisplayName.Length > 200 || draft.ContactEmail?.Length > 254)
            throw new PersonnelValidationException("personnel.profile.too-long");
        return draft with
        {
            ContactEmail = string.IsNullOrEmpty(draft.ContactEmail) ? null : draft.ContactEmail,
        };
    }

    private static string CreatePersonSlug(string name)
    {
        var stem = NonAddressCharacters().Replace(name.ToLowerInvariant(), "-").Trim('-');
        if (stem.Length == 0)
            stem = "person";
        return stem[..Math.Min(stem.Length, 90)].TrimEnd('-')
            + "-"
            + Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(6));
    }

    [GeneratedRegex("[^a-z0-9]+", RegexOptions.CultureInvariant)]
    private static partial Regex NonAddressCharacters();
}
