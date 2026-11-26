using System.Text.Json.Serialization;

namespace Umbrine.Projects.Contracts;

[JsonConverter(typeof(JsonStringEnumConverter<ExpertOpportunityAudience>))]
public enum ExpertOpportunityAudience
{
    Organization = 1,
    SelectedPeople = 2,
}

[JsonConverter(typeof(JsonStringEnumConverter<ExpertInterestStatus>))]
public enum ExpertInterestStatus
{
    Interested = 1,
    Withdrawn = 2,
    Selected = 3,
}

public sealed record PublishExpertOpportunity(
    string Title,
    string Description,
    DateOnly StartsOn,
    DateOnly EndsOn,
    DateOnly InterestDeadline,
    ExpertOpportunityAudience Audience,
    IReadOnlyList<Guid> PersonIds,
    ExpertCriteria? Criteria = null,
    ExpectedExpertEffort? ExpectedEffort = null
);

public sealed record ExpressExpertInterest(string? Note);

public sealed record ExpertInterestSummary(
    Guid Id,
    Guid PersonId,
    string DisplayName,
    string? Note,
    ExpertInterestStatus Status
);

public sealed record ExpertOpportunityReview(
    DateOnly InterestDeadline,
    ExpertOpportunityAudience Audience,
    int AudienceSize,
    bool IsClosed,
    IReadOnlyList<ExpertInterestSummary> Responses
);

public sealed record EmployeeExpertOpportunity(
    Guid Id,
    string Title,
    string Description,
    string RequestedBy,
    DateOnly StartsOn,
    DateOnly EndsOn,
    DateOnly InterestDeadline,
    ExpertCriteria Criteria,
    ExpectedExpertEffort? ExpectedEffort,
    bool IsOpen,
    ExpertInterestStatus? MyStatus,
    string? MyNote
);

/// <summary>Publishes an expert request and coordinates its employee responses.</summary>
public interface IExpertOpportunities
{
    /// <summary>Publishes a brief to the specified employee audience.</summary>
    Task<ExpertRequestDetail> PublishAsync(
        PublishExpertOpportunity request,
        CancellationToken cancellationToken
    );

    /// <summary>Lists visible open opportunities and the linked employee's own responses.</summary>
    Task<IReadOnlyList<EmployeeExpertOpportunity>> BrowseAsync(CancellationToken cancellationToken);

    /// <summary>Records the linked employee's interest in an open opportunity.</summary>
    Task<EmployeeExpertOpportunity> ExpressInterestAsync(
        Guid id,
        ExpressExpertInterest request,
        CancellationToken cancellationToken
    );

    /// <summary>Withdraws the linked employee's outstanding interest.</summary>
    Task<EmployeeExpertOpportunity> WithdrawInterestAsync(
        Guid id,
        CancellationToken cancellationToken
    );

    /// <summary>Confirms an interested employee on the caller's opportunity.</summary>
    Task<ExpertRequestDetail> SelectAsync(
        Guid id,
        Guid interestId,
        CancellationToken cancellationToken
    );

    /// <summary>Closes the caller's opportunity to new interest and selections.</summary>
    Task<ExpertRequestDetail> CloseAsync(Guid id, CancellationToken cancellationToken);
}
