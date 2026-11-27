using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;
using Umbrine.Growth.Contracts;
using Umbrine.Personnel.Contracts;

namespace Umbrine.IntegrationTests;

public sealed partial class GrowthPerformanceReviewTests
{
    [Fact]
    public async Task Unit_AssessorEvidence_ReorderedReferences_PreserveSummariesAndSavedOrder()
    {
        var setup = await SetupAsync();
        await using var admin = fixture.Services(setup.Hr, setup.Organization);
        await LinkCapabilityAssessorAsync(admin, setup.First);
        await admin
            .GetRequiredService<IBusinessPermissions>()
            .ChangeAsync(setup.First, new(GrowthPermissions.ManageOwnRoadmap, true, 0), Token);
        for (var index = 0; index < 2; index++)
        {
            var review = await StartAsync(setup);
            await AssessAsync(setup, review.Id, Content(setup, "Prior contribution"));
            await CloseAsync(
                setup,
                review.Id,
                Content(setup, "Confirmed", ReviewLevelDecision.Confirm)
            );
        }

        await using var assessor = fixture.Services(setup.First, setup.Organization);
        var capabilities = assessor.GetRequiredService<IMyAssessorCapabilities>();
        var choices = (await capabilities.EvidenceOptionsAsync(new(), null, Token)).Items.ToArray();
        Assert.Equal(2, choices.Length);
        var skill = Assert.Single(
            (
                await capabilities.OptionsAsync(AssessorCapabilityKind.Skill, new(), null, Token)
            ).Items
        );
        var saved = await capabilities.SaveAsync(
            new(0, [skill.Id], [], choices.Select(choice => choice.Reference).ToArray()),
            Token
        );
        var reversed = choices.Reverse().ToArray();
        saved = await capabilities.SaveAsync(
            new(
                saved.Version,
                [skill.Id],
                [],
                reversed.Select(choice => choice.Reference).ToArray()
            ),
            Token
        );
        Assert.Equal<AssessorEvidenceChoice>(reversed, saved.Evidence);

        await using var reloaded = fixture.Services(setup.First, setup.Organization);
        var persisted = reloaded.GetRequiredService<IMyAssessorCapabilities>();
        Assert.Equal<AssessorEvidenceChoice>(reversed, (await persisted.GetAsync(Token)).Evidence);
        saved = await persisted.SaveAsync(
            new(saved.Version, [skill.Id], [], [reversed[1].Reference]),
            Token
        );
        Assert.Equal(reversed[1], Assert.Single(saved.Evidence));
    }

    [Fact]
    public async Task Unit_AssessorEvidence_FinalizedOwnSources_SharedMetadataDoesNotGrantReviewAccess()
    {
        var setup = await SetupAsync();
        await using var admin = fixture.Services(setup.Hr, setup.Organization);
        var grants = admin.GetRequiredService<IBusinessPermissions>();
        await LinkCapabilityAssessorAsync(admin, setup.First);
        await grants.ChangeAsync(
            setup.First,
            new(GrowthPermissions.ManageOwnRoadmap, true, 0),
            Token
        );
        await using var assessor = fixture.Services(setup.First, setup.Organization);
        var profile = assessor.GetRequiredService<IMyAssessorCapabilities>();

        var source = await StartAsync(setup);
        const string privateFeedback = "PRIVATE source feedback";
        await AssessAsync(setup, source.Id, Content(setup, privateFeedback));
        Assert.Empty((await profile.EvidenceOptionsAsync(new(), null, Token)).Items);

        var closed = await CloseAsync(
            setup,
            source.Id,
            Content(setup, privateFeedback, ReviewLevelDecision.Confirm)
        );
        var ownContribution = Assert.Single(
            (await profile.EvidenceOptionsAsync(new(), "ability", Token)).Items
        );
        Assert.Equal(AssessorEvidenceKind.PriorContribution, ownContribution.Summary.Kind);
        Assert.Equal(closed.Id, ownContribution.ReviewId);
        Assert.Equal(1, ownContribution.Summary.Revision);
        Assert.Equal(setup.Skill, ownContribution.Summary.SkillSlug);

        await using var reviewed = fixture.Services(setup.Employee, setup.Organization);
        var ownOutcome = Assert.Single(
            (
                await reviewed
                    .GetRequiredService<IMyAssessorCapabilities>()
                    .EvidenceOptionsAsync(new(), null, Token)
            ).Items
        );
        Assert.Equal(AssessorEvidenceKind.ConfirmedSkill, ownOutcome.Summary.Kind);
        var choice = Assert.Single(
            (await profile.OptionsAsync(AssessorCapabilityKind.Skill, new(), null, Token)).Items
        );
        await Assert.ThrowsAsync<GrowthValidationException>(() =>
            profile.SaveAsync(new(0, [choice.Id], [], [ownOutcome.Reference]), Token)
        );
        var saved = await profile.SaveAsync(
            new(0, [choice.Id], [], [ownContribution.Reference]),
            Token
        );
        Assert.Equal(ownContribution, Assert.Single((await profile.GetAsync(Token)).Evidence));

        await using var reloaded = fixture.Services(setup.First, setup.Organization);
        var persisted = reloaded.GetRequiredService<IMyAssessorCapabilities>();
        Assert.Equal(ownContribution, Assert.Single((await persisted.GetAsync(Token)).Evidence));
        saved = await persisted.SaveAsync(new(saved.Version, [choice.Id], []), Token);
        Assert.Equal(ownContribution, Assert.Single(saved.Evidence));
        saved = await persisted.SaveAsync(
            new(saved.Version, [choice.Id], [], [ownContribution.Reference]),
            Token
        );
        Assert.Equal(ownContribution, Assert.Single(saved.Evidence));

        // A different HR reviewer can see the candidate's disclosure without access to the source PPR.
        await grants.ChangeAsync(
            setup.Second,
            new(PerformanceReviewPermissions.Contribute, false, 1),
            Token
        );
        await grants.ChangeAsync(
            setup.Second,
            new(PerformanceReviewPermissions.Prepare, true, 0),
            Token
        );
        var people = admin.GetRequiredService<IPeople>();
        var subject = await people.CreateAsync(new("Prepare another employee", null), Token);
        subject = await people.ApplyAsync(subject.Slug, subject.Version, Token);
        subject = await people.ChangeResponsibleHrAsync(
            subject.Slug,
            new(setup.Second, true, subject.Version),
            Token
        );

        await using var receivingHr = fixture.Services(setup.Second, setup.Organization);
        var service = receivingHr.GetRequiredService<IPerformanceReviews>();
        await Assert.ThrowsAsync<AccessDeniedException>(() => service.GetAsync(closed.Id, Token));
        var draft = await service.CreateAsync(new(subject.Slug), Token);
        draft = await service.SavePreparationAsync(
            draft.Id,
            new(
                draft.Preparation with
                {
                    Skills = [new(setup.Skill, 1, "basic", [])],
                },
                draft.Version
            ),
            Token
        );
        var match = Assert.Single((await service.AssessorCoverageAsync(draft.Id, Token)).Matches);
        Assert.Equal(setup.First, match.Person.UserId);
        Assert.Equal(ownContribution.Summary, Assert.Single(match.Evidence));
        var serialized = JsonSerializer.Serialize(match);
        Assert.DoesNotContain(closed.Id.ToString("D"), serialized);
        Assert.DoesNotContain(ownContribution.Reference.SourceId.ToString("D"), serialized);
        Assert.DoesNotContain(privateFeedback, serialized);
        Assert.DoesNotContain(closed.Person.Name, serialized);

        await persisted.SaveAsync(new(saved.Version, [choice.Id], [], []), Token);
        await using var afterRemoval = fixture.Services(setup.First, setup.Organization);
        Assert.Empty(
            (
                await afterRemoval.GetRequiredService<IMyAssessorCapabilities>().GetAsync(Token)
            ).Evidence
        );
        Assert.Empty(
            Assert.Single((await service.AssessorCoverageAsync(draft.Id, Token)).Matches).Evidence
        );
    }
}
