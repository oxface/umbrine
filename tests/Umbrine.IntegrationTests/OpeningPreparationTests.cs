using Gloaming.Persistence.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.Openings;
using Umbrine.Hiring.Contracts.OpeningTypes;
using Umbrine.Hiring.Persistence;
using Umbrine.Personnel.Contracts;

namespace Umbrine.IntegrationTests;

[Collection("Foundation")]
public sealed class OpeningPreparationTests(FoundationFixture fixture)
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private sealed record Workspace(
        Guid Owner,
        Guid Organization,
        OpeningDetail Opening,
        string Criterion,
        PersonDetail Person
    );

    private async Task<Workspace> PrepareAsync(bool reviewPermission = true)
    {
        var (owner, organization) = await new HiringCriteriaTests(fixture).Organization();
        await using var scope = fixture.Services(owner, organization);
        var grants = scope.GetRequiredService<IBusinessPermissions>();
        foreach (
            var permission in new[]
            {
                OpeningPermissions.Maintain,
                OpeningTypePermissions.View,
                PersonnelPermissions.Manage,
                PersonnelPermissions.LinkAccounts,
            }
        )
            await grants.ChangeAsync(owner, new(permission, true, 0), Token);
        if (reviewPermission)
            await grants.ChangeAsync(owner, new(OpeningPermissions.Review, true, 0), Token);
        var people = scope.GetRequiredService<IPeople>();
        var person = await people.CreateAsync(new("Opening reviewer", null), Token);
        person = await people.ApplyAsync(person.Slug, person.Version, Token);
        person = await people.LinkAccountAsync(person.Slug, new(owner, person.Version), Token);
        var criteria = scope.GetRequiredService<ICriteriaService>();
        var criterion = await criteria.CreateAsync(Token);
        await criteria.SaveDraftAsync(
            criterion.Slug,
            new(criterion.Draft!.Content with { Name = "Testing" }, "", criterion.Version),
            Token
        );
        var openings = scope.GetRequiredService<IOpeningsService>();
        var opening = await openings.CreateAsync(Token);
        opening = await openings.SaveDraftAsync(
            opening.Slug,
            new(
                opening.Draft with
                {
                    Name = "Engineer",
                    Description = "Need",
                    AdditionalCriteria = [new(criterion.Slug, 1)],
                },
                opening.Version,
                opening.SourceVersion
            ),
            Token
        );
        return new(owner, organization, opening, criterion.Slug, person);
    }

    private static RecordOpeningPreparationReview Request(
        OpeningPreparationDetail detail,
        string comment = "Requirements checked"
    ) =>
        new(
            detail.Version,
            detail.OpeningVersion,
            detail.SourceVersion,
            detail.CurrentFingerprint,
            comment
        );

    [Fact]
    public async Task OpeningPreparation_ReviewAndDraftChanges_RetainsSnapshotWithoutChangingOpeningVersion()
    {
        var data = await PrepareAsync();
        await using var scope = fixture.Services(data.Owner, data.Organization);
        var service = scope.GetRequiredService<IOpeningPreparationService>();
        var initial = await service.GetAsync(data.Opening.Slug, Token);
        Assert.Equal(OpeningPreparationStatus.NotReviewed, initial.Status);
        var assigned = await service.SaveTeamAsync(
            data.Opening.Slug,
            new(initial.Version, data.Person.Id, data.Person.Id),
            Token
        );
        Assert.True(assigned.CanReview);
        var reviewed = await service.RecordReviewAsync(data.Opening.Slug, Request(assigned), Token);
        Assert.Equal(OpeningPreparationStatus.Reviewed, reviewed.Status);
        Assert.Equal(data.Owner, reviewed.LastReview!.ReviewerUserId);
        var openings = scope.GetRequiredService<IOpeningsService>();
        var opening = await openings.GetAsync(data.Opening.Slug, Token);
        Assert.Equal(data.Opening.Version, opening.Version);
        opening = await openings.SaveDraftAsync(
            opening.Slug,
            new(opening.Draft with { Name = "New title" }, opening.Version, opening.SourceVersion),
            Token
        );
        Assert.Equal(
            OpeningPreparationStatus.Reviewed,
            (await service.GetAsync(opening.Slug, Token)).Status
        );
        opening = await openings.SaveDraftAsync(
            opening.Slug,
            new(
                opening.Draft with
                {
                    Requirements =
                    [
                        new(data.Criterion, "strong", OpeningPriority.High, "Evidence", false),
                    ],
                },
                opening.Version,
                opening.SourceVersion
            ),
            Token
        );
        var changed = await service.GetAsync(opening.Slug, Token);
        Assert.Equal(OpeningPreparationStatus.ChangedSinceReview, changed.Status);
        Assert.Equal(
            reviewed.LastReview with
            {
                ReviewedAt = changed.LastReview!.ReviewedAt,
            },
            changed.LastReview
        );
        Assert.InRange(
            (reviewed.LastReview.ReviewedAt - changed.LastReview.ReviewedAt).Duration(),
            TimeSpan.Zero,
            TimeSpan.FromMicroseconds(1)
        );
        await Assert.ThrowsAsync<HiringConflictException>(() =>
            service.RecordReviewAsync(opening.Slug, Request(reviewed), Token)
        );
        var again = await service.RecordReviewAsync(
            opening.Slug,
            Request(changed, "New targets checked"),
            Token
        );
        Assert.Equal(OpeningPreparationStatus.Reviewed, again.Status);
        var history = await openings.GetHistoryAsync(opening.Slug, new(0, 100), Token);
        var reviews = history
            .Items.Where(item => item.Action == "opening.preparation-reviewed")
            .ToArray();
        Assert.Equal(2, reviews.Length);
        Assert.Contains(
            reviews,
            item =>
                item.Details.GetProperty("Opening")
                    .GetProperty("Draft")
                    .GetProperty("Name")
                    .GetString() == "Engineer"
        );
    }

    [Fact]
    public async Task OpeningPreparation_ChangedDraftRubric_InvalidatesReviewWithoutOpeningMutation()
    {
        var data = await PrepareAsync();
        await using var scope = fixture.Services(data.Owner, data.Organization);
        var service = scope.GetRequiredService<IOpeningPreparationService>();
        var assigned = await service.SaveTeamAsync(
            data.Opening.Slug,
            new(0, null, data.Person.Id),
            Token
        );
        var reviewed = await service.RecordReviewAsync(data.Opening.Slug, Request(assigned), Token);
        var criteria = scope.GetRequiredService<ICriteriaService>();
        var criterion = await criteria.GetAsync(data.Criterion, Token);
        await criteria.SaveDraftAsync(
            criterion.Slug,
            new(
                criterion.Draft!.Content with
                {
                    Description = "New rubric expectations",
                },
                "",
                criterion.Version
            ),
            Token
        );
        var changed = await service.GetAsync(data.Opening.Slug, Token);
        Assert.Equal(OpeningPreparationStatus.ChangedSinceReview, changed.Status);
        Assert.Equal(data.Opening.Version, changed.OpeningVersion);
        await Assert.ThrowsAsync<HiringConflictException>(() =>
            service.RecordReviewAsync(data.Opening.Slug, Request(reviewed), Token)
        );
    }

    [Fact]
    public async Task OpeningPreparation_AssignmentWithoutPermissionOrLinkedAccount_DoesNotAllowReview()
    {
        var data = await PrepareAsync(reviewPermission: false);
        await using var scope = fixture.Services(data.Owner, data.Organization);
        var service = scope.GetRequiredService<IOpeningPreparationService>();
        var assigned = await service.SaveTeamAsync(
            data.Opening.Slug,
            new(0, data.Person.Id, data.Person.Id),
            Token
        );
        Assert.False(assigned.CanReview);
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            service.RecordReviewAsync(data.Opening.Slug, Request(assigned), Token)
        );
        await scope
            .GetRequiredService<IBusinessPermissions>()
            .ChangeAsync(data.Owner, new(OpeningPermissions.Review, true, 0), Token);
        var person = await scope
            .GetRequiredService<IPeople>()
            .CreateAsync(new("No login", null), Token);
        person = await scope
            .GetRequiredService<IPeople>()
            .ApplyAsync(person.Slug, person.Version, Token);
        assigned = await service.SaveTeamAsync(
            data.Opening.Slug,
            new(assigned.Version, data.Person.Id, person.Id),
            Token
        );
        Assert.False(assigned.CanReview);
        Assert.False(assigned.Reviewer!.HasAccount);
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            service.RecordReviewAsync(data.Opening.Slug, Request(assigned), Token)
        );
    }

    [Fact]
    public async Task OpeningPreparation_ReviewerWithoutMaintenance_CanReviewButCannotChangeTheTeam()
    {
        var data = await PrepareAsync();
        await using var scope = fixture.Services(data.Owner, data.Organization);
        var service = scope.GetRequiredService<IOpeningPreparationService>();
        var assigned = await service.SaveTeamAsync(
            data.Opening.Slug,
            new(0, null, data.Person.Id),
            Token
        );
        await scope
            .GetRequiredService<IBusinessPermissions>()
            .ChangeAsync(data.Owner, new(OpeningPermissions.Maintain, false, 1), Token);
        await using var reviewer = fixture.Services(data.Owner, data.Organization);
        var reviews = reviewer.GetRequiredService<IOpeningPreparationService>();
        Assert.True((await reviews.GetAsync(data.Opening.Slug, Token)).CanReview);
        var notice = Assert.Single(
            await WorkflowNoticeAssertions.ListWorkflowNoticesAsync(reviewer, "hiring.", Token)
        );
        Assert.Equal("hiring.opening-review", notice.Key.Kind);
        Assert.Equal($"/openings/{data.Opening.Slug}?tab=preparation", notice.Path);
        var reviewed = await reviews.RecordReviewAsync(data.Opening.Slug, Request(assigned), Token);
        Assert.Equal(OpeningPreparationStatus.Reviewed, reviewed.Status);
        Assert.Empty(
            await WorkflowNoticeAssertions.ListWorkflowNoticesAsync(reviewer, "hiring.", Token)
        );
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            reviews.SaveTeamAsync(data.Opening.Slug, new(reviewed.Version, null, null), Token)
        );
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            reviewer
                .GetRequiredService<IOpeningsService>()
                .SaveDraftAsync(
                    data.Opening.Slug,
                    new(data.Opening.Draft, data.Opening.Version, data.Opening.SourceVersion),
                    Token
                )
        );
        Assert.Contains(
            (
                await reviewer
                    .GetRequiredService<IOpeningsService>()
                    .GetHistoryAsync(data.Opening.Slug, new(), Token)
            ).Items,
            item => item.Action == "opening.preparation-reviewed"
        );
    }

    [Fact]
    public async Task OpeningPreparation_TeamConflictsForeignReferencesAndTenantGuard_RejectWrites()
    {
        var data = await PrepareAsync();
        var other = await PrepareAsync();
        await using var scope = fixture.Services(data.Owner, data.Organization);
        var service = scope.GetRequiredService<IOpeningPreparationService>();
        await Assert.ThrowsAsync<HiringValidationException>(() =>
            service.SaveTeamAsync(data.Opening.Slug, new(0, other.Person.Id, null), Token)
        );
        var assigned = await service.SaveTeamAsync(
            data.Opening.Slug,
            new(0, null, data.Person.Id),
            Token
        );
        await Assert.ThrowsAsync<HiringConflictException>(() =>
            service.SaveTeamAsync(data.Opening.Slug, new(0, null, data.Person.Id), Token)
        );
        var db = scope.GetRequiredService<HiringDbContext>();
        var type = db
            .Model.GetEntityTypes()
            .Single(entity => entity.ClrType.Name == "OpeningPreparation")
            .ClrType;
        var foreignRow = Activator.CreateInstance(type, nonPublic: true)!;
        var entry = db.Add(foreignRow);
        entry.Property("OrganizationId").CurrentValue = other.Organization;
        entry.Property("OpeningId").CurrentValue = Guid.NewGuid();
        Assert.Throws<TenantOwnershipException>(() => db.SaveChanges());
        await Assert.ThrowsAsync<TenantOwnershipException>(() => db.SaveChangesAsync(Token));
        await using var foreign = fixture.Services(other.Owner, other.Organization);
        await Assert.ThrowsAsync<OpeningNotFoundException>(() =>
            foreign
                .GetRequiredService<IOpeningPreparationService>()
                .GetAsync(data.Opening.Slug, Token)
        );
        Assert.Equal(OpeningPreparationStatus.NotReviewed, assigned.Status);
    }

    [Fact]
    public async Task OpeningPreparation_BusyOpening_RefusesReviewWithoutAuditOrVersionAdvance()
    {
        var data = await PrepareAsync();
        await using var scope = fixture.Services(data.Owner, data.Organization);
        var service = scope.GetRequiredService<IOpeningPreparationService>();
        var assigned = await service.SaveTeamAsync(
            data.Opening.Slug,
            new(0, null, data.Person.Id),
            Token
        );
        await using var blocker = fixture.Services(data.Owner, data.Organization);
        var blockedDb = blocker.GetRequiredService<HiringDbContext>();
        await using var transaction = await blockedDb.Database.BeginTransactionAsync(Token);
        await blockedDb.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT 1 FROM hiring.openings WHERE \"OrganizationId\" = {data.Organization} AND \"Slug\" = {data.Opening.Slug} FOR UPDATE",
            Token
        );
        await Assert.ThrowsAsync<HiringConflictException>(() =>
            service.RecordReviewAsync(data.Opening.Slug, Request(assigned), Token)
        );
        Assert.Equal(assigned.Version, (await service.GetAsync(data.Opening.Slug, Token)).Version);
        Assert.DoesNotContain(
            (
                await scope
                    .GetRequiredService<IOpeningsService>()
                    .GetHistoryAsync(data.Opening.Slug, new(0, 100), Token)
            ).Items,
            item => item.Action == "opening.preparation-reviewed"
        );
    }
}
