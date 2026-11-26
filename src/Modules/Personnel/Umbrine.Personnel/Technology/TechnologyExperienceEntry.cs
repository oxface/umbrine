using Umbrine.Personnel.Contracts;

namespace Umbrine.Personnel.Technology;

internal sealed class TechnologyExperienceEntry
{
    private TechnologyExperienceEntry() { }

    internal Guid OrganizationId { get; private set; }
    internal Guid Id { get; private set; }
    internal Guid PersonId { get; private set; }
    internal string[] Technologies { get; private set; } = [];
    internal string[] TechnologyKeys { get; private set; } = [];
    internal string? DeploymentContext { get; private set; }
    internal string? Provider { get; private set; }
    internal string Activity { get; private set; } = null!;
    internal DateOnly LastUsedOn { get; private set; }
    internal long Version { get; private set; }
    internal bool IsRemoved { get; private set; }

    internal static TechnologyExperienceEntry Create(
        Guid organizationId,
        Guid personId,
        SaveTechnologyExperience request,
        DateOnly today
    )
    {
        var entry = new TechnologyExperienceEntry
        {
            OrganizationId = organizationId,
            Id = Guid.CreateVersion7(),
            PersonId = personId,
        };
        entry.Apply(request, today);
        return entry;
    }

    internal void Update(SaveTechnologyExperience request, DateOnly today)
    {
        EnsureVersion(request.ExpectedVersion);
        Apply(request, today);
        Version++;
    }

    internal void Remove(long expectedVersion)
    {
        EnsureVersion(expectedVersion);
        IsRemoved = true;
        Version++;
    }

    internal TechnologyExperience Detail() =>
        new(Id, [.. Technologies], DeploymentContext, Provider, Activity, LastUsedOn, Version);

    private void Apply(SaveTechnologyExperience request, DateOnly today)
    {
        var activity = request.Activity?.Trim();
        var context = request.DeploymentContext?.Trim();
        var provider = request.Provider?.Trim();
        if (
            !TechnologyTerms.AreValid(request.Technologies)
            || request.Technologies.Length == 0
            || activity is null or { Length: 0 or > 500 }
            || context is { Length: > TechnologyTerms.MaxTermLength }
            || provider is { Length: > TechnologyTerms.MaxTermLength }
            || request.LastUsedOn == default
            || request.LastUsedOn > today
        )
            throw new PersonnelValidationException("personnel.technology.invalid");

        Technologies = TechnologyTerms.DistinctLabels(request.Technologies);
        TechnologyKeys = Technologies.Select(TechnologyTerms.Key).ToArray();
        DeploymentContext = string.IsNullOrEmpty(context) ? null : context;
        Provider = string.IsNullOrEmpty(provider) ? null : provider;
        Activity = activity;
        LastUsedOn = request.LastUsedOn;
    }

    private void EnsureVersion(long? expectedVersion)
    {
        if (Version != expectedVersion)
            throw new PersonnelConflictException();
    }
}
