using Umbrine.Contracts;

namespace Umbrine.Personnel.Contracts;

public sealed record PersonRoleProfileReference(string Slug, int Revision, string Name);

public sealed record PersonRoleAssignment(
    Guid Id,
    PersonRoleProfileReference Profile,
    string JobTitle,
    string CareerLevel,
    DateOnly StartsOn,
    DateOnly? EndsOn
);

public sealed record PersonRoleAssignments(
    long Version,
    IReadOnlyList<PersonRoleAssignment> Assignments
);

public sealed record AssignPersonRoleProfile(
    long ExpectedVersion,
    string ProfileSlug,
    int Revision,
    string JobTitle,
    string CareerLevel,
    DateOnly StartsOn,
    DateOnly? EndsOn,
    string Reason
);

public sealed record EndPersonRoleProfile(long ExpectedVersion, DateOnly EndsOn, string Reason);

/// <summary>Owns dated job/profile assignments without changing confirmed skill levels or application permissions.</summary>
public interface IPersonRoleProfiles
{
    /// <summary>Reads assignment history after Personnel profile authorization.</summary>
    Task<PersonRoleAssignments> GetAsync(string personSlug, CancellationToken cancellationToken);

    /// <summary>Lists published definitions for authorized assignment editors.</summary>
    Task<PagedResult<PersonRoleProfileReference>> ProfilesAsync(
        PageRequest page,
        string? search,
        CancellationToken cancellationToken
    );

    /// <summary>Records a published profile assignment with its dates and attributable reason; concurrent assignments are allowed.</summary>
    Task<PersonRoleAssignments> AssignAsync(
        string personSlug,
        AssignPersonRoleProfile request,
        CancellationToken cancellationToken
    );

    /// <summary>Ends one assignment, retaining its original profile and start date.</summary>
    Task<PersonRoleAssignments> EndAsync(
        string personSlug,
        Guid assignmentId,
        EndPersonRoleProfile request,
        CancellationToken cancellationToken
    );
}

/// <summary>Reads only dated role assignments for admitted business consumers; callers enforce person-specific authority.</summary>
public interface IPersonRoleProfileDirectory
{
    /// <summary>Returns assignments effective on the requested date, without private HR details.</summary>
    Task<IReadOnlyList<PersonRoleAssignment>> CurrentAsync(
        Guid personId,
        DateOnly effectiveOn,
        CancellationToken cancellationToken
    );
}
