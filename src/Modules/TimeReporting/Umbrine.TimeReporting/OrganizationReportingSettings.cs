using Umbrine.TimeReporting.Contracts;

namespace Umbrine.TimeReporting;

internal sealed class OrganizationReportingSettings
{
    private OrganizationReportingSettings() { }

    internal OrganizationReportingSettings(Guid organizationId) => OrganizationId = organizationId;

    public Guid OrganizationId { get; private set; }
    public ReportingPolicy Policy { get; private set; } = ReportingPolicy.Initial;
    public long Version { get; private set; }

    internal void Replace(ReportingPolicy policy, long expectedVersion)
    {
        if (expectedVersion != Version)
            throw new TimeReportingSettingsConflictException();

        Policy = policy;
        Version++;
    }

    internal TimeReportingSettings ToSettings() =>
        new(Policy.DefaultWeeklyHours, Policy.PersonalTargets, Policy.Mappings, Version);
}
