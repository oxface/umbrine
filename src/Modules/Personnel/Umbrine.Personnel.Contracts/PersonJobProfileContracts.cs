using Umbrine.Contracts;

namespace Umbrine.Personnel.Contracts;

public sealed record PersonJobProfileReference(string Slug, int Revision, string Name);

public sealed record PersonJobProfileAssignment(
    Guid Id,
    PersonJobProfileReference Profile,
    string JobTitle,
    string CareerLevel,
    DateOnly StartsOn,
    DateOnly? EndsOn
);

public sealed record PersonJobProfileAssignments(
    long Version,
    IReadOnlyList<PersonJobProfileAssignment> Assignments
);

public sealed record AssignPersonJobProfile(
    long ExpectedVersion,
    string ProfileSlug,
    int Revision,
    string JobTitle,
    string CareerLevel,
    DateOnly StartsOn,
    DateOnly? EndsOn,
    string Reason
);

public sealed record EndPersonJobProfile(long ExpectedVersion, DateOnly EndsOn, string Reason);

/// <summary>Owns dated job/profile assignments without changing confirmed skill levels or application permissions.</summary>
public interface IPersonJobProfiles
{
    /// <summary>Reads assignment history after Personnel profile authorization.</summary>
    Task<PersonJobProfileAssignments> GetAsync(
        string personSlug,
        CancellationToken cancellationToken
    );

    /// <summary>Lists published definitions for authorized assignment editors.</summary>
    Task<PagedResult<PersonJobProfileReference>> ProfilesAsync(
        PageRequest page,
        string? search,
        CancellationToken cancellationToken
    );

    /// <summary>Records a published profile assignment with its dates and attributable reason; concurrent assignments are allowed.</summary>
    Task<PersonJobProfileAssignments> AssignAsync(
        string personSlug,
        AssignPersonJobProfile request,
        CancellationToken cancellationToken
    );

    /// <summary>Ends one assignment, retaining its original profile and start date.</summary>
    Task<PersonJobProfileAssignments> EndAsync(
        string personSlug,
        Guid assignmentId,
        EndPersonJobProfile request,
        CancellationToken cancellationToken
    );
}

/// <summary>Reads only dated job profile assignments for admitted business consumers; callers enforce person-specific authority.</summary>
public interface IPersonJobProfileDirectory
{
    /// <summary>Returns assignments effective on the requested date, without private HR details.</summary>
    Task<IReadOnlyList<PersonJobProfileAssignment>> CurrentAsync(
        Guid personId,
        DateOnly effectiveOn,
        CancellationToken cancellationToken
    );

    /// <summary>Returns effective assignments for admitted business consumers processing an authorized roster.</summary>
    Task<
        IReadOnlyDictionary<Guid, IReadOnlyList<PersonJobProfileAssignment>>
    > CurrentForPeopleAsync(
        Guid[] personIds,
        DateOnly effectiveOn,
        CancellationToken cancellationToken
    );
}
