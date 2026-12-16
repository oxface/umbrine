using System.Data.Common;
using Gloaming.Persistence.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;
using Umbrine.Access.Persistence;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.Openings;
using Umbrine.Hiring.Contracts.OpeningTypes;
using Umbrine.Hiring.Persistence;
using Umbrine.Personnel.Contracts;
using Umbrine.Personnel.Persistence;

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
        Assert.Contains(reviews, item =>
            item.Details!.Value.GetProperty("Opening")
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

    [Fact]
    public async Task OpeningPreparation_DetailAndTeamWrites_ReadOnlyAssignedPeople()
    {
        var data = await PrepareAsync();
        await using var setup = fixture.Services(data.Owner, data.Organization);
        var people = setup.GetRequiredService<IPeople>();
        var coordinator = await RecordPersonAsync(people, "Coordinator");
        var bystander = await RecordPersonAsync(people, "Bystander");
        var linkedBystander = await RecordPersonAsync(people, "Linked bystander");
        var bystanderAccount = await JoinAsync(setup);
        linkedBystander = await people.LinkAccountAsync(
            linkedBystander.Slug,
            new(bystanderAccount, linkedBystander.Version),
            Token
        );
        var unrelated = new[] { bystander.Id, linkedBystander.Id, bystanderAccount };

        var reads = new ReadRecorder();
        await using var measured = Measured(data, reads);

        // Positive control: the recorder observes every row of a full directory read.
        var directory = await measured.GetRequiredService<IPersonnelDirectory>().ListAsync(Token);
        Assert.Contains(directory, person => person.Id == linkedBystander.Id && person.IsAvailable);
        Assert.Contains(reads.From("personnel.people"), read =>
            read.ReadCalls == directory.Count + 1
        );
        Assert.Contains(reads.From("access.memberships"), read => read.ReadCalls >= 3);
        reads.Clear();

        var service = measured.GetRequiredService<IOpeningPreparationService>();
        var assigned = await service.SaveTeamAsync(
            data.Opening.Slug,
            new(0, coordinator.Id, data.Person.Id),
            Token
        );
        Assert.Equal("Coordinator", assigned.Coordinator!.DisplayName);
        AssertAssignedReads();

        var detail = await service.GetAsync(data.Opening.Slug, Token);
        Assert.Equal("Opening reviewer", detail.Reviewer!.DisplayName);
        Assert.True(detail.Reviewer.IsAvailable);
        Assert.True(detail.Reviewer.HasAccount);
        Assert.False(detail.Coordinator!.HasAccount);
        Assert.True(detail.CanReview);
        AssertAssignedReads();

        var reviewed = await service.RecordReviewAsync(data.Opening.Slug, Request(detail), Token);
        Assert.Equal(OpeningPreparationStatus.Reviewed, reviewed.Status);
        AssertAssignedReads();

        void AssertAssignedReads()
        {
            var personReads = reads.From("personnel.people").ToArray();
            Assert.NotEmpty(personReads);
            Assert.All(personReads, read =>
            {
                Assert.InRange(read.ReadCalls, 0, 3);
                Assert.Contains(data.Person.Id, read.Parameters);
                Assert.Contains(coordinator.Id, read.Parameters);
            });
            var membershipReads = reads.From("access.memberships").ToArray();
            Assert.NotEmpty(membershipReads);
            Assert.All(membershipReads, read => Assert.InRange(read.ReadCalls, 0, 2));
            Assert.All(reads.All, read =>
                Assert.DoesNotContain(read.Parameters, value => unrelated.Contains(value))
            );
            reads.Clear();
        }
    }

    [Fact]
    public async Task OpeningTeamCandidates_SearchedPage_MaterializesOnlyThePageInScope()
    {
        var data = await PrepareAsync();
        var other = await PrepareAsync();
        await using (var foreign = fixture.Services(other.Owner, other.Organization))
            await RecordPersonAsync(foreign.GetRequiredService<IPeople>(), "Alpha foreign");
        await using var setup = fixture.Services(data.Owner, data.Organization);
        var people = setup.GetRequiredService<IPeople>();
        var ann = await RecordPersonAsync(people, "Alpha Ann");
        var bob = await RecordPersonAsync(people, "alpha Bob");
        var cid = await RecordPersonAsync(people, "Alpha Cid");
        var suspended = await RecordPersonAsync(people, "Alpha Dee");
        var account = await JoinAsync(setup);
        await people.LinkAccountAsync(suspended.Slug, new(account, suspended.Version), Token);
        await people.CreateAsync(new("Alpha draft", null), Token);
        var underscore = await RecordPersonAsync(people, "Alpha_underscore");
        var access = setup.GetRequiredService<IOrganizationAccess>();
        var membership = (await access.ListMembersAsync(Token)).Single(x => x.UserId == account);
        await access.SuspendMembershipAsync(account, membership.Version, Token);

        var reads = new ReadRecorder();
        await using var measured = Measured(data, reads);
        var service = measured.GetRequiredService<IOpeningPreparationService>();

        // Positive control: the directory projection materializes every recorded person.
        var directory = await measured.GetRequiredService<IPersonnelDirectory>().ListAsync(Token);
        Assert.Contains(reads.From("personnel.people"), read =>
            read.ReadCalls == directory.Count + 1
        );
        Assert.Equal(6, directory.Count);
        reads.Clear();

        var first = await service.ListPeopleAsync(new(0, 2), " alpha ", Token);
        Assert.Equal([ann.Id, bob.Id], first.Items.Select(person => person.PersonId));
        Assert.Equal(4, first.TotalCount);
        AssertPageReads(2);

        var second = await service.ListPeopleAsync(new(1, 2), "ALPHA", Token);
        Assert.Equal([cid.Id, underscore.Id], second.Items.Select(person => person.PersonId));
        Assert.Equal(4, second.TotalCount);
        Assert.All(second.Items, person => Assert.True(person.IsAvailable));
        AssertPageReads(2);

        // Search text is literal: LIKE wildcards in the term match only themselves.
        var literal = await service.ListPeopleAsync(new(0, 25), "_", Token);
        Assert.Equal(underscore.Id, Assert.Single(literal.Items).PersonId);
        Assert.Equal(1, literal.TotalCount);
        reads.Clear();

        var all = await service.ListPeopleAsync(new(0, 3), null, Token);
        Assert.Equal(5, all.TotalCount);
        Assert.Equal([ann.Id, bob.Id, cid.Id], all.Items.Select(person => person.PersonId));
        AssertPageReads(3);

        var last = await service.ListPeopleAsync(new(1, 3), null, Token);
        Assert.Equal([underscore.Id, data.Person.Id], last.Items.Select(person => person.PersonId));
        Assert.True(last.Items[1].HasAccount);
        Assert.DoesNotContain(last.Items, person => person.PersonId == suspended.Id);
        AssertPageReads(3);

        void AssertPageReads(int pageSize)
        {
            var personReads = reads.From("personnel.people").ToArray();
            Assert.NotEmpty(personReads);
            Assert.All(personReads, read => Assert.InRange(read.ReadCalls, 0, pageSize + 1));
            Assert.All(reads.From("access.memberships"), read =>
                Assert.InRange(read.ReadCalls, 0, 2)
            );
            reads.Clear();
        }
    }

    private ServiceProvider Measured(Workspace data, ReadRecorder reads) =>
        fixture.Services(data.Owner, data.Organization, configureServices: services =>
        {
            services.ConfigureDbContext<AccessDbContext>(
                options => options.AddInterceptors(reads),
                ServiceLifetime.Singleton
            );
            services.ConfigureDbContext<PersonnelDbContext>(options =>
                options.AddInterceptors(reads)
            );
        });

    private async Task<Guid> JoinAsync(IServiceProvider administrator)
    {
        var account = await fixture.Account(Guid.NewGuid().ToString());
        var email = $"{Guid.NewGuid():N}@example.test";
        var invitation = await administrator
            .GetRequiredService<IOrganizationInvitations>()
            .CreateAsync(email, Token);
        await using var recipient = fixture.Services(account.Id, null, email);
        await recipient
            .GetRequiredService<IOrganizationInvitations>()
            .AcceptAsync(invitation.Token, Token);
        return account.Id;
    }

    private static async Task<PersonDetail> RecordPersonAsync(IPeople people, string name)
    {
        var draft = await people.CreateAsync(new(name, null), Token);
        return await people.ApplyAsync(draft.Slug, draft.Version, Token);
    }

    // ReadCalls counts DbDataReader.Read calls, so a fully read result reports its rows plus one.
    private sealed record Read(string Sql, Guid[] Parameters, int ReadCalls);

    // Records each completed reader with its parameter identities and read calls.
    private sealed class ReadRecorder : DbCommandInterceptor
    {
        private readonly List<Read> reads = [];

        public IReadOnlyList<Read> All
        {
            get
            {
                lock (reads)
                    return reads.ToArray();
            }
        }

        public IEnumerable<Read> From(string relation) =>
            All.Where(read => read.Sql.Contains($"{relation} ", StringComparison.Ordinal));

        public void Clear()
        {
            lock (reads)
                reads.Clear();
        }

        public override ValueTask<InterceptionResult> DataReaderClosingAsync(
            DbCommand command,
            DataReaderClosingEventData eventData,
            InterceptionResult result
        )
        {
            Record(command, eventData.ReadCount);
            return ValueTask.FromResult(result);
        }

        public override InterceptionResult DataReaderClosing(
            DbCommand command,
            DataReaderClosingEventData eventData,
            InterceptionResult result
        )
        {
            Record(command, eventData.ReadCount);
            return result;
        }

        private void Record(DbCommand command, int readCalls)
        {
            var parameters = command
                .Parameters.Cast<DbParameter>()
                .SelectMany(parameter =>
                    parameter.Value switch
                    {
                        Guid value => [value],
                        Guid[] values => values,
                        _ => Array.Empty<Guid>(),
                    }
                )
                .ToArray();
            lock (reads)
                reads.Add(new(command.CommandText, parameters, readCalls));
        }
    }
}
