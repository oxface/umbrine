using System.Data;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Umbrine.Access.Contracts;
using Umbrine.Contracts;
using Umbrine.Personnel.Contracts;
using Umbrine.Projects.Contracts;
using Umbrine.Projects.Persistence;

namespace Umbrine.Projects.Imports;

internal sealed partial class ProjectImportOperations(
    ProjectsDbContext db,
    IBusinessPermissions permissions,
    IImportedPersonnelProfiles people,
    ProjectHistory history
) : IProjectBaselineImport
{
    public Task<BaselineImportPreview> PreviewAsync(
        ProjectImportDataset dataset,
        PreviewBaselineImport request,
        CancellationToken cancellationToken
    ) => RunAsync(dataset, request.Csv, null, cancellationToken);

    public Task<BaselineImportPreview> ApplyAsync(
        ProjectImportDataset dataset,
        ApplyBaselineImport request,
        CancellationToken cancellationToken
    ) => RunAsync(dataset, request.Csv, request.Revision ?? "", cancellationToken);

    private async Task<BaselineImportPreview> RunAsync(
        ProjectImportDataset dataset,
        string csv,
        string? revision,
        CancellationToken cancellationToken
    )
    {
        var permission = dataset switch
        {
            ProjectImportDataset.CustomerAccounts or ProjectImportDataset.Projects =>
                ProjectPermissions.ManageCatalogue,
            ProjectImportDataset.Assignments => ProjectPermissions.ManageAssignments,
            _ => throw new ProjectValidationException("import.project-dataset-invalid"),
        };
        if (!await permissions.IsAllowedAsync(permission, cancellationToken))
            throw new AccessDeniedException();

        await using var transaction = revision is null
            ? await db.Database.BeginTransactionAsync(
                IsolationLevel.RepeatableRead,
                cancellationToken
            )
            : await ProjectParticipationTransaction.BeginAsync(db, cancellationToken);
        var plan = await (
            dataset switch
            {
                ProjectImportDataset.CustomerAccounts => PrepareAccountsAsync(
                    csv,
                    cancellationToken
                ),
                ProjectImportDataset.Projects => PrepareProjectsAsync(csv, cancellationToken),
                ProjectImportDataset.Assignments => PrepareAssignmentsAsync(csv, cancellationToken),
                _ => throw new ProjectValidationException("import.project-dataset-invalid"),
            }
        );
        if (revision is null)
            return plan.Preview;

        if (plan.Preview.Revision is null || plan.Preview.Revision != revision)
            throw new ProjectImportConflictException();

        foreach (var change in plan.Changes)
            change();

        try
        {
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ProjectImportConflictException();
        }
        catch (DbUpdateException error)
            when (error.InnerException
                    is PostgresException
                    {
                        SqlState: PostgresErrorCodes.UniqueViolation,
                        ConstraintName: "ux_customer_accounts_import_source_key"
                            or "ux_projects_import_source_key"
                            or "ux_assignments_import_source_key",
                    }
            )
        {
            throw new ProjectImportConflictException();
        }

        return plan.Preview;
    }

    private static ImportPlan PrepareRows<T>(
        string csv,
        BaselineCsv.Input input,
        T state,
        Func<BaselineCsv.Row, (BaselineImportRow Result, Action? Change)> prepare
    )
    {
        var results = input.Errors.ToList();
        var changes = new List<Action>();
        foreach (var row in input.Rows)
        {
            try
            {
                var (result, change) = prepare(row);
                results.Add(result);
                if (change is not null)
                    changes.Add(change);
            }
            catch (ProjectValidationException error)
            {
                results.Add(BaselineCsv.Invalid(row.Record, error.Code, row.SourceKey));
            }
        }

        return new(BaselineCsv.Preview(csv, results, state), changes);
    }

    private static BaselineImportRow ToResult(
        BaselineCsv.Row row,
        string name,
        string? detail,
        BaselineImportAction action
    ) => new(row.Record, row.SourceKey, name, detail, action);

    private sealed record ImportPlan(BaselineImportPreview Preview, List<Action> Changes);
}
