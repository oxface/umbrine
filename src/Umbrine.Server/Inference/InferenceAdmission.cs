using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using Umbrine.Access.Contracts;

namespace Umbrine.Server.Inference;

/// <summary>The concurrency limit that rejected a provider-generating request.</summary>
internal enum InferenceLimitScope
{
    User = 1,
    Organization = 2,
    Server = 3,
}

internal static class InferenceLimitScopeExtensions
{
    /// <summary>The stable machine-readable value of the problem's <c>scope</c> extension.</summary>
    internal static string Code(this InferenceLimitScope scope) =>
        scope switch
        {
            InferenceLimitScope.User => "user",
            InferenceLimitScope.Organization => "organization",
            InferenceLimitScope.Server => "server",
            _ => throw new ArgumentOutOfRangeException(nameof(scope), scope, null),
        };
}

/// <summary>
/// Limits tenant-admitted, provider-generating HTTP requests through three native limiters chained
/// from the narrowest to the widest scope: account, organization, then process. The first limit
/// that has no permit left rejects the request and names its scope. Nothing queues.
/// </summary>
internal sealed class InferenceAdmission : IDisposable
{
    /// <summary>Metadata on a rejected lease naming the exhausted limit.</summary>
    internal static readonly MetadataName<InferenceLimitScope> RejectedScope =
        MetadataName.Create<InferenceLimitScope>("umbrine.inference.scope");

    private readonly PartitionedRateLimiter<HttpContext>[] ownedLimiters;

    public InferenceAdmission(IOptions<InferenceConcurrencyLimits> options)
        : this(options.Value) { }

    private InferenceAdmission(InferenceConcurrencyLimits limits)
        : this(
            Limit(InferenceLimitScope.User, limits.PerUser, UserKey),
            Limit(InferenceLimitScope.Organization, limits.PerOrganization, OrganizationKey),
            Limit(InferenceLimitScope.Server, limits.PerServer, _ => "server")
        ) { }

    /// <summary>Owns the three supplied limiters and the chain over them.</summary>
    internal InferenceAdmission(
        PartitionedRateLimiter<HttpContext> user,
        PartitionedRateLimiter<HttpContext> organization,
        PartitionedRateLimiter<HttpContext> server
    )
    {
        ownedLimiters = [user, organization, server];
        Limiter = PartitionedRateLimiter.CreateChained(ownedLimiters);
    }

    internal PartitionedRateLimiter<HttpContext> Limiter { get; }

    public void Dispose()
    {
        // CreateChained does not take ownership of its children.
        Limiter.Dispose();
        foreach (var limiter in ownedLimiters)
            limiter.Dispose();
    }

    private static PartitionedRateLimiter<HttpContext> Limit(
        InferenceLimitScope scope,
        int permits,
        Func<HttpContext, string> key
    ) =>
        new ScopedLimiter(
            scope,
            PartitionedRateLimiter.Create<HttpContext, string>(context =>
                IsInferenceEndpoint(context)
                    ? RateLimitPartition.GetConcurrencyLimiter(
                        key(context),
                        _ => new ConcurrencyLimiterOptions { PermitLimit = permits, QueueLimit = 0 }
                    )
                    : RateLimitPartition.GetNoLimiter("outside-inference")
            )
        );

    private static bool IsInferenceEndpoint(HttpContext context) =>
        context.GetEndpoint()?.Metadata.GetMetadata<EnableRateLimitingAttribute>()?.PolicyName
        == InferenceRegistration.ConcurrencyPolicy;

    // Authorization has already established the account for this request scope.
    private static string UserKey(HttpContext context) =>
        context.RequestServices.GetRequiredService<CurrentAccount>().RequireUser().Id.ToString("D");

    private static string OrganizationKey(HttpContext context)
    {
        var organization = context.Features.Get<OrganizationAdmission>()
            ?? throw new InvalidOperationException(
                "Organization admission must precede inference concurrency limiting."
            );
        return organization.Id.ToString("D");
    }

    /// <summary>Labels the failed lease of one chained limiter with its scope.</summary>
    private sealed class ScopedLimiter(
        InferenceLimitScope scope,
        PartitionedRateLimiter<HttpContext> inner
    ) : PartitionedRateLimiter<HttpContext>
    {
        public override RateLimiterStatistics? GetStatistics(HttpContext resource) =>
            inner.GetStatistics(resource);

        protected override RateLimitLease AttemptAcquireCore(
            HttpContext resource,
            int permitCount
        ) => Label(inner.AttemptAcquire(resource, permitCount));

        protected override async ValueTask<RateLimitLease> AcquireAsyncCore(
            HttpContext resource,
            int permitCount,
            CancellationToken cancellationToken
        ) => Label(await inner.AcquireAsync(resource, permitCount, cancellationToken));

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                inner.Dispose();

            base.Dispose(disposing);
        }

        private RateLimitLease Label(RateLimitLease lease)
        {
            if (lease.IsAcquired)
                return lease;

            lease.Dispose();
            return new RejectedLease(scope);
        }
    }

    private sealed class RejectedLease(InferenceLimitScope scope) : RateLimitLease
    {
        public override bool IsAcquired => false;

        public override IEnumerable<string> MetadataNames => [RejectedScope.Name];

        public override bool TryGetMetadata(string metadataName, out object? metadata)
        {
            metadata = string.Equals(metadataName, RejectedScope.Name, StringComparison.Ordinal)
                ? scope
                : null;
            return metadata is not null;
        }
    }
}
