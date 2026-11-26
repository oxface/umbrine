using System.Text.Json.Serialization;

namespace Umbrine.Projects.Contracts;

public sealed record ExpertSkillMatch(
    string SkillName,
    string? ConfirmedLevel,
    decimal? ConfirmedActiveMonths
);

public sealed record ExpertCriteria(
    string[] Technologies,
    string? DeploymentContext,
    string? PreferredProvider
);

public sealed record ExpertTechnologySuggestion(string EnteredTerm, string SuggestedTerm);

public sealed record ExpertExperienceMatch(
    string[] Technologies,
    string? DeploymentContext,
    string? Provider,
    string Activity,
    DateOnly LastUsedOn,
    string[] MatchedTechnologies,
    bool DeploymentContextMatches,
    bool PreferredProviderMatches,
    bool MeetsRequirements
);

public sealed record ExpertCandidate(
    Guid PersonId,
    string DisplayName,
    string PersonSlug,
    IReadOnlyList<ExpertSkillMatch> Matches,
    ExpertExperienceMatch? Experience = null
);

[JsonConverter(typeof(JsonStringEnumConverter<ExpertEffortCadence>))]
public enum ExpertEffortCadence
{
    Total = 1,
    Weekly = 2,
}

public sealed record ExpectedExpertEffort(decimal Hours, ExpertEffortCadence Cadence);

public sealed record SendExpertRequest(
    string Title,
    string Description,
    DateOnly StartsOn,
    DateOnly EndsOn,
    IReadOnlyList<Guid> PersonIds,
    ExpertCriteria? Criteria = null,
    ExpectedExpertEffort? ExpectedEffort = null
);

[JsonConverter(typeof(JsonStringEnumConverter<ExpertInvitationStatus>))]
public enum ExpertInvitationStatus
{
    Pending = 1,
    Accepted = 2,
    Declined = 3,
}

[JsonConverter(typeof(JsonStringEnumConverter<ExpertInvitationDecision>))]
public enum ExpertInvitationDecision
{
    Accept = 1,
    Decline = 2,
}

public sealed record AnswerExpertInvitation(ExpertInvitationDecision Decision);

public sealed record AssignExpertToProject(Guid ProjectId);

public sealed record ExpertInvitationSummary(
    Guid Id,
    string DisplayName,
    ExpertInvitationStatus Status,
    Guid? ProjectAssignmentId
);

public sealed record ExpertRequestSummary(
    Guid Id,
    string Title,
    DateOnly StartsOn,
    DateOnly EndsOn,
    bool IsCancelled,
    bool IsOpportunity,
    bool IsOpportunityClosed
);

public sealed record ExpertRequestDetail(
    Guid Id,
    string Title,
    string Description,
    DateOnly StartsOn,
    DateOnly EndsOn,
    bool IsCancelled,
    IReadOnlyList<ExpertInvitationSummary> Invitations,
    ExpertCriteria Criteria,
    ExpectedExpertEffort? ExpectedEffort,
    ExpertOpportunityReview? Opportunity
);

public sealed record ExpertInvitationDetail(
    Guid Id,
    string Title,
    string Description,
    string RequestedBy,
    DateOnly StartsOn,
    DateOnly EndsOn,
    bool IsCancelled,
    ExpertInvitationStatus Status,
    ExpertCriteria Criteria,
    ExpectedExpertEffort? ExpectedEffort
);

public sealed record ExpertAssignmentOverlap(
    string ProjectName,
    string Responsibility,
    DateOnly StartsOn,
    DateOnly EndsOn
);

public sealed record ExpertUnavailableOverlap(DateOnly StartsOn, DateOnly EndsOn, decimal? Hours);

public sealed record ExpertScheduleContext(
    Guid PersonId,
    IReadOnlyList<ExpertAssignmentOverlap>? Assignments,
    IReadOnlyList<ExpertUnavailableOverlap>? Unavailability
);

public sealed record ExpertInboxItem(
    Guid Id,
    string Title,
    string RequestedBy,
    DateOnly StartsOn,
    DateOnly EndsOn
);

/// <summary>Finds eligible experts and coordinates the caller's own requests in one organization.</summary>
public interface IExpertRequests
{
    /// <summary>Matches relevant confirmed skills and experience under SME discovery authority.</summary>
    Task<IReadOnlyList<ExpertCandidate>> FindCandidatesAsync(
        string search,
        CancellationToken cancellationToken
    );

    /// <summary>Ranks relevant profiles by experience covering the requested combination.</summary>
    Task<IReadOnlyList<ExpertCandidate>> MatchCandidatesAsync(
        ExpertCriteria request,
        CancellationToken cancellationToken
    );

    /// <summary>Suggests close spellings from discoverable technology experience.</summary>
    Task<IReadOnlyList<ExpertTechnologySuggestion>> SuggestTechnologiesAsync(
        string[] technologies,
        CancellationToken cancellationToken
    );

    /// <summary>Returns overlapping dates for eligible candidates under existing assignment and absence permissions.</summary>
    Task<IReadOnlyList<ExpertScheduleContext>> GetScheduleContextAsync(
        Guid[] personIds,
        DateOnly startsOn,
        DateOnly endsOn,
        CancellationToken cancellationToken
    );

    /// <summary>Lists requests started by the current coordinator.</summary>
    Task<IReadOnlyList<ExpertRequestSummary>> ListAsync(CancellationToken cancellationToken);

    /// <summary>Reads the caller's request with individual responses.</summary>
    Task<ExpertRequestDetail> GetRequestAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>Sends one independently answerable invitation per eligible person.</summary>
    Task<ExpertRequestDetail> SendAsync(
        SendExpertRequest request,
        CancellationToken cancellationToken
    );

    /// <summary>Cancels the caller's request and closes its outstanding invitation actions.</summary>
    Task<ExpertRequestDetail> CancelAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>With project assignment authority, gives an accepted participant an ordinary dated assignment.</summary>
    Task<ProjectAssignment> AssignAsync(
        Guid id,
        Guid invitationId,
        AssignExpertToProject request,
        CancellationToken cancellationToken
    );
}

/// <summary>Exposes only the active member's own invitations, including after a response.</summary>
public interface IExpertInvitations
{
    /// <summary>Lists pending actions for the current linked member.</summary>
    Task<IReadOnlyList<ExpertInboxItem>> ListPendingAsync(CancellationToken cancellationToken);

    /// <summary>Reads an invitation admitted through the current Personnel account link.</summary>
    Task<ExpertInvitationDetail> GetInvitationAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>Records the named recipient's decision on the currently pending invitation.</summary>
    Task<ExpertInvitationDetail> AnswerAsync(
        Guid id,
        AnswerExpertInvitation request,
        CancellationToken cancellationToken
    );
}

public sealed class ExpertRequestConflictException() : Exception("The expert request has changed.");
