using Umbrine.Access.Contracts;

namespace Umbrine.Access.Structure;

internal sealed partial class OrganizationStructure
{
    private readonly List<OrganizationUnitLead> unitLeads = [];
    public IReadOnlyList<OrganizationUnitLead> UnitLeads => unitLeads;

    internal OrganizationUnitLeadChangedV1 ScheduleLead(
        Guid unitId,
        UnitLeadCandidate person,
        ScheduleUnitLead request,
        DateOnly today
    )
    {
        EnsureVersion(request.ExpectedVersion);
        var unit = RequireUnit(unitId);
        var period = UnitLeadPeriod.Schedule(request.StartsOn, request.EndsOn, today);
        var title = request.Title?.Trim();
        if (title is { Length: > 100 } || title?.Any(char.IsControl) is true)
            throw new AccessValidationException("organization.structure.lead-title-invalid");

        var schedule = LeadSchedule(unitId);
        if (schedule.Any(lead => lead.StartsOn >= period.StartsOn && period.Reaches(lead.StartsOn)))
            throw new AccessValidationException("organization.structure.lead-overlap");

        var previous = schedule.SingleOrDefault(lead => lead.Period.Includes(period.StartsOn));
        var previousBefore = previous?.ToAssignment();
        previous?.End(period.StartsOn.AddDays(-1));
        var lead = new OrganizationUnitLead(
            OrganizationId,
            unitId,
            person,
            string.IsNullOrEmpty(title) ? null : title,
            period,
            previousBefore
        );
        unitLeads.Add(lead);
        Version++;

        return new(
            Version,
            unit.ToDefinition(),
            null,
            lead.ToAssignment(),
            previousBefore,
            previous?.ToAssignment()
        );
    }

    internal OrganizationUnitLeadChangedV1 EndLead(
        Guid unitId,
        Guid assignmentId,
        EndUnitLead request,
        DateOnly today
    )
    {
        EnsureVersion(request.ExpectedVersion);
        var unit = RequireUnit(unitId);
        var lead = RequireLead(unitId, assignmentId);
        if (
            !lead.Period.Includes(today)
            || request.EndsOn < today
            || !lead.Period.Includes(request.EndsOn)
            || request.EndsOn == lead.EndsOn
        )
            throw new AccessValidationException("organization.structure.lead-end-invalid");

        var before = lead.ToAssignment();
        lead.End(request.EndsOn);
        Version++;

        return new(Version, unit.ToDefinition(), before, lead.ToAssignment(), null, null);
    }

    internal OrganizationUnitLeadChangedV1 CancelLead(
        Guid unitId,
        Guid assignmentId,
        long expectedVersion,
        DateOnly today,
        DateTimeOffset at
    )
    {
        EnsureVersion(expectedVersion);
        var unit = RequireUnit(unitId);
        var lead = RequireLead(unitId, assignmentId);
        if (lead.StartsOn < today)
            throw new AccessValidationException("organization.structure.lead-cancel-invalid");
        if (LeadSchedule(unitId).Any(item => item.PreviousLeadId == assignmentId))
            throw new AccessValidationException("organization.structure.lead-cancel-dependent");

        var before = lead.ToAssignment();
        lead.Cancel(at);
        var previous = LeadSchedule(unitId).SingleOrDefault(item => item.Id == lead.PreviousLeadId);
        var previousBefore = previous?.ToAssignment();
        if (previous is not null && previous.EndsOn == lead.StartsOn.AddDays(-1))
        {
            var next = LeadSchedule(unitId)
                .Where(item => item.StartsOn > previous.StartsOn)
                .OrderBy(item => item.StartsOn)
                .FirstOrDefault();
            var restoredEnd = lead.PreviousEndsOn;
            if (next is not null && (restoredEnd is null || restoredEnd >= next.StartsOn))
                restoredEnd = next.StartsOn.AddDays(-1);

            previous.End(restoredEnd);
        }

        Version++;

        return new(
            Version,
            unit.ToDefinition(),
            before,
            lead.ToAssignment(),
            previousBefore,
            previous?.ToAssignment()
        );
    }

    private OrganizationStructureDefinition RequireUnit(Guid unitId)
    {
        var unit = RequireActiveDefinition(unitId);
        return unit.Kind != StructureDefinitionKind.Location
            ? unit
            : throw new AccessValidationException("organization.structure.lead-unit-required");
    }

    private OrganizationUnitLead RequireLead(Guid unitId, Guid assignmentId) =>
        LeadSchedule(unitId).SingleOrDefault(lead => lead.Id == assignmentId)
        ?? throw new AccessValidationException("organization.structure.lead-assignment-required");

    private IEnumerable<OrganizationUnitLead> LeadSchedule(Guid unitId) =>
        unitLeads.Where(lead => lead.UnitId == unitId && lead.CancelledAt is null);
}
