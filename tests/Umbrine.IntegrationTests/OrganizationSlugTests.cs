using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Umbrine.Access.Contracts;

namespace Umbrine.IntegrationTests;

[Collection("Foundation")]
public sealed class OrganizationSlugTests(FoundationFixture fixture)
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task ConcurrentCreationWithTheSameNameClaimsDistinctReadableAddresses()
    {
        var user = await fixture.Account(Guid.NewGuid().ToString());
        var name = $"Café Studio {Guid.NewGuid():N}";
        var results = await Task.WhenAll(
            Enumerable
                .Range(0, 8)
                .Select(async _ =>
                {
                    await using var services = fixture.Services(user.Id, null);
                    return await services
                        .GetRequiredService<IOrganizationAccess>()
                        .CreateAsync(name, Token);
                })
        );
        Assert.Equal(8, results.Select(x => x.Slug).Distinct().Count());
        Assert.All(
            results,
            organization =>
            {
                Assert.StartsWith("cafe-studio-", organization.Slug);
                Assert.InRange(organization.Slug.Length, 1, 63);
            }
        );
    }

    [Fact]
    public async Task SlugChangesRetainAllAliasesWithoutChangingIdentityAndCanRestoreAnOwnAlias()
    {
        var user = await fixture.Account(Guid.NewGuid().ToString());
        await using var global = fixture.Services(user.Id, null);
        var directory = global.GetRequiredService<IOrganizationAccess>();
        var created = await directory.CreateAsync($"Original {Guid.NewGuid():N}", Token);
        await using var selected = fixture.Services(user.Id, created.Id);
        var access = selected.GetRequiredService<IOrganizationAccess>();
        var changed = await access.ChangeSlugAsync($" BRAND-{Guid.NewGuid():N} ", 1, Token);
        Assert.Equal(changed.Slug.ToLowerInvariant(), changed.Slug);
        Assert.Equal(created.Id, changed.Id);
        Assert.Equal(2, changed.Version);
        Assert.Equal(
            new OrganizationAdmission(created.Id, changed.Slug),
            await directory.ResolveAdmissionAsync(created.Slug, Token)
        );
        Assert.Equal(
            new OrganizationAdmission(created.Id, changed.Slug),
            await directory.ResolveAdmissionAsync(changed.Slug.ToUpperInvariant(), Token)
        );
        Assert.Null(await directory.ResolveAdmissionAsync(created.Id.ToString("D"), Token));

        var restored = await access.ChangeSlugAsync(created.Slug, changed.Version, Token);
        Assert.Equal(created.Slug, restored.Slug);
        Assert.Equal(
            new OrganizationAdmission(created.Id, restored.Slug),
            await directory.ResolveAdmissionAsync(changed.Slug, Token)
        );
        var history = (await access.GetHistoryAsync(Token))
            .Where(x => x.Action == "organization.slug-changed")
            .ToArray();
        Assert.Equal(2, history.Length);
        Assert.Contains(
            history,
            x =>
                x.Details is OrganizationSlugChangedV1 details
                && details.Slug == changed.Slug
                && details.PreviousSlug == created.Slug
        );

        var similar = await directory.CreateAsync(changed.Slug, Token);
        Assert.NotEqual(changed.Slug, similar.Slug);
        var other = await directory.CreateAsync("Another", Token);
        await using var otherSelected = fixture.Services(user.Id, other.Id);
        await Assert.ThrowsAsync<OrganizationSlugUnavailableException>(() =>
            otherSelected
                .GetRequiredService<IOrganizationAccess>()
                .ChangeSlugAsync(changed.Slug, 1, Token)
        );
    }

    [Fact]
    public async Task ConcurrentSlugClaimsHaveOneWinnerAndNoRejectedHistoryOrLeakedClaims()
    {
        var user = await fixture.Account(Guid.NewGuid().ToString());
        await using var global = fixture.Services(user.Id, null);
        var directory = global.GetRequiredService<IOrganizationAccess>();
        var organizations = new[]
        {
            await directory.CreateAsync("One", Token),
            await directory.CreateAsync("Two", Token),
        };
        var slug = $"claimed-{Guid.NewGuid():N}";
        var outcomes = await Task.WhenAll(
            organizations.Select(async organization =>
            {
                await using var services = fixture.Services(user.Id, organization.Id);
                try
                {
                    return (
                        await services
                            .GetRequiredService<IOrganizationAccess>()
                            .ChangeSlugAsync(slug, 1, Token)
                    ).Id;
                }
                catch (OrganizationSlugUnavailableException)
                {
                    return (Guid?)null;
                }
            })
        );
        var winner = Assert.Single(outcomes, x => x.HasValue);
        Assert.Equal(winner, (await directory.ResolveAdmissionAsync(slug, Token))!.Id);
        foreach (var organization in organizations)
        {
            await using var services = fixture.Services(user.Id, organization.Id);
            var access = services.GetRequiredService<IOrganizationAccess>();
            var current = await access.GetAsync(Token);
            var accepted = (await access.GetHistoryAsync(Token)).Count(x =>
                x.Action == "organization.slug-changed"
            );
            Assert.Equal(organization.Id == winner ? 1 : 0, accepted);
            Assert.Equal(organization.Id == winner ? slug : organization.Slug, current.Slug);
        }
    }

    [Fact]
    public async Task AuditFailureRollsBackCanonicalAddressAndAliasClaimTogether()
    {
        var user = await fixture.Account(Guid.NewGuid().ToString());
        await using var global = fixture.Services(user.Id, null);
        var directory = global.GetRequiredService<IOrganizationAccess>();
        var created = await directory.CreateAsync("Rollback address", Token);
        await using var selected = fixture.Services(user.Id, created.Id);
        var access = selected.GetRequiredService<IOrganizationAccess>();
        await using var connection = new NpgsqlConnection(fixture.SetupConnectionString);
        await connection.OpenAsync(Token);
        await using var install = new NpgsqlCommand(
            $"ALTER TABLE access.history ADD CONSTRAINT reject_slug_{user.Id:N} CHECK (actor_key <> '{user.Id:D}' OR action <> 'organization.slug-changed')",
            connection
        );
        await install.ExecuteNonQueryAsync(Token);
        var failedSlug = $"rollback-{Guid.NewGuid():N}";
        await Assert.ThrowsAnyAsync<DbUpdateException>(() =>
            access.ChangeSlugAsync(failedSlug, 1, Token)
        );
        Assert.Equal(created, await access.GetAsync(Token));
        Assert.Null(await directory.ResolveAdmissionAsync(failedSlug, Token));
        Assert.DoesNotContain(
            await access.GetHistoryAsync(Token),
            x => x.Action == "organization.slug-changed"
        );
    }

    [Fact]
    public async Task InvalidAndStaleChangesLeaveAddressAndHistoryUnchanged()
    {
        var user = await fixture.Account(Guid.NewGuid().ToString());
        await using var global = fixture.Services(user.Id, null);
        var created = await global
            .GetRequiredService<IOrganizationAccess>()
            .CreateAsync("Validation", Token);
        await using var selected = fixture.Services(user.Id, created.Id);
        var access = selected.GetRequiredService<IOrganizationAccess>();
        foreach (
            var slug in new[]
            {
                "",
                "new",
                "create",
                "settings",
                "bad--slug",
                "-bad",
                "bad-",
                "東京",
                new string('a', 64),
            }
        )
            await Assert.ThrowsAsync<AccessValidationException>(() =>
                access.ChangeSlugAsync(slug, 1, Token)
            );

        await Assert.ThrowsAsync<AccessConflictException>(() =>
            access.ChangeSlugAsync("stale", 0, Token)
        );
        Assert.Equal(created, await access.GetAsync(Token));
        Assert.DoesNotContain(
            await access.GetHistoryAsync(Token),
            x => x.Action == "organization.slug-changed"
        );
        await using var foreign = fixture.Services(
            (await fixture.Account(Guid.NewGuid().ToString())).Id,
            created.Id
        );
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            foreign.GetRequiredService<IOrganizationAccess>().ChangeSlugAsync("intruder", 1, Token)
        );
    }

    [Fact]
    public async Task AliasRedirectsPreserveWritesAndQueryAndNeverRevealAnUnadmittedOrganization()
    {
        using var client = fixture.Client(Guid.NewGuid().ToString());
        var session = (await client.GetFromJsonAsync<Session>("/api/session", Token))!;
        client.DefaultRequestHeaders.Add("X-CSRF-TOKEN", session.CsrfToken);
        var created = (
            await (
                await client.PostAsJsonAsync(
                    "/api/organizations",
                    new { name = "HTTP aliases" },
                    Token
                )
            ).Content.ReadFromJsonAsync<OrganizationSummary>(Token)
        )!;
        var slug = $"http-{Guid.NewGuid():N}";
        var change = await client.PutAsJsonAsync(
            $"/api/organizations/{created.Slug}/slug",
            new { slug, expectedVersion = 1 },
            Token
        );
        Assert.Equal(HttpStatusCode.OK, change.StatusCode);
        var changed = (await change.Content.ReadFromJsonAsync<OrganizationSummary>(Token))!;
        var redirect = await client.GetAsync(
            $"/api/organizations/{created.Slug}/members?view=all",
            Token
        );
        Assert.Equal(HttpStatusCode.TemporaryRedirect, redirect.StatusCode);
        Assert.Equal(
            $"/api/organizations/{slug}/members?view=all",
            redirect.Headers.Location!.OriginalString
        );
        Assert.True(redirect.Headers.CacheControl!.NoStore);
        var byId = await client.GetAsync($"/api/organizations/{created.Id}", Token);
        Assert.Equal(HttpStatusCode.Forbidden, byId.StatusCode);
        Assert.Null(byId.Headers.Location);
        var write = await client.PutAsJsonAsync(
            $"/api/organizations/{created.Slug}",
            new { name = "Through alias", expectedVersion = changed.Version },
            Token
        );
        Assert.Equal(HttpStatusCode.TemporaryRedirect, write.StatusCode);
        var accepted = await client.PutAsJsonAsync(
            write.Headers.Location,
            new { name = "Through alias", expectedVersion = changed.Version },
            Token
        );
        Assert.Equal(HttpStatusCode.OK, accepted.StatusCode);
        Assert.Equal(
            "Through alias",
            (await accepted.Content.ReadFromJsonAsync<OrganizationSummary>(Token))!.Name
        );
        Assert.Equal(
            HttpStatusCode.BadRequest,
            (
                await client.PutAsJsonAsync(
                    $"/api/organizations/{slug}/slug",
                    new { slug = (string?)null, expectedVersion = 3 },
                    Token
                )
            ).StatusCode
        );
        client.DefaultRequestHeaders.Remove("X-CSRF-TOKEN");
        Assert.Equal(
            HttpStatusCode.BadRequest,
            (
                await client.PutAsJsonAsync(
                    $"/api/organizations/{slug}/slug",
                    new { slug = "blocked", expectedVersion = 3 },
                    Token
                )
            ).StatusCode
        );
        client.DefaultRequestHeaders.Add("X-CSRF-TOKEN", session.CsrfToken);
        using var foreign = fixture.Client(Guid.NewGuid().ToString());
        foreach (var address in new[] { created.Slug, slug, created.Id.ToString("D") })
        {
            var denied = await foreign.GetAsync($"/api/organizations/{address}", Token);
            Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);
            Assert.Null(denied.Headers.Location);
        }

        await fixture.AdmitAdministratorSuccessorAsync(session.User.Id, created.Id, Token);
        var suspension = await client.PostAsJsonAsync(
            $"/api/organizations/{slug}/members/{session.User.Id}/suspend",
            new { expectedVersion = 1 },
            Token
        );
        Assert.Equal(HttpStatusCode.NoContent, suspension.StatusCode);
        foreach (var address in new[] { created.Slug, slug, created.Id.ToString("D") })
            Assert.Equal(
                HttpStatusCode.Forbidden,
                (await client.GetAsync($"/api/organizations/{address}", Token)).StatusCode
            );
    }

    private sealed record Session(ApplicationUser User, string CsrfToken);
}
