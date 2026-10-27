using System.Net.Mail;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using Gloaming.ActorIdentity;
using Gloaming.Auditing.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Contracts;
using Umbrine.Personnel.Contracts;
using Umbrine.Personnel.Persistence;

namespace Umbrine.Personnel;

internal sealed partial class People(
    PersonnelDbContext db,
    IBusinessPermissions permissions,
    IActorContextAccessor actors,
    TimeProvider clock
) : IPeople
{
    public async Task<IReadOnlyList<PersonSummary>> ListAsync(CancellationToken cancellationToken)
    {
        await Require(false, cancellationToken);

        return await db
            .People.AsNoTracking()
            .OrderBy(x => x.RecordedName ?? x.DraftName)
            .ThenBy(x => x.Id)
            .Select(x => new PersonSummary(
                x.Id,
                x.Slug,
                x.RecordedName ?? x.DraftName,
                x.RecordedName == null ? "Draft" : "Registered",
                x.DraftName != x.RecordedName || x.DraftEmail != x.RecordedEmail,
                x.Version
            ))
            .ToArrayAsync(cancellationToken);
    }

    public async Task<PersonDetail> GetAsync(string slug, CancellationToken cancellationToken)
    {
        await Require(false, cancellationToken);

        return Detail(await Find(slug, cancellationToken));
    }

    public async Task<PersonDetail> CreateAsync(
        PersonProfile draft,
        CancellationToken cancellationToken
    )
    {
        await Require(true, cancellationToken);
        draft = Bounded(draft);

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var now = clock.GetUtcNow();
        var row = new PersonRow
        {
            OrganizationId = db.RequiredOrganization,
            Id = Guid.CreateVersion7(now),
            Slug = Address(draft.DisplayName),
            DraftName = draft.DisplayName,
            DraftEmail = draft.ContactEmail,
        };
        db.People.Add(row);
        Stage(row, "person.created", new PersonCreatedV1(row.Version, draft));

        await Save(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return Detail(row);
    }

    public async Task<PersonDetail> SaveDraftAsync(
        string slug,
        SavePersonDraft draft,
        CancellationToken cancellationToken
    )
    {
        await Require(true, cancellationToken);
        var profile = Bounded(draft.Profile);

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var row = await Find(slug, cancellationToken);
        CheckVersion(row, draft.ExpectedVersion);
        if (row.DraftName == profile.DisplayName && row.DraftEmail == profile.ContactEmail)
            return Detail(row);

        row.DraftName = profile.DisplayName;
        row.DraftEmail = profile.ContactEmail;
        row.Version++;
        Stage(row, "person.draft-saved", new PersonDraftSavedV1(row.Version, profile));

        await Save(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return Detail(row);
    }

    public async Task<PersonDetail> ApplyAsync(
        string slug,
        long expectedVersion,
        CancellationToken cancellationToken
    )
    {
        await Require(true, cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var row = await Find(slug, cancellationToken);
        CheckVersion(row, expectedVersion);
        var name = row.DraftName.Trim();
        var email = string.IsNullOrWhiteSpace(row.DraftEmail) ? null : row.DraftEmail.Trim();
        if (name.Length == 0)
            throw new PersonnelValidationException(
                "Enter a display name before applying the profile."
            );
        if (
            email is not null
            && (
                !MailAddress.TryCreate(email, out var address)
                || !string.Equals(address.Address, email, StringComparison.OrdinalIgnoreCase)
                || !address.Host.Contains('.', StringComparison.Ordinal)
            )
        )
            throw new PersonnelValidationException(
                "Enter a valid contact email or leave it empty."
            );
        if (
            row.RecordedName == name
            && row.RecordedEmail == email
            && row.DraftName == name
            && row.DraftEmail == email
        )
            return Detail(row);

        row.RecordedName = row.DraftName = name;
        row.RecordedEmail = row.DraftEmail = email;
        row.Version++;
        Stage(
            row,
            "person.profile-applied",
            new PersonProfileAppliedV1(row.Version, new PersonProfile(name, email))
        );
        await Save(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return Detail(row);
    }

    public async Task<IReadOnlyList<PersonHistoryEntry>> HistoryAsync(
        string slug,
        CancellationToken cancellationToken
    )
    {
        await Require(false, cancellationToken);
        var person = await Find(slug, cancellationToken);
        var key = person.Id.ToString("D");
        var rows = await db.Set<AuditRecord>()
            .AsNoTracking()
            .Where(x => x.SubjectKey == key)
            .OrderByDescending(x => x.OccurredAt)
            .ThenByDescending(x => x.Id)
            .Take(100)
            .ToArrayAsync(cancellationToken);
        return rows.Select(x => new PersonHistoryEntry(
                x.Id,
                x.OccurredAt,
                x.ActorKey!,
                x.Action,
                x.SchemaVersion,
                (x.Action, x.SchemaVersion) switch
                {
                    ("person.created", 1) => x.Details.Deserialize<PersonCreatedV1>()!,
                    ("person.draft-saved", 1) => x.Details.Deserialize<PersonDraftSavedV1>()!,
                    ("person.profile-applied", 1) =>
                        x.Details.Deserialize<PersonProfileAppliedV1>()!,
                    _ => new UnknownPersonHistory(),
                }
            ))
            .ToArray();
    }

    private async Task Require(bool manage, CancellationToken token)
    {
        if (await permissions.IsAllowedAsync(PersonnelPermissions.Manage, token))
            return;
        if (!manage && await permissions.IsAllowedAsync(PersonnelPermissions.View, token))
            return;
        throw new AccessDeniedException();
    }

    private async Task<PersonRow> Find(string slug, CancellationToken token) =>
        await db.People.SingleOrDefaultAsync(x => x.Slug == slug, token)
        ?? throw new PersonNotFoundException();

    private static void CheckVersion(PersonRow row, long expected)
    {
        if (row.Version != expected)
            throw new PersonnelConflictException();
    }

    private void Stage(PersonRow row, string action, PersonHistoryDetails details)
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
                "accepted",
                1,
                JsonSerializer.SerializeToElement(details, details.GetType()),
                tenantKey: row.OrganizationId.ToString("D")
            )
        );
    }

    private async Task Save(CancellationToken token)
    {
        try
        {
            await db.SaveChangesAsync(token);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new PersonnelConflictException();
        }
    }

    private static PersonDetail Detail(PersonRow row) =>
        new(
            row.Id,
            row.Slug,
            new PersonProfile(row.DraftName, row.DraftEmail),
            row.RecordedName is null
                ? null
                : new PersonProfile(row.RecordedName, row.RecordedEmail),
            row.Version
        );

    private static PersonProfile Bounded(PersonProfile draft)
    {
        if (draft.DisplayName.Length > 200 || draft.ContactEmail?.Length > 254)
            throw new PersonnelValidationException(
                "Keep the name within 200 characters and the email within 254 characters."
            );
        return draft with
        {
            ContactEmail = string.IsNullOrEmpty(draft.ContactEmail) ? null : draft.ContactEmail,
        };
    }

    private static string Address(string name)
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
