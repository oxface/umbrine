using System.Security.Cryptography;
using System.Text.Json;
using Umbrine.Inference;
using Umbrine.Projects.Contracts;
using Umbrine.TimeReporting.Contracts;

namespace Umbrine.TimeReporting.Drafting;

internal sealed class TimeEntryDraftContext(IReadOnlyList<AssignedReportingProject> projects)
{
    internal IReadOnlyList<AssignedReportingProject> Projects => projects;

    internal string Fingerprint { get; } =
        Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(projects)));

    internal TimeEntryDraftPreview Preview(TimeEntryDraftProposal proposal, DateOnly today)
    {
        if (
            proposal.Entries is not { Count: <= 25 }
            || proposal.Questions is not { Count: <= 12 }
            || proposal.Entries.Count + proposal.Questions.Count == 0
            || proposal.Questions.Any(question =>
                string.IsNullOrWhiteSpace(question) || question.Length > 500
            )
        )
            throw new InferenceException(InferenceFailure.InvalidOutput);

        var entries = proposal.Entries.Select(entry => Preview(entry, today)).ToArray();
        return new(entries, proposal.Questions);
    }

    private TimeEntryDraftSuggestion Preview(ProposedTimeEntry entry, DateOnly today)
    {
        if (
            entry is null
            || entry.Hours is <= 0 or > 24
            || decimal.Round(entry.Hours, 2) != entry.Hours
        )
            throw new InferenceException(InferenceFailure.InvalidOutput);

        var project = projects.SingleOrDefault(item =>
            item.Id == entry.ProjectId
            && item.Windows.Any(window =>
                entry.WorkDate >= window.StartsOn && entry.WorkDate <= window.EndsOn
            )
        );
        var article = project?.Articles.SingleOrDefault(item => item.Id == entry.ArticleId);
        if (project is null || article is null)
            throw new InferenceException(InferenceFailure.InvalidOutput);

        return new(entry.WorkDate, project.Name, article.Name, entry.Hours, entry.WorkDate > today);
    }
}
