using System.Data.Common;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;
using Umbrine.Growth.Contracts;
using Umbrine.Growth.PerformanceReviews.Assistance;
using Umbrine.Growth.Persistence;
using Umbrine.Personnel.Contracts;

namespace Umbrine.IntegrationTests;

public sealed partial class GrowthPerformanceReviewTests
{
    private async Task<ExperienceDetail> ExperienceAsync(Setup s, decimal months = 6)
    {
        await using var employee = fixture.Services(s.Employee, s.Organization);
        var service = employee.GetRequiredService<IPracticalExperience>();
        var draft = await service.CreateAsync(Token);
        return await service.SaveAsync(
            draft.Id,
            new(
                draft.Version,
                new(
                    "Product development",
                    "Internal product",
                    new(2025, 1, 1),
                    new(2025, 6, 30),
                    "Daily during active delivery",
                    "Implemented and operated services",
                    [new(s.Skill, "Do not trust the supplied name", months)],
                    [
                        new(
                            "Work sample",
                            "https://example.test/evidence",
                            "A supplied implementation account"
                        ),
                    ]
                )
            ),
            Token
        );
    }

    private async Task<PerformanceReviewDetail> IncludeExperienceAsync(
        Setup s,
        Guid id,
        Action<IServiceCollection>? configureServices = null
    )
    {
        await using (var self = fixture.Services(s.Employee, s.Organization))
            if (
                !(
                    await self.GetRequiredService<IBusinessPermissions>().ListMineAsync(Token)
                ).Contains(PerformanceReviewPermissions.IncludeSources)
            )
            {
                await using var hr = fixture.Services(s.Hr, s.Organization);
                await hr.GetRequiredService<IBusinessPermissions>()
                    .ChangeAsync(
                        s.Employee,
                        new(PerformanceReviewPermissions.IncludeSources, true, 0),
                        Token
                    );
            }

        await using var employee = fixture.Services(
            s.Employee,
            s.Organization,
            configureServices: configureServices
        );
        var reviews = employee.GetRequiredService<IPerformanceReviews>();
        var review = await reviews.GetAsync(id, Token);
        return await reviews.IncludeSourcesAsync(id, review.Version, Token);
    }

    [Fact]
    public async Task PracticalExperience_OverlapsAndStaleVersions_PreserveOwnedClaimsWithoutConfirmingXp()
    {
        var s = await SetupAsync();
        await using (var hr = fixture.Services(s.Hr, s.Organization))
            await hr.GetRequiredService<IExperiencePolicies>()
                .ApplyAsync(new(0, 6, "Six active months per XP"), Token);
        var first = await ExperienceAsync(s);
        await ExperienceAsync(s, 3);
        Assert.Equal("Ability", Assert.Single(first.Content.Skills).SkillName);
        await using var employee = fixture.Services(s.Employee, s.Organization);
        var service = employee.GetRequiredService<IPracticalExperience>();
        var totals = await service.WorkspaceAsync(null, Token);
        Assert.Equal(6, Assert.Single(totals.Claimed).ActiveMonths);
        Assert.Equal(1, Assert.Single(totals.Claimed).Xp);
        Assert.Empty(totals.Confirmed);
        var changed = await service.SaveAsync(
            first.Id,
            new(first.Version, first.Content with { Title = "Revised account" }),
            Token
        );
        await Assert.ThrowsAsync<GrowthConflictException>(() =>
            service.SaveAsync(first.Id, new(first.Version, first.Content), Token)
        );
        var invalid = changed.Content with { EndsOn = changed.Content.StartsOn };
        Assert.Equal(
            "growth.experience.invalid",
            (
                await Assert.ThrowsAsync<GrowthValidationException>(() =>
                    service.SaveAsync(first.Id, new(changed.Version, invalid), Token)
                )
            ).Code
        );
        await using var assessor = fixture.Services(s.First, s.Organization);
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            assessor.GetRequiredService<IPracticalExperience>().WorkspaceAsync(null, Token)
        );
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            assessor
                .GetRequiredService<IPracticalExperience>()
                .GetAsync(first.Id, s.Person.Slug, Token)
        );
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            assessor
                .GetRequiredService<IExperiencePolicies>()
                .ApplyAsync(new(1, 1, "Not allowed"), Token)
        );
    }

    private sealed class ExperienceReads : DbCommandInterceptor
    {
        private readonly List<(string Sql, string[] Fields)> reads = [];
        private readonly List<(string Sql, RowCountingReader Reader)> counted = [];

        internal IReadOnlyList<(string Sql, string[] Fields)> Reads => reads;

        public override ValueTask<DbDataReader> ReaderExecutedAsync(
            DbCommand command,
            CommandExecutedEventData eventData,
            DbDataReader result,
            CancellationToken cancellationToken = default
        )
        {
            reads.Add(
                (
                    command.CommandText,
                    Enumerable.Range(0, result.FieldCount).Select(result.GetName).ToArray()
                )
            );

            // SaveChanges batches need the provider's own reader; only query reads are counted.
            if (eventData.CommandSource == CommandSource.SaveChanges)
                return ValueTask.FromResult(result);

            var reader = new RowCountingReader(result);
            counted.Add((command.CommandText, reader));
            return ValueTask.FromResult<DbDataReader>(reader);
        }

        /// <summary>Rows returned by each executed query whose SQL mentions <paramref name="table" />, in order.</summary>
        internal int[] RowsFrom(string table) =>
            counted.Where(x => x.Sql.Contains(table)).Select(x => x.Reader.Rows).ToArray();
    }

    [Fact]
    public async Task PracticalExperience_Workspace_ReadsOnlyDatesAndSkillEstimates()
    {
        var s = await SetupAsync();
        await ExperienceAsync(s);
        await using (var employee = fixture.Services(s.Employee, s.Organization))
        {
            var service = employee.GetRequiredService<IPracticalExperience>();
            var archived = await ExperienceAsync(s);
            archived = await service.SaveAsync(
                archived.Id,
                new(
                    archived.Version,
                    archived.Content with
                    {
                        StartsOn = new(2025, 7, 1),
                        EndsOn = new(2025, 12, 31),
                    }
                ),
                Token
            );
            await service.ArchiveAsync(archived.Id, new(archived.Version), Token);

            var incomplete = await ExperienceAsync(s);
            await service.SaveAsync(
                incomplete.Id,
                new(
                    incomplete.Version,
                    incomplete.Content with
                    {
                        StartsOn = new(2024, 1, 1),
                        EndsOn = new(2024, 6, 30),
                        Responsibilities = " \t",
                    }
                ),
                Token
            );
        }

        var reads = new ExperienceReads();
        await using var observed = fixture.Services(
            s.Employee,
            s.Organization,
            configureServices: services =>
                services.AddDbContext<GrowthDbContext>(options => options.AddInterceptors(reads))
        );
        var workspace = await observed
            .GetRequiredService<IPracticalExperience>()
            .WorkspaceAsync(null, Token);

        var claimed = Assert.Single(workspace.Claimed);
        Assert.Equal(s.Skill, claimed.SkillSlug);
        Assert.Equal(6, claimed.ActiveMonths);
        Assert.Contains(reads.Reads, read => read.Sql.Contains("experience_skills"));
        Assert.DoesNotContain(reads.Reads, read => read.Sql.Contains("experience_evidence"));
        string[] text = ["Title", "Context", "Frequency", "Responsibilities", "SuppliedText"];
        Assert.DoesNotContain(reads.Reads, read =>
            read.Sql.Contains("experience_")
            && (
                read.Fields.Intersect(text).Any()
                || text.Any(column => read.Sql.Contains($"\"{column}\""))
            )
        );
    }

    private async Task<string> SkillAsync(Setup s, string name)
    {
        await using var hr = fixture.Services(s.Hr, s.Organization);
        var skills = hr.GetRequiredService<ISkills>();
        var skill = await skills.CreateAsync(Token);
        skill = await skills.SaveDraftAsync(
            skill.Slug,
            new(
                new(
                    name,
                    "Single-level ability",
                    [
                        new(
                            "basic",
                            "Demonstrated",
                            "",
                            [new("practice", "Demonstrate this ability", null)]
                        ),
                    ]
                ),
                skill.Version
            ),
            Token
        );
        await skills.PublishAsync(skill.Slug, skill.Version, Token);
        return skill.Slug;
    }

    private static Action<IServiceCollection> Observe(ExperienceReads reads) =>
        services =>
            services.AddDbContext<GrowthDbContext>(options => options.AddInterceptors(reads));

    [Fact]
    public async Task PracticalExperience_SupersededConfirmations_ReadsOnlyLatestPerSkill()
    {
        var s = await SetupAsync();
        const string other = "other-confirmed-skill";
        var reviews = new Guid[4];
        await using (var hr = fixture.Services(s.Hr, s.Organization))
        {
            var service = hr.GetRequiredService<IPerformanceReviews>();
            for (var i = 0; i < reviews.Length; i++)
                reviews[i] = (await service.CreateAsync(new(s.Person.Slug), Token)).Id;

            // Each skill has superseded confirmations carrying full source snapshots and evidence; the second
            // skill's latest two share a confirmation time, so the greater review ID decides.
            (Guid Review, string Skill, int Day, decimal Months)[] confirmations =
            [
                (reviews[0], s.Skill, 1, 1),
                (reviews[1], s.Skill, 2, 2),
                (reviews[2], s.Skill, 3, 3),
                (reviews[3], s.Skill, 4, 4),
                (reviews[0], other, 5, 5),
                (reviews[1], other, 6, 6),
                (reviews[2], other, 6, 7),
            ];
            var db = hr.GetRequiredService<GrowthDbContext>();
            foreach (var (review, skill, day, months) in confirmations)
            {
                var confirmedAt = new DateTimeOffset(2026, 1, day, 0, 0, 0, TimeSpan.Zero);
                var record = new ExperienceSnapshot(
                    Guid.NewGuid(),
                    1,
                    new(
                        "Confirmed work",
                        "Internal product",
                        new(2025, 1, 1),
                        new(2025, 6, 30),
                        "Daily",
                        "Implemented services",
                        [new(skill, "Ability", months)],
                        [new("Work sample", null, $"Evidence confirmed on day {day}")]
                    )
                );
                var content = JsonSerializer.Serialize(
                    new ConfirmedExperience(
                        review,
                        skill,
                        "Ability",
                        confirmedAt,
                        new(1, 1, "Rate"),
                        months,
                        months,
                        [record]
                    )
                );
                await db.Database.ExecuteSqlInterpolatedAsync(
                    $"INSERT INTO growth.confirmed_experience (\"OrganizationId\", \"ReviewId\", \"PersonId\", \"SkillSlug\", \"ConfirmedAt\", \"Content\") VALUES ({s.Organization}, {review}, {s.Person.Id}, {skill}, {confirmedAt}, CAST({content} AS jsonb))",
                    Token
                );
            }
        }

        // PostgreSQL orders uuids by their canonical text.
        var (tied, tiedMonths) =
            string.CompareOrdinal(reviews[1].ToString("D"), reviews[2].ToString("D")) > 0
                ? (reviews[1], 6m)
                : (reviews[2], 7m);
        var reads = new ExperienceReads();
        await using var observed = fixture.Services(
            s.Employee,
            s.Organization,
            configureServices: Observe(reads)
        );
        var workspace = await observed
            .GetRequiredService<IPracticalExperience>()
            .WorkspaceAsync(null, Token);

        Assert.Collection(
            workspace.Confirmed,
            latest =>
            {
                Assert.Equal(other, latest.SkillSlug);
                Assert.Equal(tied, latest.ReviewId);
                Assert.Equal(tiedMonths, latest.ActiveMonths);
            },
            latest =>
            {
                Assert.Equal(s.Skill, latest.SkillSlug);
                Assert.Equal(reviews[3], latest.ReviewId);
                Assert.Equal(4, latest.ActiveMonths);
            }
        );
        Assert.Equal([2], reads.RowsFrom("confirmed_experience"));

        // Positive control: the same interceptor counts every stored confirmation when all are read.
        var stored = await observed
            .GetRequiredService<GrowthDbContext>()
            .Database.SqlQuery<Guid>(
                $"SELECT \"ReviewId\" AS \"Value\" FROM growth.confirmed_experience WHERE \"PersonId\" = {s.Person.Id}"
            )
            .ToArrayAsync(Token);
        Assert.Equal(7, stored.Length);
        Assert.Equal([2, 7], reads.RowsFrom("confirmed_experience"));

        // Review source inclusion reads only the latest confirmation of the review's own skill.
        var started = await StartAsync(s);
        var included = new ExperienceReads();
        var detail = await IncludeExperienceAsync(s, started.Id, Observe(included));

        var source = Assert.Single(detail.Sources, x => x.Kind == "confirmed-experience");
        Assert.Equal(s.Skill, source.SkillSlug);
        Assert.Equal(reviews[3].ToString("D"), source.ScopeKey);
        Assert.Equal([1], included.RowsFrom("confirmed_experience"));
    }

    [Fact]
    public async Task PerformanceReview_IncludeSources_ReadsOnlyEntriesInReviewSkillScope()
    {
        var s = await SetupAsync();
        var other = await SkillAsync(s, "Unrelated ability");
        var scoped = await ExperienceAsync(s);
        var mixed = await ExperienceAsync(s);
        await using (var employee = fixture.Services(s.Employee, s.Organization))
        {
            var service = employee.GetRequiredService<IPracticalExperience>();
            mixed = await service.SaveAsync(
                mixed.Id,
                new(
                    mixed.Version,
                    mixed.Content with
                    {
                        Title = "Mixed work",
                        Skills = [new(s.Skill, "Ability", 6), new(other, "Unrelated ability", 2)],
                    }
                ),
                Token
            );
            for (var i = 0; i < 3; i++)
            {
                var unrelated = await service.CreateAsync(Token);
                await service.SaveAsync(
                    unrelated.Id,
                    new(
                        unrelated.Version,
                        scoped.Content with
                        {
                            Title = $"Unrelated work {i}",
                            Skills = [new(other, "Unrelated ability", 3)],
                            Evidence =
                            [
                                new("First", null, "Unrelated evidence"),
                                new("Second", null, "More unrelated evidence"),
                            ],
                        }
                    ),
                    Token
                );
            }
        }

        var review = await StartAsync(s);
        var reads = new ExperienceReads();
        review = await IncludeExperienceAsync(s, review.Id, Observe(reads));

        var sources = review.Sources.Where(x => x.Kind == "experience").ToArray();
        Assert.All(sources, x => Assert.Equal(s.Skill, x.SkillSlug));
        Assert.Equal(
            new[] { scoped.Id, mixed.Id }.Order(),
            sources.SelectMany(x => x.Experience!.Records).Select(x => x.EntryId).Order()
        );
        var fromMixed = Assert.Single(sources, x => x.ScopeKey == mixed.Id.ToString("D"));
        var snapshot = Assert.Single(fromMixed.Experience!.Records);
        Assert.Equal(s.Skill, Assert.Single(snapshot.Content.Skills).SkillSlug);
        Assert.Equal(
            "A supplied implementation account",
            snapshot.Content.Evidence[0].SuppliedText
        );

        // Split entry, skill and evidence reads cover the two in-scope entries only: two entries, their three
        // skill estimates and two evidence items. Out-of-scope entries and their evidence are never read.
        Assert.Equal([2, 2, 3], reads.RowsFrom("experience_entries").Order());
        Assert.Equal([2], reads.RowsFrom("experience_evidence"));

        // Recorded-work availability reads only the in-scope skill keys.
        var keys = new ExperienceReads();
        await using (
            var observed = fixture.Services(
                s.Employee,
                s.Organization,
                configureServices: Observe(keys)
            )
        )
            Assert.False(
                (
                    await observed
                        .GetRequiredService<IPerformanceReviews>()
                        .RecordedWorkAsync(review.Id, Token)
                ).NewExperienceAvailable
            );
        Assert.Equal([2], keys.RowsFrom("experience_skills"));

        // Positive control: listing every entry reads all evidence through the same interceptor.
        var control = new ExperienceReads();
        await using (
            var observed = fixture.Services(
                s.Employee,
                s.Organization,
                configureServices: Observe(control)
            )
        )
            Assert.Equal(
                5,
                (
                    await observed
                        .GetRequiredService<IPracticalExperience>()
                        .ListAsync(null, new(0, 50), null, false, Token)
                )
                    .Items
                    .Count
            );
        Assert.Equal([8], control.RowsFrom("experience_evidence"));
    }

    [Fact]
    public async Task PracticalExperience_OrderedEvidenceChanges_RetainsValuesAcrossFreshReads()
    {
        var s = await SetupAsync();
        var first = await ExperienceAsync(s);
        await using (var employee = fixture.Services(s.Employee, s.Organization))
        {
            var service = employee.GetRequiredService<IPracticalExperience>();
            var current = await service.GetAsync(first.Id, null, Token);
            var changed = await service.SaveAsync(
                first.Id,
                new(
                    current.Version,
                    current.Content with
                    {
                        Evidence =
                        [
                            new("Second", null, "Keep text"),
                            new("First", "https://example.test/first", ""),
                        ],
                    }
                ),
                Token
            );
            await service.SaveAsync(
                first.Id,
                new(
                    changed.Version,
                    changed.Content with
                    {
                        Evidence = changed.Content.Evidence.Reverse().ToArray(),
                    }
                ),
                Token
            );
        }

        await using var reader = fixture.Services(s.Employee, s.Organization);
        var reloaded = await reader
            .GetRequiredService<IPracticalExperience>()
            .GetAsync(first.Id, null, Token);
        Assert.Collection(
            reloaded.Content.Evidence,
            first => Assert.Equal("First", first.Label),
            second => Assert.Equal("Second", second.Label)
        );
        Assert.Equal("https://example.test/first", reloaded.Content.Evidence[0].Url);
        Assert.Null(reloaded.Content.Evidence[1].Url);
        Assert.Equal("Keep text", reloaded.Content.Evidence[1].SuppliedText);
        Assert.Equal(first.Content.StartsOn, reloaded.Content.StartsOn);
        Assert.Equal(first.Content.EndsOn, reloaded.Content.EndsOn);
        Assert.Equal(6, Assert.Single(reloaded.Content.Skills).ActiveMonths);
    }

    [Fact]
    public async Task PracticalExperience_PersonWideReadershipAndTenantBoundary_RechecksAssignmentsAndCsrf()
    {
        var s = await SetupAsync();
        var entry = await ExperienceAsync(s);
        var foreign = await SetupAsync();
        await using (var other = fixture.Services(foreign.Employee, foreign.Organization))
            await Assert.ThrowsAsync<GrowthNotFoundException>(() =>
                other.GetRequiredService<IPracticalExperience>().GetAsync(entry.Id, null, Token)
            );
        await using var hr = fixture.Services(s.Hr, s.Organization);
        var grants = hr.GetRequiredService<IBusinessPermissions>();
        await grants.ChangeAsync(s.Hr, new(GrowthPermissions.CoordinateMentoring, true, 0), Token);
        await grants.ChangeAsync(
            s.First,
            new(GrowthPermissions.ViewAssignedRoadmaps, true, 0),
            Token
        );
        var people = hr.GetRequiredService<IPeople>();
        var mentor = await people.CreateAsync(new("Mentor", null), Token);
        mentor = await people.ApplyAsync(mentor.Slug, mentor.Version, Token);
        await people.LinkAccountAsync(mentor.Slug, new(s.First, mentor.Version), Token);
        await using (var reader = fixture.Services(s.First, s.Organization))
            await Assert.ThrowsAsync<GrowthNotFoundException>(() =>
                reader
                    .GetRequiredService<IPracticalExperience>()
                    .GetAsync(entry.Id, s.Person.Slug, Token)
            );
        var assignments = hr.GetRequiredService<IMentoringAssignments>();
        var assigned = await assignments.ChangeAsync(
            s.Person.Slug,
            new(s.First, RoadmapParticipantKind.Mentor, true, 0),
            Token
        );
        await using (var reader = fixture.Services(s.First, s.Organization))
        {
            var service = reader.GetRequiredService<IPracticalExperience>();
            Assert.Equal(entry.Id, (await service.GetAsync(entry.Id, s.Person.Slug, Token)).Id);
            Assert.Single((await service.WorkspaceAsync(s.Person.Slug, Token)).Claimed);
            await Assert.ThrowsAsync<AccessDeniedException>(() =>
                service.SaveAsync(entry.Id, new(entry.Version, entry.Content), Token)
            );
        }

        await assignments.ChangeAsync(
            s.Person.Slug,
            new(s.First, RoadmapParticipantKind.Mentor, false, assigned.Version),
            Token
        );
        await using (var revoked = fixture.Services(s.First, s.Organization))
            await Assert.ThrowsAsync<GrowthNotFoundException>(() =>
                revoked
                    .GetRequiredService<IPracticalExperience>()
                    .GetAsync(entry.Id, s.Person.Slug, Token)
            );
        using var client = fixture.Client(s.HrSubject);
        var settings = await client.GetFromJsonAsync<ExperiencePolicySettings>(
            $"/api/organizations/{s.OrganizationSlug}/growth/experience-policy",
            Token
        );
        Assert.NotNull(settings);
        Assert.Null(settings.Policy);
        using var response = await client.PutAsJsonAsync(
            $"/api/organizations/{s.OrganizationSlug}/growth/experience-policy",
            new ApplyExperiencePolicy(0, 6, "Missing CSRF"),
            Token
        );
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task ExperiencePolicy_ConcurrentAndInvalidChanges_RetainsAppliedRevision()
    {
        var s = await SetupAsync();
        await using var scope = fixture.Services(s.Hr, s.Organization);
        var service = scope.GetRequiredService<IExperiencePolicies>();
        var first = await service.ApplyAsync(new(0, 6, "Original"), Token);
        await Assert.ThrowsAsync<GrowthConflictException>(() =>
            service.ApplyAsync(new(0, 3, "Stale"), Token)
        );
        await Assert.ThrowsAsync<GrowthValidationException>(() =>
            service.ApplyAsync(new(1, 0, "Invalid"), Token)
        );
        Assert.Equal(first, await service.GetAsync(Token));
    }

    [Fact]
    public async Task PerformanceReview_ExperienceApproval_PinsSourcesAndPolicyUntilExplicitLaterConfirmation()
    {
        var s = await SetupAsync();
        await using (var hr = fixture.Services(s.Hr, s.Organization))
            await hr.GetRequiredService<IExperiencePolicies>()
                .ApplyAsync(new(0, 6, "Original rate"), Token);
        var entry = await ExperienceAsync(s);
        await ExperienceAsync(s, 3);
        var review = await StartAsync(s);
        review = await IncludeExperienceAsync(s, review.Id);
        Assert.Equal(2, review.Sources.Count(x => x.Kind == "experience"));
        await using (var employee = fixture.Services(s.Employee, s.Organization))
            await employee
                .GetRequiredService<IPracticalExperience>()
                .SaveAsync(
                    entry.Id,
                    new(
                        entry.Version,
                        entry.Content with
                        {
                            Skills = [new(s.Skill, "Ability", 3)],
                        }
                    ),
                    Token
                );
        await using (var hr = fixture.Services(s.Hr, s.Organization))
            await hr.GetRequiredService<IExperiencePolicies>()
                .ApplyAsync(new(1, 3, "New rate"), Token);
        Assert.Equal(
            6,
            Assert
                .Single(
                    review
                        .Sources.Where(x => x.Kind == "experience")
                        .SelectMany(x => x.Experience!.Records),
                    x => x.EntryId == entry.Id
                )
                .Content.Skills[0]
                .ActiveMonths
        );
        await AssessAsync(s, review.Id, Content(s, "Reviewed the supporting work"));
        var result = Content(s, "Consolidated work, distinct from level confirmation");
        result = result with
        {
            Skills = result
                .Skills.Select(x =>
                    x with
                    {
                        ExperienceConfirmation = new(
                            review
                                .Sources.Where(source => source.Experience != null)
                                .Select(source => source.Id)
                                .ToArray()
                        ),
                    }
                )
                .ToArray(),
        };
        review = await CloseAsync(s, review.Id, result);
        Assert.Equal(1, Assert.Single(review.ExperienceResults!).Xp);
        await using (var employee = fixture.Services(s.Employee, s.Organization))
        {
            var service = employee.GetRequiredService<IPracticalExperience>();
            var confirmed = Assert.Single((await service.WorkspaceAsync(null, Token)).Confirmed);
            Assert.Equal(1, confirmed.Xp);
            Assert.Equal(1, confirmed.Policy.Revision);
            var options = await employee
                .GetRequiredService<IMyAssessorCapabilities>()
                .EvidenceOptionsAsync(new(), null, Token);
            var experienceEvidence = Assert.Single(options.Items, choice =>
                choice.Summary.Kind == AssessorEvidenceKind.ConfirmedExperience
            );
            Assert.Equal(confirmed.ReviewId, experienceEvidence.ReviewId);
            Assert.Equal(confirmed.SkillSlug, experienceEvidence.Summary.SkillSlug);
            var latest = await service.GetAsync(entry.Id, null, Token);
            await service.ArchiveAsync(entry.Id, new(latest.Version), Token);
            var retained = Assert.Single((await service.WorkspaceAsync(null, Token)).Confirmed);
            Assert.Equal(confirmed.ReviewId, retained.ReviewId);
            Assert.Equal(confirmed.Xp, retained.Xp);
        }

        var next = await StartAsync(s);
        Assert.Equal(2, next.ExperiencePolicy!.Revision);
        Assert.Contains(next.Sources, x => x.Kind == "confirmed-experience");
        await AssessAsync(s, next.Id, Content(s, "Later review retains existing XP"));
        await CloseAsync(s, next.Id, Content(s, "Do not recalculate the previous confirmation"));
        await using var self = fixture.Services(s.Employee, s.Organization);
        Assert.Equal(
            review.Id,
            Assert
                .Single(
                    (
                        await self.GetRequiredService<IPracticalExperience>()
                            .WorkspaceAsync(null, Token)
                    ).Confirmed
                )
                .ReviewId
        );
        Assert.Empty(
            await self.GetRequiredService<IConfirmedSkillLevels>().ListAsync(s.Person.Id, Token)
        );
    }

    [Fact]
    public async Task PerformanceReview_RequiredXp_RejectsLevelConfirmationUntilEnoughNonoverlappingExperienceIsConfirmed()
    {
        var s = await SetupAsync(requiredXp: 1);
        await using (var hr = fixture.Services(s.Hr, s.Organization))
            await hr.GetRequiredService<IExperiencePolicies>().ApplyAsync(new(0, 6, "Rate"), Token);
        await ExperienceAsync(s, 3);
        var review = await StartAsync(s);
        review = await IncludeExperienceAsync(s, review.Id);
        await AssessAsync(s, review.Id, Content(s, "Full practical point assessed"));
        await using (var hr = fixture.Services(s.Hr, s.Organization))
        {
            var service = hr.GetRequiredService<IPerformanceReviews>();
            review = await service.GetAsync(review.Id, Token);
            var content = Content(
                s,
                "Proposed level with insufficient XP",
                ReviewLevelDecision.Confirm
            );
            content = content with
            {
                Skills = content
                    .Skills.Select(x =>
                        x with
                        {
                            ExperienceConfirmation = new(
                                review
                                    .Sources.Where(source => source.Experience != null)
                                    .Select(source => source.Id)
                                    .ToArray()
                            ),
                        }
                    )
                    .ToArray(),
            };
            review = await service.SaveConsolidationAsync(
                review.Id,
                new(review.Version, review.Consolidation!.Version, content),
                Token
            );
            var error = await Assert.ThrowsAsync<GrowthValidationException>(() =>
                service.SubmitConsolidationAsync(
                    review.Id,
                    new(review.Version, review.Consolidation!.Version),
                    Token
                )
            );
            Assert.Equal("growth.experience.threshold-unmet", error.Code);
        }

        var additional = await ExperienceAsync(s, 3);
        await using (var employee = fixture.Services(s.Employee, s.Organization))
            await employee
                .GetRequiredService<IPracticalExperience>()
                .SaveAsync(
                    additional.Id,
                    new(
                        additional.Version,
                        additional.Content with
                        {
                            StartsOn = new(2025, 7, 1),
                            EndsOn = new(2025, 9, 30),
                        }
                    ),
                    Token
                );
        review = await IncludeExperienceAsync(s, review.Id);
        var final = Content(s, "Confirmed sufficient active use", ReviewLevelDecision.Confirm);
        final = final with
        {
            Skills = final
                .Skills.Select(x =>
                    x with
                    {
                        ExperienceConfirmation = new(
                            review
                                .Sources.Where(source => source.Experience != null)
                                .Select(source => source.Id)
                                .ToArray()
                        ),
                    }
                )
                .ToArray(),
        };
        review = await CloseAsync(s, review.Id, final);
        Assert.Equal(1, Assert.Single(review.ExperienceResults!).Xp);
        Assert.Equal("basic", (await StandingAsync(s)).LevelKey);
    }

    [Fact]
    public async Task Unit_LevelWithLowerLevelExceptions_ConfirmsWithoutExcludedPointsOrXp()
    {
        var s = await SetupAsync(requiredXp: 1);
        await using (var hr = fixture.Services(s.Hr, s.Organization))
        {
            var skills = hr.GetRequiredService<ISkills>();
            var skill = await skills.GetAsync(s.Skill, Token);
            skill = await skills.ReviseAsync(skill.Slug, skill.Version, Token);
            skill = await skills.SaveDraftAsync(
                skill.Slug,
                new(
                    skill.Draft!.Content with
                    {
                        Levels =
                        [
                            skill.Draft.Content.Levels[0],
                            new(
                                "advanced",
                                "Advanced",
                                "Demonstrate the advanced exercise",
                                [new("advanced-practice", "Complete the advanced exercise", null)],
                                IncludesLowerLevels: true,
                                LowerLevelExceptions: "Assess basic expectations separately"
                            ),
                        ],
                    },
                    skill.Version
                ),
                Token
            );
            await skills.PublishAsync(skill.Slug, skill.Version, Token);
        }

        var review = await StartAsync(s, revision: 2, levelKey: "advanced");
        var contribution = new ReviewContributionContent(
            [
                new(
                    s.Skill,
                    ReviewFindingOutcome.Demonstrated,
                    "advanced",
                    "Observed the complete advanced exercise",
                    ["advanced-practice"],
                    "",
                    ReviewLevelDecision.Retain
                ),
            ],
            "Advanced expectations demonstrated"
        );
        await AssessAsync(s, review.Id, contribution);
        review = await CloseAsync(
            s,
            review.Id,
            contribution with
            {
                Skills =
                [
                    contribution.Skills[0] with
                    {
                        LevelDecision = ReviewLevelDecision.Confirm,
                    },
                ],
            }
        );

        Assert.Equal(PerformanceReviewState.Closed, review.State);
        Assert.Equal("advanced", (await StandingAsync(s)).LevelKey);
        Assert.Empty(review.ExperienceResults!);
    }

    [Fact]
    public async Task PerformanceReview_ExperienceSources_CannotBeForgedOrConfirmedByContributors()
    {
        var s = await SetupAsync();
        await using (var hr = fixture.Services(s.Hr, s.Organization))
            await hr.GetRequiredService<IExperiencePolicies>().ApplyAsync(new(0, 6, "Rate"), Token);
        await ExperienceAsync(s);
        var review = await StartAsync(s);
        review = await IncludeExperienceAsync(s, review.Id);
        var content = Content(s, "Claimed work");
        content = content with
        {
            Skills = content
                .Skills.Select(x =>
                    x with
                    {
                        ExperienceConfirmation = new([
                            review.Sources.Single(x => x.Kind == "experience").Id,
                        ]),
                    }
                )
                .ToArray(),
        };
        var first = review.Participants.Single(x => x.Person.UserId == s.First);
        await Assert.ThrowsAsync<GrowthValidationException>(() =>
            SaveAsync(s, s.First, review.Id, first.Id, content)
        );
        await AssessAsync(s, review.Id, Content(s, "Independent assessment"));
        await using var hrScope = fixture.Services(s.Hr, s.Organization);
        var service = hrScope.GetRequiredService<IPerformanceReviews>();
        review = await service.GetAsync(review.Id, Token);
        var input = new ReviewDraftInput(
            ReviewAssistanceKind.Consolidation,
            null,
            "Draft",
            review,
            [],
            []
        );
        ReviewDraftAgent.Validate(new(null, Content(s, "A valid narrative draft"), []), input);
        Assert.Throws<InvalidOperationException>(() =>
            ReviewDraftAgent.Validate(new(null, content, []), input)
        );
        var forged = content with
        {
            Skills = content
                .Skills.Select(x => x with { ExperienceConfirmation = new([Guid.NewGuid()]) })
                .ToArray(),
        };
        await Assert.ThrowsAsync<GrowthValidationException>(() =>
            service.SaveConsolidationAsync(
                review.Id,
                new(review.Version, review.Consolidation!.Version, forged),
                Token
            )
        );
        var current = await service.GetAsync(review.Id, Token);
        Assert.Equal(review.Consolidation!.Version, current.Consolidation!.Version);
        Assert.Empty(current.Consolidation.Content.Skills);
    }
}
