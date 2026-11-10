using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Umbrine.Access.Contracts;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.InterviewContent;
using Umbrine.Hiring.Contracts.InterviewMethods;

namespace Umbrine.IntegrationTests;

[Collection("Foundation")]
public sealed class InterviewMethodsTests(FoundationFixture fixture)
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task InterviewMethods_OrganizationAndPersonalChanges_RetainIndependentVersionsAndRejectStaleWrites()
    {
        var (owner, org) = await new HiringCriteriaTests(fixture).Organization();
        await using var services = fixture.Services(owner, org);
        await services
            .GetRequiredService<IBusinessPermissions>()
            .ChangeAsync(owner, new(InterviewContentPermissions.Maintain, true, 0), Token);
        var methods = services.GetRequiredService<IInterviewMethods>();
        Assert.Equal("", (await methods.GetPersonalAsync(Token)).Instructions);
        var shared = await methods.SaveOrganizationAsync(
            new(0, "Reserve candidate questions and preserve role handoffs."),
            Token
        );
        var personal = await methods.SavePersonalAsync(
            new(0, "Begin with reported work; use conditional depth probes."),
            Token
        );
        var context = await methods.GetContextAsync(Token);
        Assert.Equal(shared.Instructions, context.OrganizationInstructions);
        Assert.Equal(personal.Instructions, context.PersonalInstructions);
        Assert.Equal(1, shared.Version);
        Assert.Equal(1, personal.Version);
        await Assert.ThrowsAsync<HiringConflictException>(() =>
            methods.SavePersonalAsync(new(0, "Stale"), Token)
        );
        await Assert.ThrowsAsync<HiringValidationException>(() =>
            methods.SavePersonalAsync(new(1, new string('x', 16001)), Token)
        );
    }

    [Fact]
    public async Task InterviewMethods_Viewer_ChangesOnlyOwnMethodAndCannotReadAnotherAuthorsInstructionsThroughAudit()
    {
        var (owner, org) = await new HiringCriteriaTests(fixture).Organization();
        var member = await fixture.Account("methods-" + Guid.NewGuid());
        var email = $"{Guid.NewGuid():N}@example.test";
        await using (var services = fixture.Services(owner, org))
        {
            var invitation = await services
                .GetRequiredService<IOrganizationInvitations>()
                .CreateAsync(email, Token);
            await using var recipient = fixture.Services(member.Id, null, email);
            await recipient
                .GetRequiredService<IOrganizationInvitations>()
                .AcceptAsync(invitation.Token, Token);
            var permissions = services.GetRequiredService<IBusinessPermissions>();
            await permissions.ChangeAsync(
                owner,
                new(InterviewContentPermissions.Maintain, true, 0),
                Token
            );
            await permissions.ChangeAsync(
                member.Id,
                new(InterviewContentPermissions.View, true, 0),
                Token
            );
            var methods = services.GetRequiredService<IInterviewMethods>();
            await methods.SaveOrganizationAsync(new(0, "Shared structure"), Token);
            await methods.SavePersonalAsync(new(0, "PRIVATE-METHOD-TEXT"), Token);
        }

        await using (var services = fixture.Services(member.Id, org))
        {
            var methods = services.GetRequiredService<IInterviewMethods>();
            var context = await methods.GetContextAsync(Token);
            Assert.Equal("Shared structure", context.OrganizationInstructions);
            Assert.Empty(context.PersonalInstructions);
            Assert.False((await methods.GetOrganizationAsync(Token)).CanEdit);
            await Assert.ThrowsAsync<AccessDeniedException>(() =>
                methods.SaveOrganizationAsync(new(1, "Forbidden"), Token)
            );
            await methods.SavePersonalAsync(new(0, "My own method"), Token);
        }

        await using var connection = new NpgsqlConnection(fixture.SetupConnectionString);
        await connection.OpenAsync(Token);
        await using var command = new NpgsqlCommand(
            "SELECT details::text FROM hiring.history WHERE tenant_key = @org AND subject_type = 'personal-interview-method'",
            connection
        );
        command.Parameters.AddWithValue("org", org.ToString("D"));
        await using var reader = await command.ExecuteReaderAsync(Token);
        var count = 0;
        while (await reader.ReadAsync(Token))
        {
            Assert.DoesNotContain(
                "PRIVATE-METHOD-TEXT",
                reader.GetString(0),
                StringComparison.Ordinal
            );
            Assert.DoesNotContain("My own method", reader.GetString(0), StringComparison.Ordinal);
            count++;
        }

        Assert.Equal(2, count);
    }

    [Fact]
    public async Task InterviewMethods_OtherOrganization_DoesNotInheritPreferences()
    {
        var (owner, org) = await new HiringCriteriaTests(fixture).Organization();
        await using (var first = fixture.Services(owner, org))
        {
            await first
                .GetRequiredService<IBusinessPermissions>()
                .ChangeAsync(owner, new(InterviewContentPermissions.Maintain, true, 0), Token);
            await first
                .GetRequiredService<IInterviewMethods>()
                .SaveOrganizationAsync(new(0, "First organization"), Token);
            await first
                .GetRequiredService<IInterviewMethods>()
                .SavePersonalAsync(new(0, "Private first method"), Token);
        }

        var (otherOwner, otherOrg) = await new HiringCriteriaTests(fixture).Organization();
        await using var other = fixture.Services(otherOwner, otherOrg);
        await other
            .GetRequiredService<IBusinessPermissions>()
            .ChangeAsync(otherOwner, new(InterviewContentPermissions.View, true, 0), Token);
        var context = await other.GetRequiredService<IInterviewMethods>().GetContextAsync(Token);
        Assert.Empty(context.OrganizationInstructions);
        Assert.Empty(context.PersonalInstructions);
    }
}
