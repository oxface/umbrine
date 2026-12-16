using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Umbrine.Access.Contracts;
using Umbrine.Contracts;
using Umbrine.Growth.Contracts;
using Umbrine.Growth.Persistence;
using Umbrine.Personnel.Contracts;

namespace Umbrine.IntegrationTests;

[Collection("Foundation")]
public sealed class GrowthHistoricalAssessmentTests(FoundationFixture fixture)
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task HistoricalAssessment_Admission_RequiresOwnAuthorityAndCurrentTrustedPersonLink()
    {
        var (owner, organization) = await OrganizationAsync();
        await using var scope = fixture.Services(owner, organization.Id);
        var service = scope.GetRequiredService<IMyAssessmentHistory>();
        await Assert.ThrowsAsync<AccessDeniedException>(() => service.ListAsync(new(), Token));
        await GrantAsync(owner, organization.Id, owner, GrowthPermissions.ManageOwnRoadmap);
        Assert.Equal(
            "growth.roadmap.person-link-required",
            (
                await Assert.ThrowsAsync<GrowthValidationException>(() =>
                    service.CreateAsync(Token)
                )
            ).Code
        );
        var person = await PersonAsync(owner, organization.Id, owner);
        var record = await service.CreateAsync(Token);
        Assert.Equal(
            record.Slug,
            Assert.Single((await service.ListAsync(new(), Token)).Items).Slug
        );
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            scope.GetRequiredService<ISkills>().ListAsync(new(), null, null, null, Token)
        );
        await using var update = fixture.Services(owner, organization.Id);
        await update
            .GetRequiredService<IPeople>()
            .UnlinkAccountAsync(person.Slug, new("Source access test", person.Version), Token);
        await Assert.ThrowsAsync<GrowthValidationException>(() =>
            service.GetAsync(record.Slug, Token)
        );
    }

    [Fact]
    public async Task HistoricalAssessment_NestedSourcesAndCorrections_PreservesExactTextAndIndependentReportedCounts()
    {
        var (owner, organization) = await ReadyAsync();
        string slug;
        long recordedVersion;
        await using (var scope = fixture.Services(owner, organization.Id))
        {
            var service = scope.GetRequiredService<IMyAssessmentHistory>();
            var record = await service.CreateAsync(Token);
            slug = record.Slug;
            var content = Content();
            record = await service.SaveAsync(slug, new(content, record.Version), Token);
            // Replacing the same relational keys must also work while tracked.
            record = await service.SaveAsync(
                slug,
                new(content with { Notes = "Exact second save\r\n" }, record.Version),
                Token
            );
            record = await service.RecordAsync(slug, record.Version, Token);
            recordedVersion = record.Version;
            Assert.Equal(HistoricalAssessmentState.Recorded, record.State);
            Assert.NotNull(record.RecordedAt);
            Assert.Equal(
                new[]
                {
                    HistoricalGradeComparison.Exceeds,
                    HistoricalGradeComparison.Unknown,
                    HistoricalGradeComparison.Unassessed,
                },
                record.Comparisons.Select(x => x.Comparison)
            );
            Assert.Equal(99, Assert.Single(record.Content.ReportedSummaries).Meets);
            Assert.Equal(1.25m, Assert.Single(record.Content.Skills[0].Experience).Xp);
            Assert.Equal(
                "pm",
                Assert.Single(record.Content.Skills[0].Contributions).ParticipantKey
            );
            await Assert.ThrowsAsync<GrowthConflictException>(() =>
                service.SaveAsync(slug, new(content, record.Version), Token)
            );
            await Assert.ThrowsAsync<GrowthValidationException>(() =>
                service.CorrectAsync(slug, new("  ", record.Version), Token)
            );
        }

        await using (var scope = fixture.Services(owner, organization.Id))
        {
            var service = scope.GetRequiredService<IMyAssessmentHistory>();
            var record = await service.GetAsync(slug, Token);
            Assert.Equal(Content().SourceText, record.Content.SourceText);
            Assert.Equal(Content().Skills[0].Narrative, record.Content.Skills[0].Narrative);
            record = await service.CorrectAsync(
                slug,
                new("Fix transcription only", record.Version),
                Token
            );
            Assert.Null(record.RecordedAt);
            record = await service.SaveAsync(
                slug,
                new(
                    record.Content with
                    {
                        Participants = [],
                        Conclusions = [],
                        ReportedSummaries = [],
                        Skills =
                        [
                            record.Content.Skills[0] with
                            {
                                Narrative = "Corrected",
                                Experience = [],
                                Contributions = [],
                            },
                        ],
                    },
                    record.Version
                ),
                Token
            );
            Assert.Single(record.Content.Skills);
            Assert.Empty(record.Content.Skills[0].Experience);
            record = await service.RecordAsync(slug, record.Version, Token);
            var history = await service.HistoryAsync(slug, new(0, 100), Token);
            Assert.Equal(7, history.TotalCount);
            var entries = new List<HistoricalAssessmentHistoryEntry>();
            foreach (var item in history.Items)
                entries.Add(await service.HistoryEntryAsync(slug, item.Id, Token));

            var prior = Assert.Single(entries, x => x.Record.Version == recordedVersion);
            Assert.Equal(Content().SourceText, prior.Record.Content.SourceText);
            Assert.Equal(Content().Skills[0].Narrative, prior.Record.Content.Skills[0].Narrative);
            Assert.Equal(
                "Fix transcription only",
                Assert
                    .Single(entries, x => x.Action == "historical-assessment.correction-started")
                    .Reason
            );
            Assert.Equal(owner.ToString("D"), prior.ActorId);
            Assert.NotNull(
                Assert.Single(entries, x => x.Action == "historical-assessment.created").Record
            );
            await Assert.ThrowsAsync<GrowthConflictException>(() =>
                service.CorrectAsync(slug, new("Stale", recordedVersion), Token)
            );
        }
    }

    [Fact]
    public async Task HistoricalAssessment_PrivateSources_RefusesOtherPeopleTenantsAndRevokedAuthority()
    {
        var (owner, organization) = await ReadyAsync();
        await using var scope = fixture.Services(owner, organization.Id);
        var service = scope.GetRequiredService<IMyAssessmentHistory>();
        var record = await service.CreateAsync(Token);
        var entryId = Assert
            .Single((await service.HistoryAsync(record.Slug, new(), Token)).Items)
            .Id;
        var member = await MemberAsync(owner, organization.Id);
        await PersonAsync(owner, organization.Id, member);
        await GrantAsync(owner, organization.Id, member, GrowthPermissions.ManageOwnRoadmap);
        await using var other = fixture.Services(member, organization.Id);
        var otherService = other.GetRequiredService<IMyAssessmentHistory>();
        Assert.Empty((await otherService.ListAsync(new(), Token)).Items);
        await Assert.ThrowsAsync<GrowthNotFoundException>(() =>
            otherService.GetAsync(record.Slug, Token)
        );
        await Assert.ThrowsAsync<GrowthNotFoundException>(() =>
            otherService.HistoryAsync(record.Slug, new(), Token)
        );
        await Assert.ThrowsAsync<GrowthNotFoundException>(() =>
            otherService.HistoryEntryAsync(record.Slug, entryId, Token)
        );
        var otherRecord = await otherService.CreateAsync(Token);
        await Assert.ThrowsAsync<GrowthNotFoundException>(() =>
            otherService.HistoryEntryAsync(otherRecord.Slug, entryId, Token)
        );
        await Assert.ThrowsAsync<GrowthNotFoundException>(() =>
            otherService.SaveAsync(record.Slug, new(Content(), record.Version), Token)
        );
        var (foreign, tenant) = await ReadyAsync();
        await using var foreignScope = fixture.Services(foreign, tenant.Id);
        var foreignService = foreignScope.GetRequiredService<IMyAssessmentHistory>();
        await Assert.ThrowsAsync<GrowthNotFoundException>(() =>
            foreignService.GetAsync(record.Slug, Token)
        );
        var foreignRecord = await foreignService.CreateAsync(Token);
        await Assert.ThrowsAsync<GrowthNotFoundException>(() =>
            foreignService.HistoryEntryAsync(foreignRecord.Slug, entryId, Token)
        );
        Assert.Equal(
            "historical-assessment.created",
            (await service.HistoryEntryAsync(record.Slug, entryId, Token)).Action
        );
        await scope
            .GetRequiredService<IBusinessPermissions>()
            .ChangeAsync(owner, new(GrowthPermissions.ManageOwnRoadmap, false, 1), Token);
        await Assert.ThrowsAsync<AccessDeniedException>(() => service.GetAsync(record.Slug, Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            service.HistoryEntryAsync(record.Slug, entryId, Token)
        );
    }

    [Fact]
    public async Task HistoricalAssessment_HistoryPage_ReadsSummariesWithoutSnapshots()
    {
        var (owner, organization) = await ReadyAsync();
        string slug;
        await using (var scope = fixture.Services(owner, organization.Id))
        {
            var service = scope.GetRequiredService<IMyAssessmentHistory>();
            var record = await service.CreateAsync(Token);
            slug = record.Slug;
            record = await service.SaveAsync(
                slug,
                new(Content() with { SourceText = new string('a', 1_000_000) }, record.Version),
                Token
            );
            record = await service.RecordAsync(slug, record.Version, Token);
            record = await service.CorrectAsync(
                slug,
                new("Replace the transcription", record.Version),
                Token
            );
            await service.SaveAsync(
                slug,
                new(Content() with { SourceText = new string('b', 1_000_000) }, record.Version),
                Token
            );
        }

        var reads = new AuditPayloadReads();
        await using var observed = fixture.Services(
            owner,
            organization.Id,
            configureServices: services =>
                services.AddDbContext<GrowthDbContext>(options => options.AddInterceptors(reads))
        );
        var observedService = observed.GetRequiredService<IMyAssessmentHistory>();
        var history = await observedService.HistoryAsync(slug, new(0, 100), Token);

        Assert.Equal(5, history.TotalCount);
        Assert.Equal(0, reads.FullSnapshots);
        Assert.Equal(0, reads.SnapshotReferences);
        Assert.All(history.Items, item => Assert.Equal(owner.ToString("D"), item.ActorId));

        var recorded = await observedService.HistoryEntryAsync(
            slug,
            Assert.Single(history.Items, x => x.Action == "historical-assessment.recorded").Id,
            Token
        );
        Assert.Equal(new string('a', 1_000_000), recorded.Record.Content.SourceText);
        Assert.Equal(HistoricalAssessmentState.Recorded, recorded.Record.State);
        Assert.Null(recorded.Reason);
        var correction = await observedService.HistoryEntryAsync(
            slug,
            Assert
                .Single(history.Items, x => x.Action == "historical-assessment.correction-started")
                .Id,
            Token
        );
        Assert.Equal("Replace the transcription", correction.Reason);
        Assert.Equal(
            new string('b', 1_000_000),
            (await observedService.HistoryEntryAsync(slug, history.Items[0].Id, Token))
                .Record
                .Content
                .SourceText
        );
    }

    [Fact]
    public async Task HistoricalAssessment_DuplicateSourceAndInvalidReferences_RejectsWithoutPersistingChanges()
    {
        var (owner, organization) = await ReadyAsync();
        await using var scope = fixture.Services(owner, organization.Id);
        var service = scope.GetRequiredService<IMyAssessmentHistory>();
        var record = await service.CreateAsync(Token);
        await Assert.ThrowsAsync<GrowthValidationException>(() =>
            service.RecordAsync(record.Slug, record.Version, Token)
        );
        var content = Content();
        await Assert.ThrowsAsync<GrowthValidationException>(() =>
            service.SaveAsync(
                record.Slug,
                new(
                    content with
                    {
                        Conclusions = [content.Conclusions[0] with { ParticipantKey = "outsider" }],
                    },
                    record.Version
                ),
                Token
            )
        );
        record = await service.SaveAsync(record.Slug, new(content, record.Version), Token);
        await using var duplicateScope = fixture.Services(owner, organization.Id);
        var duplicateService = duplicateScope.GetRequiredService<IMyAssessmentHistory>();
        var duplicate = await duplicateService.CreateAsync(Token);
        Assert.Equal(
            "growth.assessment.source-duplicate",
            (
                await Assert.ThrowsAsync<GrowthValidationException>(() =>
                    duplicateService.SaveAsync(
                        duplicate.Slug,
                        new(content, duplicate.Version),
                        Token
                    )
                )
            ).Code
        );
        await using var verify = fixture.Services(owner, organization.Id);
        Assert.Equal(
            1,
            (
                await verify
                    .GetRequiredService<IMyAssessmentHistory>()
                    .GetAsync(duplicate.Slug, Token)
            ).Version
        );
    }

    [Fact]
    public async Task HistoricalAssessment_AuditFailure_RollsBackSourceAndVersion()
    {
        var (owner, organization) = await ReadyAsync();
        string slug;
        await using (var scope = fixture.Services(owner, organization.Id))
            slug = (await scope.GetRequiredService<IMyAssessmentHistory>().CreateAsync(Token)).Slug;
        await using var connection = new NpgsqlConnection(fixture.SetupConnectionString);
        await connection.OpenAsync(Token);
        var function = "reject_history_" + Guid.NewGuid().ToString("N");
        await using var setup = new NpgsqlCommand(
            $"""
            CREATE FUNCTION growth.{function}() RETURNS trigger LANGUAGE plpgsql AS $$ BEGIN RAISE EXCEPTION 'test audit failure'; END $$;
            CREATE TRIGGER {function} BEFORE INSERT ON growth.history FOR EACH ROW WHEN (NEW.action = 'historical-assessment.saved') EXECUTE FUNCTION growth.{function}();
            """,
            connection
        );
        await setup.ExecuteNonQueryAsync(Token);
        try
        {
            await using var scope = fixture.Services(owner, organization.Id);
            await Assert.ThrowsAsync<DbUpdateException>(() =>
                scope
                    .GetRequiredService<IMyAssessmentHistory>()
                    .SaveAsync(slug, new(Content(), 1), Token)
            );
            await using var verify = fixture.Services(owner, organization.Id);
            var service = verify.GetRequiredService<IMyAssessmentHistory>();
            var record = await service.GetAsync(slug, Token);
            Assert.Equal(1, record.Version);
            Assert.Empty(record.Content.Skills);
            Assert.Single((await service.HistoryAsync(slug, new(), Token)).Items);
        }
        finally
        {
            await using var cleanup = new NpgsqlCommand(
                $"DROP TRIGGER {function} ON growth.history; DROP FUNCTION growth.{function}();",
                connection
            );
            await cleanup.ExecuteNonQueryAsync(CancellationToken.None);
        }
    }

    [Fact]
    public async Task HistoricalAssessment_HttpBoundary_RequiresCsrfAndValidatesSourceContent()
    {
        var subject = "historical-http-" + Guid.NewGuid();
        var owner = (await fixture.Account(subject)).Id;
        await using var global = fixture.Services(owner, null);
        var organization = await global
            .GetRequiredService<IOrganizationAccess>()
            .CreateAsync("Historical HTTP", Token);
        foreach (
            var permission in new[]
            {
                PersonnelPermissions.Manage,
                PersonnelPermissions.LinkAccounts,
                GrowthPermissions.ManageOwnRoadmap,
            }
        )
            await GrantAsync(owner, organization.Id, owner, permission);
        await PersonAsync(owner, organization.Id, owner);
        using var client = fixture.Client(subject);
        var path = $"/api/organizations/{organization.Slug}/growth/me/assessment-history";
        Assert.Equal(
            HttpStatusCode.BadRequest,
            (await client.PostAsync(path, null, Token)).StatusCode
        );
        var session = (await client.GetFromJsonAsync<Session>("/api/session", Token))!;
        client.DefaultRequestHeaders.Add("X-CSRF-TOKEN", session.CsrfToken);
        var response = await client.PostAsync(path, null, Token);
        response.EnsureSuccessStatusCode();
        var record = (await response.Content.ReadFromJsonAsync<HistoricalAssessmentDetail>(Token))!;
        Assert.Equal(
            HttpStatusCode.UnprocessableEntity,
            (
                await client.PostAsJsonAsync(
                    path + "/" + record.Slug + "/record",
                    new GrowthVersion(record.Version),
                    Token
                )
            ).StatusCode
        );
        Assert.Equal(
            HttpStatusCode.UnprocessableEntity,
            (await client.GetAsync(path + "?pageSize=101", Token)).StatusCode
        );
        var malformed = JsonSerializer.SerializeToElement(
            new
            {
                content = new { title = "Missing source members" },
                expectedVersion = record.Version,
            }
        );
        Assert.Equal(
            HttpStatusCode.BadRequest,
            (await client.PutAsJsonAsync(path + "/" + record.Slug, malformed, Token)).StatusCode
        );
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task HistoricalAssessment_RecordedChildMutation_RejectsBothSavePaths(
        bool asynchronous
    )
    {
        var (owner, organization) = await ReadyAsync();
        await using var scope = fixture.Services(owner, organization.Id);
        var service = scope.GetRequiredService<IMyAssessmentHistory>();
        var record = await service.CreateAsync(Token);
        record = await service.SaveAsync(record.Slug, new(Content(), record.Version), Token);
        record = await service.RecordAsync(record.Slug, record.Version, Token);
        var db = scope.GetRequiredService<GrowthDbContext>();
        var child = Assert.Single(db.ChangeTracker.Entries(), x =>
            x.Metadata.ClrType.Name == "HistoricalSkillRow"
            && (string)x.Property("Key").CurrentValue! == "skill"
        );
        child.Property("Narrative").CurrentValue = "Attempted rewrite";
        if (asynchronous)
            await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveChangesAsync(Token));
        else
            Assert.Throws<InvalidOperationException>(() => db.SaveChanges());

        await using var fresh = fixture.Services(owner, organization.Id);
        var retained = await fresh
            .GetRequiredService<IMyAssessmentHistory>()
            .GetAsync(record.Slug, Token);
        Assert.Equal(Content().Skills[0].Narrative, retained.Content.Skills[0].Narrative);
    }

    private static HistoricalAssessmentContent Content() =>
        new(
            "Previous source",
            new(2023, 4, 27),
            "Person in source",
            "Senior",
            "Principal",
            "Project",
            "Source.xlsx",
            "Sheet!A1",
            new string('a', 64),
            "  Exact source\r\nUnknown rubric  ",
            "No verified current equivalence",
            [new("pm", "Source manager", "PM")],
            [
                new(
                    "skill",
                    "Sheet!A4:D4",
                    "Hard",
                    ".NET",
                    "Good",
                    "Strong",
                    "Unknown rubric/version",
                    "  Exact result\r\nUnverified  ",
                    "Previous",
                    "New",
                    "Remaining",
                    ["Basic", "Good", "Strong", "Expert"],
                    [new("pm", "Good", "Attributed source comment")],
                    [new("xp", 1.25m, "Active project use only", "Original claim", "Sheet!D4")]
                ),
                new(
                    "english",
                    "Sheet!A5",
                    "Hard",
                    "English",
                    "Upper intermediate",
                    "Advanced",
                    "No supplied rubric",
                    "",
                    "",
                    "",
                    "",
                    [],
                    [],
                    []
                ),
                new(
                    "missing",
                    "Sheet!A6",
                    "Soft",
                    "Communication",
                    "Good",
                    null,
                    "Unknown",
                    "",
                    "",
                    "",
                    "",
                    [],
                    [],
                    []
                ),
            ],
            [new("conclusion", "pm", "Overall", "  Exact conclusion\r\n", "Sheet!B60")],
            [new("Hard", 0, 99, 0, 0)]
        );

    private async Task<(Guid Owner, OrganizationSummary Organization)> OrganizationAsync()
    {
        var owner = (await fixture.Account("historical-" + Guid.NewGuid())).Id;
        await using var global = fixture.Services(owner, null);
        var organization = await global
            .GetRequiredService<IOrganizationAccess>()
            .CreateAsync("Historical sources", Token);
        await GrantAsync(owner, organization.Id, owner, PersonnelPermissions.Manage);
        await GrantAsync(owner, organization.Id, owner, PersonnelPermissions.LinkAccounts);
        return (owner, organization);
    }

    private async Task<(Guid Owner, OrganizationSummary Organization)> ReadyAsync()
    {
        var result = await OrganizationAsync();
        await PersonAsync(result.Owner, result.Organization.Id, result.Owner);
        await GrantAsync(
            result.Owner,
            result.Organization.Id,
            result.Owner,
            GrowthPermissions.ManageOwnRoadmap
        );
        return result;
    }

    private async Task GrantAsync(Guid owner, Guid organization, Guid user, string permission)
    {
        await using var scope = fixture.Services(owner, organization);
        await scope
            .GetRequiredService<IBusinessPermissions>()
            .ChangeAsync(user, new(permission, true, 0), Token);
    }

    private async Task<PersonDetail> PersonAsync(Guid owner, Guid organization, Guid user)
    {
        await using var scope = fixture.Services(owner, organization);
        var people = scope.GetRequiredService<IPeople>();
        var person = await people.CreateAsync(new("Source owner", null), Token);
        person = await people.ApplyAsync(person.Slug, person.Version, Token);
        return await people.LinkAccountAsync(person.Slug, new(user, person.Version), Token);
    }

    private async Task<Guid> MemberAsync(Guid owner, Guid organization)
    {
        var user = (await fixture.Account("historical-member-" + Guid.NewGuid())).Id;
        var email = $"{Guid.NewGuid():N}@example.test";
        await using var admin = fixture.Services(owner, organization);
        var invite = await admin
            .GetRequiredService<IOrganizationInvitations>()
            .CreateAsync(email, Token);
        await using var recipient = fixture.Services(user, null, email);
        await recipient
            .GetRequiredService<IOrganizationInvitations>()
            .AcceptAsync(invite.Token, Token);
        return user;
    }

    private sealed record Session(string CsrfToken);
}
