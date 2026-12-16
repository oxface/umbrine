using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;
using Umbrine.Growth.Contracts;
using Umbrine.Personnel.Contracts;

namespace Umbrine.IntegrationTests;

public sealed partial class GrowthPerformanceReviewTests
{
    [Fact]
    public async Task Unit_ReviewList_PagesOnlyAuthorizedSummariesAndRechecksRevocation()
    {
        var s = await SetupAsync();
        var outsider = await MemberAsync(s.Hr, s.Organization);
        await using var hr = fixture.Services(s.Hr, s.Organization);
        var service = hr.GetRequiredService<IPerformanceReviews>();
        var first = await service.CreateAsync(new(s.Person.Slug), Token);
        var second = await service.CreateAsync(new(s.Person.Slug), Token);
        second = await service.SavePreparationAsync(
            second.Id,
            new(
                second.Preparation with
                {
                    Stages = [new("assessors", "Assessors", [new(s.First, true)])],
                },
                second.Version
            ),
            Token
        );
        var people = hr.GetRequiredService<IPeople>();
        var otherPerson = await people.CreateAsync(new("Another employee", null), Token);
        otherPerson = await people.ApplyAsync(otherPerson.Slug, otherPerson.Version, Token);
        otherPerson = await people.ChangeResponsibleHrAsync(
            otherPerson.Slug,
            new(s.Hr, true, otherPerson.Version),
            Token
        );
        var hidden = await service.CreateAsync(new(otherPerson.Slug), Token);
        var all = new[] { first.Id, second.Id, hidden.Id };

        await AssertReviewListAsync(s, s.Hr, all, all);
        await AssertReviewListAsync(s, s.Employee, all, [first.Id, second.Id]);
        await AssertReviewListAsync(s, s.First, all, [second.Id]);
        await AssertReviewListAsync(s, outsider, all, []);

        var grants = hr.GetRequiredService<IBusinessPermissions>();
        await grants.ChangeAsync(
            s.First,
            new(PerformanceReviewPermissions.Contribute, false, 1),
            Token
        );
        await AssertReviewListAsync(s, s.First, all, []);
        await grants.ChangeAsync(
            s.First,
            new(PerformanceReviewPermissions.ReturnStage, true, 0),
            Token
        );
        hidden = await service.SavePreparationAsync(
            hidden.Id,
            new(hidden.Preparation with { CoordinatorUserIds = [s.First] }, hidden.Version),
            Token
        );
        await AssertReviewListAsync(s, s.First, all, [hidden.Id]);

        await people.ChangeResponsibleHrAsync(
            otherPerson.Slug,
            new(s.Hr, false, otherPerson.Version),
            Token
        );
        await AssertReviewListAsync(s, s.Hr, all, [first.Id, second.Id]);
        await AssertReviewListAsync(s, s.First, all, [hidden.Id]);
    }

    [Fact]
    public async Task Unit_ReviewList_UsesLiveEmployeeLinkAndRetainedSelfAssessmentAssignment()
    {
        var s = await SetupAsync();
        var active = await StartAsync(s, selfAssessment: true);
        await using var hr = fixture.Services(s.Hr, s.Organization);
        var service = hr.GetRequiredService<IPerformanceReviews>();
        var draft = await service.CreateAsync(new(s.Person.Slug), Token);
        var all = new[] { active.Id, draft.Id };
        var grants = hr.GetRequiredService<IBusinessPermissions>();
        await grants.ChangeAsync(
            s.Employee,
            new(PerformanceReviewPermissions.Contribute, true, 0),
            Token
        );
        await AssertReviewListAsync(s, s.Employee, all, all);

        var people = hr.GetRequiredService<IPeople>();
        var person = await people.GetAsync(s.Person.Slug, Token);
        person = await people.UnlinkAccountAsync(
            person.Slug,
            new("Review ownership changed", person.Version),
            Token
        );
        // Every account ever linked to the person is the subject: a former employee account keeps
        // no access through its retained self-assessment assignment, even while preparing.
        await AssertReviewListAsync(s, s.Employee, all, []);

        await people.LinkAccountAsync(person.Slug, new(s.Second, person.Version), Token);
        // Becoming the employee cannot turn a retained assessor assignment into self-assessment authority.
        await AssertReviewListAsync(s, s.Second, all, []);
        await grants.ChangeAsync(s.Second, new(GrowthPermissions.ManageOwnRoadmap, true, 0), Token);
        await AssertReviewListAsync(s, s.Second, all, all);
    }

    private async Task AssertReviewListAsync(
        Setup s,
        Guid actor,
        IReadOnlyList<Guid> all,
        Guid[] expected
    )
    {
        await using var scope = fixture.Services(actor, s.Organization);
        var service = scope.GetRequiredService<IPerformanceReviews>();
        var result = await service.ListAsync(new(0, 100), Token);
        Assert.Equal(expected.Length, result.TotalCount);
        Assert.Equal(expected.Order(), result.Items.Select(x => x.Id).Order());
        for (var pageIndex = 0; pageIndex <= expected.Length; pageIndex++)
        {
            var page = await service.ListAsync(new(pageIndex, 1), Token);
            Assert.Equal(expected.Length, page.TotalCount);
            Assert.Equal(
                result.Items.Skip(pageIndex).Take(1).Select(x => x.Id),
                page.Items.Select(x => x.Id)
            );
        }

        foreach (var id in all)
        {
            if (expected.Contains(id))
                Assert.Equal(id, (await service.GetAsync(id, Token)).Id);
            else
                await Assert.ThrowsAsync<AccessDeniedException>(() => service.GetAsync(id, Token));
        }
    }
}
