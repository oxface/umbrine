using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;
using Umbrine.Growth.Contracts;

namespace Umbrine.IntegrationTests;

public sealed partial class GrowthPerformanceReviewTests
{
    [Fact]
    public async Task Unit_ScheduleEndpoints_ResolveTheOpaquePersonIdLikeTheSlug()
    {
        var setup = await SetupAsync();
        await using var hr = fixture.Services(setup.Hr, setup.Organization);
        await using var other = fixture.Services(setup.First, setup.Organization);
        var schedule = hr.GetRequiredService<IPerformanceReviewRecurrence>();
        var id = setup.Person.Id.ToString("D");
        var grants = hr.GetRequiredService<IBusinessPermissions>();
        await grants.ChangeAsync(
            setup.Hr,
            new(PerformanceReviewPermissions.ConfigureRecurrence, true, 0),
            Token
        );
        await grants.ChangeAsync(
            setup.First,
            new(PerformanceReviewPermissions.Prepare, true, 0),
            Token
        );
        var settings = await schedule.SettingsAsync(Token);
        await schedule.SaveSettingsAsync(new(true, 12, 1, settings.Version), Token);

        var bySlug = await schedule.GetScheduleAsync(setup.Person.Slug, Token);
        var byId = await schedule.GetScheduleAsync(id, Token);
        Assert.Equal(setup.Person.Id, byId.Person.PersonId);
        Assert.Equal(setup.Person.Slug, byId.Person.PersonSlug);
        Assert.Equal(bySlug.Status, byId.Status);

        var saved = await schedule.SaveFirstTargetAsync(
            id,
            new(new(2031, 3, 31), byId.FirstTargetVersion),
            Token
        );
        Assert.Equal(new DateOnly(2031, 3, 31), saved.TargetOn);
        var draft = await schedule.PrepareScheduledReviewAsync(id, Token);
        Assert.Equal(draft, (await schedule.GetScheduleAsync(setup.Person.Slug, Token)).ReviewId);

        // The id grants nothing a slug would not: unassigned preparers and unknown ids stay not found.
        await Assert.ThrowsAsync<GrowthNotFoundException>(() =>
            other.GetRequiredService<IPerformanceReviewRecurrence>().GetScheduleAsync(id, Token)
        );
        await Assert.ThrowsAsync<GrowthNotFoundException>(() =>
            schedule.GetScheduleAsync(Guid.NewGuid().ToString("D"), Token)
        );
    }
}
