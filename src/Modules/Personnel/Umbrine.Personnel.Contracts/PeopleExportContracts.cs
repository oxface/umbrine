using Umbrine.Contracts;

namespace Umbrine.Personnel.Contracts;

/// <summary>Exports recorded Personnel profiles of the current organization.</summary>
public interface IPeopleExport
{
    /// <summary>Returns every person with a recorded profile, after committing one history event about the export.</summary>
    /// <remarks>
    /// Requires the Manage people grant. Unapplied edits and drafts that were never applied are left out.
    /// The event holds the dataset, its version, its parameters and the number of rows, but no exported content.
    /// When it cannot be saved, the export fails and returns no file.
    /// </remarks>
    /// <exception cref="PersonnelValidationException">The dataset exceeds <see cref="CsvExport.MaxRows"/>.</exception>
    Task<CsvFile> ExportAsync(CancellationToken cancellationToken);
}
