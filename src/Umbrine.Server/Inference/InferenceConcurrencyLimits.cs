namespace Umbrine.Server.Inference;

/// <summary>
/// Concurrent provider-generating HTTP requests admitted by one Server process. A request must
/// fit its account, its organization and the process, in that order, so the narrowest limit that
/// is exhausted is the one reported. The defaults are the approved limits; hosts bind other
/// positive values from <c>Inference:Concurrency</c>. Capacity grows with Server instances
/// because every limit is per process.
/// </summary>
public sealed class InferenceConcurrencyLimits
{
    /// <summary>The configuration section the limits bind from.</summary>
    public const string SectionName = "Inference:Concurrency";

    /// <summary>Concurrent requests for one authenticated account.</summary>
    public int PerUser { get; set; } = 1;

    /// <summary>Concurrent requests for one organization, keyed by the route's organization.</summary>
    public int PerOrganization { get; set; } = 4;

    /// <summary>
    /// Concurrent requests for the whole process. Each in-flight request holds a customer
    /// database connection, so this must not exceed half the Customer maximum pool size.
    /// </summary>
    public int PerServer { get; set; } = 32;
}
