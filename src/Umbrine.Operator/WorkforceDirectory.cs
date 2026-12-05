using System.Collections.Frozen;
using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Azure.Core;
using Azure.Identity;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Umbrine.Workforce;

internal sealed record WorkforceDirectorySettings(
    Guid TenantId,
    Guid ApplicationId,
    Guid ServicePrincipalId
);

internal sealed partial class WorkforceDirectory(
    WorkforceDirectorySettings settings,
    IHttpClientFactory clients,
    TokenCredential credential,
    ILogger<WorkforceDirectory> logger
) : IDisposable
{
    private const string ClientName = "workforce-directory";
    private static readonly Uri Graph = new("https://graph.microsoft.com/v1.0/");
    private static readonly TimeSpan Freshness = TimeSpan.FromMinutes(5);
    private static readonly FrozenSet<string> NoRoles = Array.Empty<string>().ToFrozenSet();
    private readonly MemoryCache snapshots = new(new MemoryCacheOptions { SizeLimit = 1024 });
    private readonly Lock snapshotWrites = new();

    internal static WorkforceDirectorySettings? Configure(
        WebApplicationBuilder builder,
        string authority,
        bool generatingOpenApi
    )
    {
        if (generatingOpenApi)
            return null;

        var section = builder.Configuration.GetSection("WorkforceDirectory");
        var tenant = section["TenantId"];
        if (tenant is null && UsesLocalWorkforceIdentity(builder, authority))
            return null;

        if (
            !Guid.TryParse(tenant, out var tenantId)
            || tenantId == Guid.Empty
            || !string.Equals(
                authority,
                $"https://login.microsoftonline.com/{tenantId:D}/v2.0",
                StringComparison.Ordinal
            )
            || !Guid.TryParse(builder.Configuration["Oidc:ClientId"], out var applicationId)
            || applicationId == Guid.Empty
        )
            throw new InvalidOperationException(
                "WorkforceDirectory:TenantId, Oidc:Authority and Oidc:ClientId must identify the same Workforce Entra configuration."
            );

        if (
            !Guid.TryParse(section["ServicePrincipalId"], out var servicePrincipalId)
            || servicePrincipalId == Guid.Empty
        )
            throw new InvalidOperationException(
                "WorkforceDirectory:ServicePrincipalId must be the Workforce enterprise application's Object ID."
            );

        var identity = section["ManagedIdentityClientId"];
        var managedIdentity =
            string.IsNullOrWhiteSpace(identity) ? ManagedIdentityId.SystemAssigned
            : Guid.TryParse(identity, out var managedClientId) && managedClientId != Guid.Empty
                ? ManagedIdentityId.FromUserAssignedClientId(managedClientId.ToString("D"))
            : throw new InvalidOperationException(
                "WorkforceDirectory:ManagedIdentityClientId must be a GUID."
            );
        var settings = new WorkforceDirectorySettings(tenantId, applicationId, servicePrincipalId);
        builder.Services.AddSingleton(settings);
        builder.Services.TryAddSingleton<TokenCredential>(_ => new ManagedIdentityCredential(
            managedIdentity
        ));
        builder
            .Services.AddHttpClient(ClientName, client => client.BaseAddress = Graph)
            .RemoveAllLoggers()
            .ConfigurePrimaryHttpMessageHandler(() =>
                new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false }
            );
        builder.Services.AddSingleton<WorkforceDirectory>();
        return settings;
    }

    private static bool UsesLocalWorkforceIdentity(
        WebApplicationBuilder builder,
        string authority
    ) =>
        (
            builder.Environment.IsDevelopment()
            && builder.Configuration["Oidc:ClientId"] == "umbrine-workforce"
            && Uri.TryCreate(authority, UriKind.Absolute, out var issuer)
            && issuer.Scheme is "http" or "https"
            && issuer.IsLoopback
            && issuer.AbsolutePath == "/realms/umbrine-workforce"
            && issuer.UserInfo.Length == 0
            && issuer.Query.Length == 0
            && issuer.Fragment.Length == 0
        )
        || (
            builder.Environment.IsEnvironment("Testing")
            && authority == "https://workforce.test"
            && builder.Configuration["Oidc:ClientId"] == "workforce"
        );

    /// <summary>Returns current confirmed roles, an empty set for denied identities, or null when freshness cannot be established.</summary>
    internal async Task<FrozenSet<string>?> GetCurrentRolesAsync(
        Guid objectId,
        TimeProvider clock,
        CancellationToken cancellationToken
    )
    {
        var now = clock.GetTimestamp();
        if (
            snapshots.TryGetValue<RoleSnapshot>(objectId, out var cached)
            && cached is not null
            && clock.GetElapsedTime(cached.StartedAt, now) < Freshness
        )
            return cached.Roles;

        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(TimeSpan.FromSeconds(5));
        try
        {
            using var client = clients.CreateClient(ClientName);
            var access = await credential.GetTokenAsync(
                new TokenRequestContext(["https://graph.microsoft.com/.default"]),
                deadline.Token
            );
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
                "Bearer",
                access.Token
            );
            var roles = await ReadRolesAsync(client, objectId, deadline.Token);
            lock (snapshotWrites)
            {
                // Concurrent requests may finish out of order; an older lookup must not replace a newer one.
                if (
                    snapshots.TryGetValue<RoleSnapshot>(objectId, out var newer)
                    && newer is not null
                    && newer.StartedAt > now
                )
                    return newer.Roles;

                snapshots.Set(
                    objectId,
                    new RoleSnapshot(now, roles),
                    new MemoryCacheEntryOptions
                    {
                        AbsoluteExpirationRelativeToNow = Freshness,
                        Size = 1,
                    }
                );
                return roles;
            }
        }
        catch (Exception error)
            when (!cancellationToken.IsCancellationRequested
                && error
                    is HttpRequestException
                        or JsonException
                        or AuthenticationFailedException
                        or OperationCanceledException
                        or KeyNotFoundException
                        or InvalidOperationException
                        or FormatException
            )
        {
            LogDirectoryUnavailable(logger, error.GetType().Name);
            return null;
        }
    }

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Could not verify current workforce authority ({FailureType})."
    )]
    private static partial void LogDirectoryUnavailable(ILogger logger, string failureType);

    private async Task<FrozenSet<string>> ReadRolesAsync(
        HttpClient client,
        Guid objectId,
        CancellationToken cancellationToken
    )
    {
        using var application =
            await GetAsync(
                client,
                new Uri(
                    Graph,
                    $"servicePrincipals/{settings.ServicePrincipalId:D}?$select=id,appId,appRoles"
                ),
                cancellationToken
            )
            ?? throw new HttpRequestException(
                "The Workforce enterprise application was not found."
            );
        var enterpriseApp = application.RootElement;
        if (
            !enterpriseApp.GetProperty("appId").TryGetGuid(out var applicationId)
            || applicationId != settings.ApplicationId
            || enterpriseApp.GetProperty("id").GetGuid() != settings.ServicePrincipalId
        )
            throw new JsonException("Graph returned an unexpected Workforce application.");

        using var account = await GetAsync(
            client,
            new Uri(Graph, $"users/{objectId:D}?$select=accountEnabled"),
            cancellationToken
        );
        if (account is null || !account.RootElement.GetProperty("accountEnabled").GetBoolean())
            return NoRoles;

        var resourceId = settings.ServicePrincipalId;
        var roleNames = new Dictionary<Guid, string>();
        foreach (var role in enterpriseApp.GetProperty("appRoles").EnumerateArray())
            if (
                role.GetProperty("isEnabled").GetBoolean()
                && role.GetProperty("value").GetString() is { Length: > 0 } name
            )
                roleNames[role.GetProperty("id").GetGuid()] = name;

        var roles = new HashSet<string>(StringComparer.Ordinal);
        var path = $"/v1.0/users/{objectId:D}/appRoleAssignments";
        Uri? next = new(
            Graph,
            $"users/{objectId:D}/appRoleAssignments?$filter=resourceId%20eq%20{resourceId:D}&$select=appRoleId,resourceId"
        );
        for (var pageIndex = 0; next is not null && pageIndex < 32; pageIndex++)
        {
            using var page = await GetAsync(client, next, cancellationToken);
            if (page is null)
                return NoRoles;

            foreach (var assignment in page.RootElement.GetProperty("value").EnumerateArray())
                if (
                    assignment.GetProperty("resourceId").GetGuid() == resourceId
                    && roleNames.TryGetValue(
                        assignment.GetProperty("appRoleId").GetGuid(),
                        out var role
                    )
                )
                    roles.Add(role);

            next = null;
            if (page.RootElement.TryGetProperty("@odata.nextLink", out var link))
            {
                if (
                    !Uri.TryCreate(link.GetString(), UriKind.Absolute, out next)
                    || next.GetLeftPart(UriPartial.Authority)
                        != Graph.GetLeftPart(UriPartial.Authority)
                    || next.UserInfo.Length != 0
                    || next.AbsolutePath != path
                    || next.Fragment.Length != 0
                )
                    throw new JsonException(
                        "Graph returned an invalid Workforce assignment page link."
                    );
            }
        }

        if (next is not null)
            throw new JsonException("Graph returned too many Workforce assignment pages.");

        return roles.ToFrozenSet(StringComparer.Ordinal);
    }

    private static async Task<JsonDocument?> GetAsync(
        HttpClient client,
        Uri uri,
        CancellationToken cancellationToken
    )
    {
        using var response = await client.GetAsync(uri, cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
            return null;

        response.EnsureSuccessStatusCode();
        await using var content = await response.Content.ReadAsStreamAsync(cancellationToken);
        return await JsonDocument.ParseAsync(content, cancellationToken: cancellationToken);
    }

    public void Dispose() => snapshots.Dispose();

    private sealed record RoleSnapshot(long StartedAt, FrozenSet<string> Roles);
}
