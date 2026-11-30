using System.Text.Json.Serialization;

namespace Umbrine.Personnel.Contracts;

public sealed record ConfirmedHireSource(
    Guid SourceId,
    PersonProfile ReviewedProfile,
    DateOnly StartOn
);

public sealed record EmploymentPeriod(Guid Id, string PersonSlug, DateOnly StartOn);

/// <summary>Records an explicitly reviewed hire in the current organization.</summary>
/// <remarks>
/// Only a trusted application source supplies the confirmed-hire data. Personnel independently
/// checks people management authority and processes each source only once.
/// </remarks>
public interface IConfirmedHireEmployment
{
    Task<EmploymentPeriod?> FindAsync(Guid sourceId, CancellationToken cancellationToken);

    /// <summary>Reports which already authorized source identifiers have been recorded.</summary>
    /// <remarks>The source module authorizes each identifier before calling. Personnel rechecks tenant admission
    /// and returns only correlation identifiers, never person or employment details.</remarks>
    Task<IReadOnlyList<Guid>> FindRecordedSourceIdsAsync(
        IReadOnlyList<Guid> sourceIds,
        CancellationToken cancellationToken
    );

    Task<EmploymentPeriod> RecordAsync(
        ConfirmedHireSource source,
        string? existingPersonSlug,
        CancellationToken cancellationToken
    );
}

public static class OffboardingPermissions
{
    public const string Manage = "personnel.offboarding.manage";
    public const string MaintainPresets = "personnel.offboarding.maintain-presets";
}

[JsonConverter(typeof(JsonStringEnumConverter<DepartureReason>))]
public enum DepartureReason
{
    Resignation = 1,
    PerformanceDismissal = 2,
    ConductDismissal = 3,
    Redundancy = 4,
    ContractExpiry = 5,
    MutualAgreement = 6,
    Retirement = 7,
    Other = 8,
}

public sealed record PersonEmploymentPeriod(
    Guid Id,
    DateOnly StartOn,
    DateOnly? EndOn,
    DepartureReason? DepartureReason = null,
    ExistingEmploymentSource? ExistingSource = null
);

public sealed record PersonEmploymentWorkspace(
    IReadOnlyList<PersonEmploymentPeriod> Periods,
    bool CanRecordEnd,
    bool CanRecordExisting
);

[JsonConverter(typeof(JsonStringEnumConverter<ExistingEmploymentSource>))]
public enum ExistingEmploymentSource
{
    EmploymentAgreement = 1,
    PreviousHrSystem = 2,
    OtherPersonnelRecord = 3,
}

public sealed record RecordExistingEmployment(
    Guid RecordId,
    DateOnly StartOn,
    ExistingEmploymentSource Source
);

public sealed record ExistingEmploymentRecordedV1(
    Guid PeriodId,
    DateOnly StartOn,
    ExistingEmploymentSource Source
) : PersonHistoryDetails;

public sealed record RecordEmploymentEnd(
    DateOnly EndOn,
    DepartureReason DepartureReason,
    string? Note
);

public sealed record EmploymentDateChangedV1(
    Guid PeriodId,
    bool IsJoiningDate,
    DateOnly PreviousDate,
    DateOnly NewDate
) : PersonHistoryDetails;

public sealed record EmploymentEndRecordedV1(
    Guid PeriodId,
    DateOnly EndOn,
    string? Reason,
    DepartureReason? DepartureReason = null
) : PersonHistoryDetails;

/// <summary>Reads and records Personnel employment periods and departures.</summary>
public interface IPersonEmployment
{
    /// <summary>Lists recorded periods and actions available to the current caller.</summary>
    Task<PersonEmploymentWorkspace> GetAsync(
        string personSlug,
        CancellationToken cancellationToken
    );

    /// <summary>Records verified current employment on an applied Personnel record.</summary>
    /// <remarks>Retrying the same record identifier and details returns the retained result.
    /// Recording existing employment does not start a new-hire workflow.</remarks>
    Task<PersonEmploymentWorkspace> RecordExistingAsync(
        string personSlug,
        RecordExistingEmployment request,
        CancellationToken cancellationToken
    );

    /// <summary>Records an inclusive employment end date with attribution, a structured reason and an optional restricted note.</summary>
    Task<PersonEmploymentWorkspace> RecordEndAsync(
        string personSlug,
        Guid periodId,
        RecordEmploymentEnd request,
        CancellationToken cancellationToken
    );
}
