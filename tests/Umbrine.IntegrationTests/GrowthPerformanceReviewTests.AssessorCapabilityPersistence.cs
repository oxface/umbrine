using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Umbrine.Access.Contracts;
using Umbrine.Growth.Contracts;
using Umbrine.Growth.Persistence;

namespace Umbrine.IntegrationTests;

public sealed partial class GrowthPerformanceReviewTests
{
    [Fact]
    public async Task Unit_AssessorCapabilities_RelationalSelections_ReplaceAndRejectForeignTenantReferences()
    {
        var setup = await SetupAsync();
        await using var hr = fixture.Services(setup.Hr, setup.Organization);
        await LinkCapabilityAssessorAsync(hr, setup.First);
        await hr.GetRequiredService<IBusinessPermissions>()
            .ChangeAsync(setup.First, new(GrowthPermissions.ManageOwnRoadmap, true, 0), Token);
        var second = await PublishCapabilitySkillAsync(
            hr.GetRequiredService<ISkills>(),
            "Independent expertise"
        );
        var tags = hr.GetRequiredService<ISkillTags>();
        var tag = await tags.CreateAsync(new("Declared area", ""), Token);

        await using var assessor = fixture.Services(setup.First, setup.Organization);
        var capabilities = assessor.GetRequiredService<IMyAssessorCapabilities>();
        var first = Assert.Single(
            (
                await capabilities.OptionsAsync(
                    AssessorCapabilityKind.Skill,
                    new(),
                    "ability",
                    Token
                )
            ).Items
        );
        var saved = await capabilities.SaveAsync(new(0, [first.Id, second.Id], [tag.Id]), Token);

        await using var reloaded = fixture.Services(setup.First, setup.Organization);
        var persisted = reloaded.GetRequiredService<IMyAssessorCapabilities>();
        var loaded = await persisted.GetAsync(Token);
        Assert.Equal(saved.Version, loaded.Version);
        Assert.Equal(2, loaded.Skills.Count);
        Assert.Equal(tag.Id, Assert.Single(loaded.TaggedAreas).Id);
        saved = await persisted.SaveAsync(new(loaded.Version, [second.Id], []), Token);
        Assert.Equal(second.Id, Assert.Single(saved.Skills).Id);
        Assert.Empty(saved.TaggedAreas);
        saved = await persisted.SaveAsync(
            new(saved.Version, [first.Id, second.Id], [tag.Id]),
            Token
        );
        Assert.Equal(2, saved.Skills.Count);

        var other = await SetupAsync();
        await using var outsider = fixture.Services(other.Hr, other.Organization);
        var foreignSkill = await PublishCapabilitySkillAsync(
            outsider.GetRequiredService<ISkills>(),
            "Other tenant capability"
        );
        var database = reloaded.GetRequiredService<GrowthDbContext>();
        var foreignReference = await Assert.ThrowsAsync<PostgresException>(() =>
            database.Database.ExecuteSqlInterpolatedAsync(
                $"""
                INSERT INTO growth.assessor_capability_skills ("OrganizationId", "PersonId", "SkillId")
                SELECT "OrganizationId", "PersonId", {foreignSkill.Id}
                FROM growth.assessor_capability_profiles WHERE "OrganizationId" = {setup.Organization};
                """,
                Token
            )
        );
        Assert.Equal(PostgresErrorCodes.ForeignKeyViolation, foreignReference.SqlState);

        await tags.DeleteAsync(tag.Id, tag.Version, Token);
        await using var afterDeletion = fixture.Services(setup.First, setup.Organization);
        loaded = await afterDeletion.GetRequiredService<IMyAssessorCapabilities>().GetAsync(Token);
        Assert.Equal(2, loaded.Skills.Count);
        Assert.Empty(loaded.TaggedAreas);
    }
}
