using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Umbrine.Access.Contracts;
using Umbrine.Hiring.Contracts.Criteria;

namespace Umbrine.IntegrationTests;

[Collection("Foundation")]
public sealed class CriterionDefaultsTests(FoundationFixture fixture)
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;
    private static readonly RatingScaleLevel[] Custom =
    [
        new("starting", "Starting"),
        new("practising", "Practising"),
        new("independent", "Independent"),
    ];

    [Fact]
    public async Task CriterionDefaults_ChangedScale_AppliesOnlyToNewCriteriaAndIsAudited()
    {
        var (owner, org) = await new HiringCriteriaTests(fixture).Organization();
        await using var services = fixture.Services(owner, org);
        var criteria = services.GetRequiredService<ICriteriaService>();
        var defaults = services.GetRequiredService<ICriterionDefaults>();
        var before = await criteria.CreateAsync(Token);
        Assert.Equal(5, before.Draft!.Content.Levels.Count);
        var saved = await defaults.SaveAsync(new(0, Custom), Token);
        Assert.Equal(1, saved.Version);
        var after = await criteria.CreateAsync(Token);
        Assert.Equal(Custom.Select(x => x.Key), after.Draft!.Content.Levels.Select(x => x.Key));
        Assert.Equal(5, (await criteria.GetAsync(before.Slug, Token)).Draft!.Content.Levels.Count);

        await using var connection = new NpgsqlConnection(fixture.SetupConnectionString);
        await connection.OpenAsync(Token);
        await using var command = new NpgsqlCommand(
            "SELECT count(*) FROM hiring.history WHERE action = 'criterion-defaults.updated' AND tenant_key = @org",
            connection
        );
        command.Parameters.AddWithValue("org", org.ToString("D"));
        Assert.Equal(1L, await command.ExecuteScalarAsync(Token));
    }

    [Fact]
    public async Task CriterionDefaults_InvalidOrStaleChange_IsRejected()
    {
        var (owner, org) = await new HiringCriteriaTests(fixture).Organization();
        await using var services = fixture.Services(owner, org);
        var defaults = services.GetRequiredService<ICriterionDefaults>();
        await Assert.ThrowsAsync<HiringValidationException>(() =>
            defaults.SaveAsync(new(0, [new("one", "Only")]), Token)
        );
        await Assert.ThrowsAsync<HiringValidationException>(() =>
            defaults.SaveAsync(new(0, [new("one", "First"), new("ONE", "Duplicate")]), Token)
        );
        await defaults.SaveAsync(new(0, Custom), Token);
        await Assert.ThrowsAsync<HiringConflictException>(() =>
            defaults.SaveAsync(new(0, Custom), Token)
        );
    }

    [Fact]
    public async Task CriterionDefaults_OtherOrganization_DoesNotInheritCustomScale()
    {
        var (owner, org) = await new HiringCriteriaTests(fixture).Organization();
        await using var first = fixture.Services(owner, org);
        await first.GetRequiredService<ICriterionDefaults>().SaveAsync(new(0, Custom), Token);
        var (otherOwner, otherOrg) = await new HiringCriteriaTests(fixture).Organization();
        await using var other = fixture.Services(otherOwner, otherOrg);
        Assert.Equal(
            0,
            (await other.GetRequiredService<ICriterionDefaults>().GetAsync(Token)).Version
        );
        Assert.Equal(
            5,
            (await other.GetRequiredService<ICriteriaService>().CreateAsync(Token))
                .Draft!
                .Content
                .Levels
                .Count
        );
    }

    [Fact]
    public async Task CriterionDefaults_ConcurrentFirstWrites_OneWinsAndOtherConflicts()
    {
        var (owner, org) = await new HiringCriteriaTests(fixture).Organization();
        var results = await Task.WhenAll(
            Enumerable
                .Range(0, 2)
                .Select(async _ =>
                {
                    await using var services = fixture.Services(owner, org);
                    try
                    {
                        await services
                            .GetRequiredService<ICriterionDefaults>()
                            .SaveAsync(new(0, Custom), Token);
                        return true;
                    }
                    catch (HiringConflictException)
                    {
                        return false;
                    }
                })
        );
        Assert.Single(results, x => x);
    }

    [Fact]
    public async Task CriterionDefaults_ViewPermission_ReadsButCannotChangeDefaults()
    {
        var (owner, org) = await new HiringCriteriaTests(fixture).Organization(maintain: false);
        await using var services = fixture.Services(owner, org);
        await services
            .GetRequiredService<IBusinessPermissions>()
            .ChangeAsync(owner, new(HiringPermissions.View, true, 0), Token);
        var defaults = services.GetRequiredService<ICriterionDefaults>();
        Assert.Equal(5, (await defaults.GetAsync(Token)).Levels.Count);
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            defaults.SaveAsync(new(0, Custom), Token)
        );
    }
}
