using System.Text.Json.Serialization;
using Umbrine.Contracts;

namespace Umbrine.Projects.Contracts;

[JsonConverter(typeof(JsonStringEnumConverter<ProjectImportDataset>))]
public enum ProjectImportDataset
{
    CustomerAccounts = 1,
    Projects = 2,
    Assignments = 3,
}

/// <summary>Imports one Projects dataset in the admitted organization under its owning business grant.</summary>
public interface IProjectBaselineImport
{
    /// <summary>Previews the file against current records without saving.</summary>
    Task<BaselineImportPreview> PreviewAsync(
        ProjectImportDataset dataset,
        PreviewBaselineImport request,
        CancellationToken cancellationToken
    );

    /// <summary>Revalidates the reviewed file and commits all its changes and audit history together.</summary>
    Task<BaselineImportPreview> ApplyAsync(
        ProjectImportDataset dataset,
        ApplyBaselineImport request,
        CancellationToken cancellationToken
    );
}

public sealed class ProjectImportConflictException()
    : Exception("The import preview is out of date.");
