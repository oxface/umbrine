using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.Openings;
using Umbrine.Hiring.Contracts.Openings.Blueprints;
using Umbrine.Hiring.Contracts.OpeningTypes;

namespace Umbrine.IntegrationTests;

[Collection("Foundation")]
public sealed class OpeningCodesTests(FoundationFixture fixture)
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private async Task<(Guid Owner, Guid Organization)> PrepareAsync()
    {
        var data = await new HiringCriteriaTests(fixture).Organization();
        await using var scope = fixture.Services(data.Owner, data.Organization);
        var permissions = scope.GetRequiredService<IBusinessPermissions>();
        await permissions.ChangeAsync(data.Owner, new(OpeningPermissions.Maintain, true, 0), Token);
        await permissions.ChangeAsync(
            data.Owner,
            new(OpeningTypePermissions.Maintain, true, 0),
            Token
        );
        return data;
    }

    private async Task<OpeningDetail> SaveCodeAsync(
        (Guid Owner, Guid Organization) data,
        string slug,
        string code
    )
    {
        await using var scope = fixture.Services(data.Owner, data.Organization);
        var service = scope.GetRequiredService<IOpeningsService>();
        var opening = await service.GetAsync(slug, Token);
        return await service.SaveDraftAsync(
            slug,
            new(
                opening.Draft with
                {
                    Code = code,
                    Name = "Backend engineer",
                },
                opening.Version,
                opening.SourceVersion
            ),
            Token
        );
    }

    [Fact]
    public async Task OpeningCode_ChangedAndCleared_RetainsAliasesAndHistory()
    {
        var data = await PrepareAsync();
        OpeningDetail created;
        await using (var scope = fixture.Services(data.Owner, data.Organization))
            created = await scope.GetRequiredService<IOpeningsService>().CreateAsync(Token);

        var first = await SaveCodeAsync(data, created.Slug, "EG4090");
        Assert.Equal("eg4090", first.Slug);
        var second = await SaveCodeAsync(data, first.Slug, "EG4091");
        Assert.Equal("eg4091", second.Slug);
        await using (var scope = fixture.Services(data.Owner, data.Organization))
        {
            var service = scope.GetRequiredService<IOpeningsService>();
            foreach (var alias in new[] { created.Slug, "eg4090", "EG4091" })
            {
                var resolved = await service.GetAsync(alias, Token);
                Assert.Equal(second.Version, resolved.Version);
                Assert.Equal(second.Draft.Code, resolved.Draft.Code);
                Assert.Equal(second.Slug, resolved.Slug);
            }

            var summary = Assert.Single(
                (await service.ListAsync(new(), "EG4091", "code", false, Token)).Items
            );
            Assert.Equal("EG4091", summary.Code);
            Assert.Equal(second.Slug, summary.Slug);
            Assert.Equal(3, (await service.GetHistoryAsync("eg4090", new(), Token)).TotalCount);
            Assert.Equal(
                "eg4091",
                (
                    await scope
                        .GetRequiredService<IOpeningBlueprintService>()
                        .GetAsync("eg4090", Token)
                ).OpeningSlug
            );
        }

        var cleared = await SaveCodeAsync(data, second.Slug, "");
        Assert.Equal(created.Slug, cleared.Slug);
        await using var fresh = fixture.Services(data.Owner, data.Organization);
        Assert.Equal(
            cleared.Version,
            (await fresh.GetRequiredService<IOpeningsService>().GetAsync("eg4090", Token)).Version
        );
        Assert.Equal(
            cleared.Version,
            (await fresh.GetRequiredService<IOpeningsService>().GetAsync("eg4091", Token)).Version
        );
    }

    [Fact]
    public async Task OpeningCode_ReservedAlias_RejectsAnotherOpeningAtomicallyButAllowsOtherOrganizations()
    {
        var data = await PrepareAsync();
        OpeningDetail original;
        OpeningDetail other;
        await using (var scope = fixture.Services(data.Owner, data.Organization))
        {
            var service = scope.GetRequiredService<IOpeningsService>();
            original = await service.CreateAsync(Token);
            other = await service.CreateAsync(Token);
        }

        await SaveCodeAsync(data, original.Slug, "EG4090");
        await SaveCodeAsync(data, original.Slug, "");
        var error = await Assert.ThrowsAsync<HiringValidationException>(() =>
            SaveCodeAsync(data, other.Slug, "eg4090")
        );
        Assert.Equal("hiring.opening.code-in-use", error.Code);
        await using (var scope = fixture.Services(data.Owner, data.Organization))
        {
            var service = scope.GetRequiredService<IOpeningsService>();
            Assert.Equal(other.Version, (await service.GetAsync(other.Slug, Token)).Version);
            Assert.Single((await service.GetHistoryAsync(other.Slug, new(), Token)).Items);
        }

        var outsider = await PrepareAsync();
        await using var outsiderScope = fixture.Services(outsider.Owner, outsider.Organization);
        var outsiderService = outsiderScope.GetRequiredService<IOpeningsService>();
        await Assert.ThrowsAsync<OpeningNotFoundException>(() =>
            outsiderService.GetAsync(original.Slug, Token)
        );
        var outsiderOpening = await outsiderService.CreateAsync(Token);
        var ownAlias = await SaveCodeAsync(outsider, outsiderOpening.Slug, "EG4090");
        Assert.Equal("eg4090", ownAlias.Slug);
    }

    [Fact]
    public async Task OpeningCode_ProposalAppliedThroughAlias_PreservesHumanCode()
    {
        var data = await PrepareAsync();
        OpeningDetail created;
        await using (var scope = fixture.Services(data.Owner, data.Organization))
            created = await scope.GetRequiredService<IOpeningsService>().CreateAsync(Token);
        var opening = await SaveCodeAsync(data, created.Slug, "EG4090");
        await using var fresh = fixture.Services(data.Owner, data.Organization);
        var conversations = fresh.GetRequiredService<IOpeningConversations>();
        var proposal = await conversations.GenerateProposalAsync(
            opening.Slug,
            new(opening.Version, opening.SourceVersion, "Improve description only"),
            Token
        );
        var applied = await conversations.ApplyProposalAsync(
            opening.Slug,
            proposal.Id,
            new(opening.Version, proposal.Version),
            Token
        );
        Assert.Equal("EG4090", applied.Draft.Code);
        Assert.Equal("eg4090", applied.Slug);
    }
}
