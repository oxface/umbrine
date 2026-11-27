using Microsoft.EntityFrameworkCore;
using Umbrine.Contracts;
using Umbrine.Projects.Catalogue;
using Umbrine.Projects.Contracts;

namespace Umbrine.Projects.Imports;

internal sealed partial class ProjectImportOperations
{
    private async Task<ImportPlan> PrepareAccountsAsync(
        string csv,
        CancellationToken cancellationToken
    )
    {
        var input = BaselineCsv.Read(csv, "customer_account_source_key_v1", "name");
        var keys = input.Rows.Select(row => row.SourceKey).ToArray();
        var accounts = await db
            .CustomerAccounts.Where(account =>
                account.ImportSourceKey != null && keys.Contains(account.ImportSourceKey)
            )
            .ToDictionaryAsync(account => account.ImportSourceKey!, cancellationToken);
        var state = new
        {
            db.OrganizationId,
            Accounts = accounts
                .Values.OrderBy(account => account.Id)
                .Select(account => new
                {
                    account.Id,
                    account.ImportSourceKey,
                    account.Name,
                    account.ClosedAt,
                }),
        };

        return PrepareRows(
            csv,
            input,
            state,
            row =>
            {
                var name = ProjectLabels.Require(
                    row.Fields[1],
                    "projects.customer-account.name-invalid"
                );
                var existing = accounts.GetValueOrDefault(row.SourceKey);
                if (existing is null)
                    return (
                        ToResult(row, name, null, BaselineImportAction.Create),
                        () => CreateImportedAccount(row.SourceKey, name)
                    );

                if (existing.Name == name)
                    return (ToResult(row, name, null, BaselineImportAction.Unchanged), null);

                existing.EnsureOpen();
                return (
                    ToResult(row, name, null, BaselineImportAction.Update),
                    () => RenameImportedAccount(existing, row.SourceKey, name)
                );
            }
        );
    }

    private async Task<ImportPlan> PrepareProjectsAsync(
        string csv,
        CancellationToken cancellationToken
    )
    {
        var input = BaselineCsv.Read(
            csv,
            "project_source_key_v1",
            "name",
            "customer_account_source_key"
        );
        var keys = input.Rows.Select(row => row.SourceKey).ToArray();
        var accountKeys = input.Rows.Select(row => row.Fields[2].Trim()).Distinct().ToArray();
        var projects = await db
            .Projects.Where(project =>
                project.ImportSourceKey != null && keys.Contains(project.ImportSourceKey)
            )
            .ToDictionaryAsync(project => project.ImportSourceKey!, cancellationToken);
        var accounts = await db
            .CustomerAccounts.AsNoTracking()
            .Where(account =>
                account.ImportSourceKey != null && accountKeys.Contains(account.ImportSourceKey)
            )
            .ToDictionaryAsync(account => account.ImportSourceKey!, cancellationToken);
        var state = new
        {
            db.OrganizationId,
            Projects = projects
                .Values.OrderBy(project => project.Id)
                .Select(project => new
                {
                    project.Id,
                    project.ImportSourceKey,
                    project.Name,
                    project.CustomerAccountId,
                    project.Status,
                }),
            Accounts = accounts
                .Values.OrderBy(account => account.Id)
                .Select(account => new
                {
                    account.Id,
                    account.ImportSourceKey,
                    account.Name,
                    account.ClosedAt,
                }),
        };

        return PrepareRows(
            csv,
            input,
            state,
            row =>
            {
                var name = ProjectLabels.Require(row.Fields[1], "projects.project.name-invalid");
                var accountKey = row.Fields[2].Trim();
                var account = accounts.GetValueOrDefault(accountKey);
                if (accountKey.Length != 0 && account is null)
                    throw new ProjectValidationException("import.project-account-missing");

                var existing = projects.GetValueOrDefault(row.SourceKey);
                if (existing is null)
                {
                    account?.EnsureOpen();
                    return (
                        ToResult(row, name, account?.Name, BaselineImportAction.Create),
                        () => CreateImportedProject(row.SourceKey, name, account?.Id)
                    );
                }

                if (existing.CustomerAccountId != account?.Id)
                    throw new ProjectValidationException("import.project-account-changed");
                if (existing.Name == name)
                    return (
                        ToResult(row, name, account?.Name, BaselineImportAction.Unchanged),
                        null
                    );

                existing.EnsureActive();
                return (
                    ToResult(row, name, account?.Name, BaselineImportAction.Update),
                    () => RenameImportedProject(existing, row.SourceKey, name)
                );
            }
        );
    }

    private void CreateImportedAccount(string sourceKey, string name)
    {
        var account = CustomerAccountRecord.Create(
            db.OrganizationId,
            Guid.CreateVersion7(),
            name,
            sourceKey
        );
        db.CustomerAccounts.Add(account);
        history.Stage(
            "projects.customer-account.imported",
            "customer-account",
            account.Id,
            new { SourceKey = sourceKey, account.Name }
        );
    }

    private void RenameImportedAccount(CustomerAccountRecord account, string sourceKey, string name)
    {
        var previousName = account.Name;
        account.CorrectImportedName(name);
        history.Stage(
            "projects.customer-account.imported",
            "customer-account",
            account.Id,
            new
            {
                SourceKey = sourceKey,
                PreviousName = previousName,
                account.Name,
            }
        );
    }

    private void CreateImportedProject(string sourceKey, string name, Guid? accountId)
    {
        var project = ProjectDefinition.Create(
            db.OrganizationId,
            Guid.CreateVersion7(),
            name,
            accountId,
            sourceKey
        );
        db.Projects.Add(project);
        history.Stage(
            "projects.project.imported",
            "project",
            project.Id,
            new
            {
                SourceKey = sourceKey,
                project.Name,
                project.CustomerAccountId,
            }
        );
    }

    private void RenameImportedProject(ProjectDefinition project, string sourceKey, string name)
    {
        var previousName = project.Name;
        project.Rename(name, previousName);
        history.Stage(
            "projects.project.imported",
            "project",
            project.Id,
            new
            {
                SourceKey = sourceKey,
                PreviousName = previousName,
                project.Name,
                project.CustomerAccountId,
            }
        );
    }
}
