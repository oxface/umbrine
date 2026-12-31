using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Umbrine.Inference.Allowance;

namespace Umbrine.IntegrationTests;

[Collection("Foundation")]
public sealed class InferenceAllowanceTests(FoundationFixture fixture)
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    // Each provider supplies its own context, with the save guards of the customer host.
    private ServiceProvider Services() => fixture.Services(Guid.NewGuid(), null);

    [Fact]
    public async Task InferenceAllowance_UnlistedOrganization_IsDeniedWithoutUsage()
    {
        await using var services = Services();
        var allowance = services.GetRequiredService<IInferenceAllowance>();
        var organization = Guid.NewGuid();
        Assert.False(await allowance.IsConfiguredAsync(organization, Token));
        await Assert.ThrowsAsync<InferenceAllowanceException>(() =>
            allowance.ReserveAsync(organization, 100, Token)
        );
    }

    [Fact]
    public async Task InferenceAllowance_ConcurrentReservations_EnforcesOrganizationLimit()
    {
        var organization = Guid.NewGuid();
        await fixture.SetInferenceLimit(organization.ToString("D"), 1, 1000);
        var results = await Task.WhenAll(
            Enumerable
                .Range(0, 4)
                .Select(async _ =>
                {
                    await using var services = Services();
                    try
                    {
                        await services
                            .GetRequiredService<IInferenceAllowance>()
                            .ReserveAsync(organization, 100, Token);
                        return true;
                    }
                    catch (InferenceAllowanceException)
                    {
                        return false;
                    }
                })
        );
        Assert.Single(results, x => x);
    }

    [Fact]
    public async Task InferenceAllowance_TokenCeiling_RejectsReservationBeforeProvider()
    {
        var organization = Guid.NewGuid();
        await fixture.SetInferenceLimit(organization.ToString("D"), 10, 100);
        await using var services = Services();
        var allowance = services.GetRequiredService<IInferenceAllowance>();
        await allowance.ReserveAsync(organization, 80, Token);
        var error = await Assert.ThrowsAsync<InferenceAllowanceException>(() =>
            allowance.ReserveAsync(organization, 21, Token)
        );
        Assert.Equal("inference.organization-token-limit", error.Code);
        // A rejected transaction must not leave a phantom reservation in the same context.
        await allowance.ReserveAsync(organization, 20, Token);
        await Assert.ThrowsAsync<InferenceAllowanceException>(() =>
            allowance.ReserveAsync(organization, 1, Token)
        );
    }

    [Fact]
    public async Task InferenceAllowance_PolicyRevokedAfterUse_DeniesNextReservationWithoutRestart()
    {
        var organization = Guid.NewGuid();
        await fixture.SetInferenceLimit(organization.ToString("D"), 10, 1000);
        await using var services = Services();
        var allowance = services.GetRequiredService<IInferenceAllowance>();
        Assert.True(await allowance.IsConfiguredAsync(organization, Token));
        await allowance.ReserveAsync(organization, 100, Token);

        await fixture.SetInferenceLimit(organization.ToString("D"), 0, 0);
        Assert.False(await allowance.IsConfiguredAsync(organization, Token));
        await Assert.ThrowsAsync<InferenceAllowanceException>(() =>
            allowance.ReserveAsync(organization, 100, Token)
        );

        await fixture.SetInferenceLimit(organization.ToString("D"), 2, 1000);
        await allowance.ReserveAsync(organization, 100, Token);
        await Assert.ThrowsAsync<InferenceAllowanceException>(() =>
            allowance.ReserveAsync(organization, 100, Token)
        );
    }

    [Fact]
    public async Task InferenceAllowance_DisabledInstallation_DeniesFundedOrganization()
    {
        var organization = Guid.NewGuid();
        await fixture.SetInferenceLimit(organization.ToString("D"), 10, 1000);
        await fixture.SetInferenceLimit("installation", 0, 0);
        try
        {
            await using var services = Services();
            var allowance = services.GetRequiredService<IInferenceAllowance>();
            Assert.False(await allowance.IsConfiguredAsync(organization, Token));
            await Assert.ThrowsAsync<InferenceAllowanceException>(() =>
                allowance.ReserveAsync(organization, 100, Token)
            );
        }
        finally
        {
            await fixture.SetInferenceLimit("installation", 100000, 10000000000);
        }
    }

    [Theory]
    [InlineData(false, "inference.installation-token-limit")]
    [InlineData(true, "inference.installation-call-limit")]
    public async Task InferenceAllowance_InstallationCeiling_IdentifiesPolicyAndRetainsUsage(
        bool calls,
        string expectedCode
    )
    {
        var organization = Guid.NewGuid();
        await fixture.SetInferenceLimit(organization.ToString("D"), 10, 1000);
        await using var services = Services();
        var allowance = services.GetRequiredService<IInferenceAllowance>();
        await allowance.ReserveAsync(organization, 1, Token);
        var month = TimeProvider
            .System.GetUtcNow()
            .ToString("yyyy-MM", System.Globalization.CultureInfo.InvariantCulture);
        async Task<AllowanceUsage> ReadUsageAsync(string scope) =>
            await services
                .GetRequiredService<InferenceUsageDbContext>()
                .Database.SqlQuery<AllowanceUsage>(
                    $"SELECT \"Month\", \"Calls\", \"Tokens\" AS \"ReservedTokens\" FROM inference.usage WHERE \"Scope\" = {scope} AND \"Month\" = {month}"
                )
                .SingleAsync(Token);
        var before = await ReadUsageAsync("installation");
        await fixture.SetInferenceLimit(
            "installation",
            calls ? before.Calls : 100000,
            before.ReservedTokens + 100
        );
        try
        {
            var error = await Assert.ThrowsAsync<InferenceAllowanceException>(() =>
                allowance.ReserveAsync(organization, 101, Token)
            );
            Assert.Equal(expectedCode, error.Code);
            var after = await ReadUsageAsync("installation");
            Assert.Equal(before.Calls, after.Calls);
            Assert.Equal(before.ReservedTokens, after.ReservedTokens);
            Assert.Equal(1, (await ReadUsageAsync(organization.ToString("D"))).Calls);
        }
        finally
        {
            await fixture.SetInferenceLimit("installation", 100000, 10000000000);
        }
    }

    [Fact]
    public async Task InferenceAllowance_CustomerLogin_CannotGrantItsOwnLimits()
    {
        await using var connection = new NpgsqlConnection(fixture.ConnectionString);
        await connection.OpenAsync(Token);
        foreach (
            var sql in new[]
            {
                "INSERT INTO inference.limits (\"Scope\", \"MonthlyCalls\", \"MonthlyTokens\") VALUES ('forbidden', 1, 1)",
                "UPDATE inference.limits SET \"MonthlyCalls\" = 1000000",
                "DELETE FROM inference.limits",
            }
        )
        {
            var error = await Assert.ThrowsAsync<PostgresException>(async () =>
            {
                await using var command = new NpgsqlCommand(sql, connection);
                await command.ExecuteNonQueryAsync(Token);
            });
            Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, error.SqlState);
        }
    }
}
