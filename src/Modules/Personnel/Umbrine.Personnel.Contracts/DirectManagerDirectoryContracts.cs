namespace Umbrine.Personnel.Contracts;

public sealed record EffectiveDirectManager(
    DateOnly AsOf,
    ReportingPerson? Person,
    Guid? LinkedUserId
);

/// <summary>Supplies the current direct manager as minimal context for an admitted business operation.</summary>
/// <remarks>Consumers must authorize access to the subject. This lookup does not assign permissions.</remarks>
public interface IDirectManagerDirectory
{
    /// <summary>Resolves the direct manager on the organization's current local date.</summary>
    Task<EffectiveDirectManager> CurrentAsync(Guid personId, CancellationToken cancellationToken);
}
