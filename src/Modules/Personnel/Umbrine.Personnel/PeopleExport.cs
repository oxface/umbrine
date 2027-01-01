using System.Text.Json;
using Gloaming.ActorIdentity;
using Gloaming.Auditing.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Contracts;
using Umbrine.Contracts;
using Umbrine.Personnel.Contracts;
using Umbrine.Personnel.Persistence;

namespace Umbrine.Personnel;

internal sealed class PeopleExport(
    PersonnelDbContext db,
    IBusinessPermissions permissions,
    IActorContextAccessor actors,
    TimeProvider clock
) : IPeopleExport
{
    private const string Dataset = "people";

    // Increase this when the columns or their meaning change.
    private const int DatasetVersion = 1;

    private static readonly string[] Header =
    [
        "person_id",
        "person_source_key",
        "display_name",
        "contact_email",
    ];

    public async Task<CsvFile> ExportAsync(CancellationToken cancellationToken)
    {
        if (!await permissions.IsAllowedAsync(PersonnelPermissions.Manage, cancellationToken))
            throw new AccessDeniedException();

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var people = await db
            .People.AsNoTracking()
            .Where(person => person.RecordedProfile != null)
            .OrderBy(person => person.RecordedProfile!.DisplayName)
            .ThenBy(person => person.Id)
            .Take(CsvExport.MaxRows + 1)
            .Select(person => new
            {
                person.Id,
                person.ImportSourceKey,
                person.RecordedProfile!.DisplayName,
                person.RecordedProfile.ContactEmail,
            })
            .ToArrayAsync(cancellationToken);
        if (people.Length > CsvExport.MaxRows)
            throw new PersonnelValidationException("export.too-many-rows");

        var now = clock.GetUtcNow();
        var file = new CsvFile(
            CsvExport.FileName(Dataset, now),
            CsvExport.Write(
                Header,
                people.Select(person =>
                    new object?[]
                    {
                        person.Id,
                        person.ImportSourceKey,
                        person.DisplayName,
                        person.ContactEmail,
                    }
                )
            )
        );

        StageExportEvent(now, people.Length);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return file;
    }

    private void StageExportEvent(DateTimeOffset now, int rowCount) =>
        new EfAudit<PersonnelDbContext>(db).Stage(
            new AuditEntry(
                Guid.CreateVersion7(now),
                now,
                actors.Current,
                "personnel",
                "people.exported",
                "export",
                // Person history matches the subject key alone, so an export never uses a person's ID.
                Guid.CreateVersion7(now).ToString("D"),
                1,
                JsonSerializer.SerializeToElement(
                    new PeopleExportedV1(
                        Dataset,
                        DatasetVersion,
                        new Dictionary<string, string>(),
                        rowCount
                    )
                ),
                tenantKey: db.RequiredOrganization.ToString("D")
            )
        );

    private sealed record PeopleExportedV1(
        string Dataset,
        int DatasetVersion,
        IReadOnlyDictionary<string, string> Parameters,
        int RowCount
    );
}
