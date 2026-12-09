using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Umbrine.Growth.Contracts;

namespace Umbrine.IntegrationTests;

public sealed partial class GrowthObjectiveReviewTests
{
    [Fact]
    public async Task Unit_UnsentClaimDraft_StaysPrivateToTheEmployeeUntilSubmitted()
    {
        const string unsent = "Unsent completion notes that only the employee may read";
        var setup = await SetupAsync();
        await AgreeAsync(setup);
        await using var own = fixture.Services(setup.Owner, setup.Organization.Id);
        var mine = own.GetRequiredService<IMyObjectiveReviews>();
        var saved = await mine.SaveClaimDraftAsync(
            setup.Objective.Slug,
            new(unsent, ["note"], 0),
            Token
        );
        Assert.Equal(unsent, saved.ClaimDraft.Description);
        Assert.Equal(
            unsent,
            (await mine.GetAsync(setup.Objective.Slug, Token)).ClaimDraft.Description
        );

        await using var reviewer = fixture.Services(setup.Reviewer, setup.Organization.Id);
        var assigned = (
            await reviewer
                .GetRequiredService<IAssignedObjectiveReviews>()
                .GetAsync(setup.Objective.Slug, Token)
        ).Review;
        var shared = await reviewer
            .GetRequiredService<ISharedObjectiveReviews>()
            .GetAsync(setup.Person.Slug, setup.Objective.Slug, Token);
        foreach (var seen in new[] { assigned, shared })
        {
            Assert.Equal(0, seen.ClaimDraft.Version);
            Assert.Empty(seen.ClaimDraft.Description);
            Assert.Empty(seen.ClaimDraft.ProgressKeys);
            Assert.Empty(seen.Submissions);
            Assert.DoesNotContain(unsent, JsonSerializer.Serialize(seen));
        }

        // Submitting publishes the claim as an immutable submission; the draft itself stays private.
        var returned = await mine.GetAsync(setup.Objective.Slug, Token);
        var submitted = await SubmitAsync(setup, returned, unsent);
        Assert.Equal(unsent, Assert.Single(submitted.Submissions).Description);
        Assert.Equal(
            unsent,
            (await mine.GetAsync(setup.Objective.Slug, Token)).ClaimDraft.Description
        );

        var afterAssigned = (
            await reviewer
                .GetRequiredService<IAssignedObjectiveReviews>()
                .GetAsync(setup.Objective.Slug, Token)
        ).Review;
        var afterShared = await reviewer
            .GetRequiredService<ISharedObjectiveReviews>()
            .GetAsync(setup.Person.Slug, setup.Objective.Slug, Token);
        foreach (var seen in new[] { afterAssigned, afterShared })
        {
            Assert.Equal(unsent, Assert.Single(seen.Submissions).Description);
            Assert.Empty(seen.ClaimDraft.Description);
        }
    }
}
