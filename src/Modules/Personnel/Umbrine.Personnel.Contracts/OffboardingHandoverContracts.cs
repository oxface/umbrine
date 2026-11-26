using System.Text.Json.Serialization;

namespace Umbrine.Personnel.Contracts;

[JsonConverter(typeof(JsonStringEnumConverter<OffboardingReviewerRole>))]
public enum OffboardingReviewerRole
{
    Primary = 1,
    Substitute = 2,
}

public sealed record OffboardingProjectReview(
    Guid ProjectId,
    string ProjectName,
    OffboardingReviewerRole Role
);

public sealed record OffboardingMentee(Guid PersonId, string DisplayName);

public sealed record OffboardingHandover(
    IReadOnlyList<OffboardingMentee> Mentees,
    IReadOnlyList<OffboardingProjectReview> ProjectReviews
);

/// <summary>
/// Reads current mentoring designations within the admitted organization for authorized
/// offboarding coordination. Returns only mentee identities, including after the mentor loses access.
/// </summary>
public interface IOffboardingMentoringHandover
{
    Task<IReadOnlyList<Guid>> ListMenteeIdsAsync(
        Guid mentorPersonId,
        CancellationToken cancellationToken
    );
}

/// <summary>
/// Reads current project review designations within the admitted organization for authorized
/// offboarding coordination. Returns only identifiers, names and reviewer roles.
/// </summary>
public interface IOffboardingProjectHandover
{
    Task<IReadOnlyList<OffboardingProjectReview>> ListProjectReviewsAsync(
        Guid reviewerPersonId,
        CancellationToken cancellationToken
    );
}
