using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualBasic.FileIO;
using Npgsql;
using Umbrine.Access.Contracts;
using Umbrine.Contracts;
using Umbrine.Personnel.Contracts;

namespace Umbrine.IntegrationTests;

[Collection("Foundation")]
public sealed class PeopleExportTests(FoundationFixture fixture)
{
    private const string ImportHeader = "person_source_key_v1,display_name,contact_email\n";
    private static readonly string[] Header =
    [
        "person_id",
        "person_source_key",
        "display_name",
        "contact_email",
    ];

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task PeopleExport_MixedProfiles_HoldsExactlyTheRecordedValuesOfTheOrganization()
    {
        var (owner, organization) = await OrganizationAsync();
        await using var scope = fixture.Services(owner, organization.Id);
        var people = scope.GetRequiredService<IPeople>();
        await ImportAsync(owner, organization.Id, "hr-1,\"Chen, Riley\",riley@example.test\n");
        var imported = Assert.Single(await people.ListAsync(Token));
        var formula = await RecordedAsync(people, new("=1+1", null));
        var edited = await RecordedAsync(people, new("Morgan Vale", "morgan@example.test"));
        await people.SaveDraftAsync(
            edited.Slug,
            new(new("Unapplied name", "unapplied@example.test"), edited.Version),
            Token
        );
        await people.CreateAsync(new("Never applied", "draft@example.test"), Token);

        var (otherOwner, other) = await OrganizationAsync();
        await using var otherScope = fixture.Services(otherOwner, other.Id);
        await RecordedAsync(
            otherScope.GetRequiredService<IPeople>(),
            new("Other organization", "other@example.test")
        );

        var file = await ExportAsync(owner, organization.Id);

        Assert.Matches(@"^umbrine-people-\d{4}-\d{2}-\d{2}\.csv$", file.Name);
        var rows = Read(file.Content);
        Assert.Equal(Header, rows[0]);
        string[][] expected =
        [
            [imported.Id.ToString("D"), "hr-1", "Chen, Riley", "riley@example.test"],
            [formula.Id.ToString("D"), "", "'=1+1", ""],
            [edited.Id.ToString("D"), "", "Morgan Vale", "morgan@example.test"],
        ];
        Assert.Equal(expected.OrderBy(row => row[0]), rows.Skip(1).OrderBy(row => row[0]));
    }

    [Fact]
    public async Task PeopleExport_NoRecordedPeople_HoldsOnlyTheHeaderAndIsRecorded()
    {
        var (owner, organization) = await OrganizationAsync();
        await using var scope = fixture.Services(owner, organization.Id);
        await scope.GetRequiredService<IPeople>().CreateAsync(new("Never applied", null), Token);

        var file = await ExportAsync(owner, organization.Id);

        Assert.Equal(Header, Assert.Single(Read(file.Content)));
        var entry = Assert.Single(await EventsAsync(organization.Id));
        Assert.Equal(0, entry.Details.GetProperty("RowCount").GetInt32());
    }

    [Fact]
    public async Task PeopleExport_EachSuccess_RecordsOneEventWithoutPersonalDataOutsidePersonHistory()
    {
        var (owner, organization) = await OrganizationAsync();
        await using var scope = fixture.Services(owner, organization.Id);
        var people = scope.GetRequiredService<IPeople>();
        var person = await RecordedAsync(people, new("Riley Chen", "riley@example.test"));
        var before = await people.HistoryAsync(person.Slug, Token);
        var started = DateTimeOffset.UtcNow.AddMinutes(-1);

        await ExportAsync(owner, organization.Id);
        await ExportAsync(owner, organization.Id);

        var events = await EventsAsync(organization.Id);
        Assert.Equal(2, events.Count);
        Assert.Equal(2, events.Select(entry => entry.SubjectKey).Distinct().Count());
        foreach (var entry in events)
        {
            Assert.Equal(owner.ToString("D"), entry.ActorKey);
            Assert.InRange(entry.OccurredAt, started, DateTimeOffset.UtcNow.AddMinutes(1));
            Assert.NotEqual(person.Id.ToString("D"), entry.SubjectKey);
            Assert.Equal(
                """{"Dataset":"people","DatasetVersion":1,"Parameters":{},"RowCount":1}""",
                JsonSerializer.Serialize(
                    entry
                        .Details.EnumerateObject()
                        .OrderBy(property => property.Name, StringComparer.Ordinal)
                        .ToDictionary(property => property.Name, property => property.Value)
                )
            );
            Assert.DoesNotContain("Riley", entry.Row, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("example.test", entry.Row, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain(person.Id.ToString("D"), entry.Row, StringComparison.Ordinal);
        }

        var after = await people.HistoryAsync(person.Slug, Token);
        Assert.Equal(before.Select(entry => entry.Id), after.Select(entry => entry.Id));
    }

    [Fact]
    public async Task PeopleExport_CallerWithoutManagePeople_IsRefusedAndNotRecorded()
    {
        var (owner, organization) = await OrganizationAsync();
        await using var scope = fixture.Services(owner, organization.Id);
        await RecordedAsync(scope.GetRequiredService<IPeople>(), new("Riley Chen", null));
        var member = await MemberAsync(owner, organization.Id);

        await AssertRefusedAsync(member);

        var permissions = scope.GetRequiredService<IBusinessPermissions>();
        await permissions.ChangeAsync(member, new(PersonnelPermissions.View, true, 0), Token);
        await using (var viewer = fixture.Services(member, organization.Id))
            Assert.Single(await viewer.GetRequiredService<IPeople>().ListAsync(Token));

        await AssertRefusedAsync(member);

        await permissions.ChangeAsync(member, new(PersonnelPermissions.Manage, true, 0), Token);
        await ExportAsync(member, organization.Id);
        Assert.Single(await EventsAsync(organization.Id));

        var access = scope.GetRequiredService<IOrganizationAccess>();
        var membership = Assert.Single(await access.ListMembersAsync(Token), item =>
            item.UserId == member
        );
        await access.SuspendMembershipAsync(member, membership.Version, Token);
        await AssertRefusedAsync(member);

        var (outsider, _) = await OrganizationAsync();
        await AssertRefusedAsync(outsider);
        Assert.Single(await EventsAsync(organization.Id));

        Task AssertRefusedAsync(Guid user) =>
            Assert.ThrowsAsync<AccessDeniedException>(() => ExportAsync(user, organization.Id));
    }

    [Fact]
    public async Task PeopleExport_HttpCallerOutsideTheOrganization_IsForbiddenAndNotRecorded()
    {
        var (owner, organization) = await OrganizationAsync();
        await using var scope = fixture.Services(owner, organization.Id);
        await RecordedAsync(scope.GetRequiredService<IPeople>(), new("Riley Chen", null));

        var memberSubject = Guid.NewGuid().ToString();
        var member = await MemberAsync(owner, organization.Id, memberSubject);
        await scope
            .GetRequiredService<IBusinessPermissions>()
            .ChangeAsync(member, new(PersonnelPermissions.Manage, true, 0), Token);
        using var memberClient = await SignedInClientAsync(memberSubject);
        using (var allowed = await memberClient.PostAsync(ExportPath(organization), null, Token))
            Assert.Equal(HttpStatusCode.OK, allowed.StatusCode);

        var access = scope.GetRequiredService<IOrganizationAccess>();
        var membership = Assert.Single(await access.ListMembersAsync(Token), item =>
            item.UserId == member
        );
        await access.SuspendMembershipAsync(member, membership.Version, Token);
        await AssertForbiddenAsync(memberClient);

        var outsiderSubject = Guid.NewGuid().ToString();
        await OrganizationAsync(outsiderSubject);
        using var outsiderClient = await SignedInClientAsync(outsiderSubject);
        await AssertForbiddenAsync(outsiderClient);

        Assert.Single(await EventsAsync(organization.Id));

        async Task AssertForbiddenAsync(HttpClient client)
        {
            using var response = await client.PostAsync(ExportPath(organization), null, Token);
            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
            await AssertNoFileAsync(response);
        }
    }

    [Theory]
    [InlineData("CREATE TRIGGER reject_export BEFORE INSERT ON personnel.history")]
    [InlineData(
        "CREATE CONSTRAINT TRIGGER reject_export AFTER INSERT ON personnel.history DEFERRABLE INITIALLY DEFERRED"
    )]
    public async Task PeopleExport_EventCannotBeSavedOrCommitted_ReturnsNoFile(string trigger)
    {
        var subject = Guid.NewGuid().ToString();
        var (owner, organization) = await OrganizationAsync(subject);
        await using var scope = fixture.Services(owner, organization.Id);
        await RecordedAsync(scope.GetRequiredService<IPeople>(), new("Riley Chen", null));
        using var client = await SignedInClientAsync(subject);
        await using var connection = new NpgsqlConnection(fixture.SetupConnectionString);
        await connection.OpenAsync(Token);
        await using var install = new NpgsqlCommand(
            $"""
            CREATE FUNCTION personnel.reject_export() RETURNS trigger LANGUAGE plpgsql AS $$
            BEGIN RAISE EXCEPTION 'test export history failure'; END; $$;
            {trigger} FOR EACH ROW EXECUTE FUNCTION personnel.reject_export();
            """,
            connection
        );
        await install.ExecuteNonQueryAsync(Token);
        try
        {
            var error = await Record.ExceptionAsync(() => ExportAsync(owner, organization.Id));
            var cause = Assert.IsType<PostgresException>(error?.GetBaseException());
            Assert.Equal("test export history failure", cause.MessageText);

            using var response = await client.PostAsync(ExportPath(organization), null, Token);
            Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
            await AssertNoFileAsync(response);
        }
        finally
        {
            await using var remove = new NpgsqlCommand(
                "DROP TRIGGER reject_export ON personnel.history; DROP FUNCTION personnel.reject_export();",
                connection
            );
            await remove.ExecuteNonQueryAsync(CancellationToken.None);
        }

        Assert.Empty(await EventsAsync(organization.Id));
    }

    [Fact]
    public async Task PeopleExport_RowLimit_ExportsTheLastAllowedRowAndRefusesOneMore()
    {
        var subject = Guid.NewGuid().ToString();
        var (owner, organization) = await OrganizationAsync(subject);
        await AddRecordedPeopleAsync(organization.Id, CsvExport.MaxRows);

        var file = await ExportAsync(owner, organization.Id);

        Assert.Equal(CsvExport.MaxRows + 1, Read(file.Content).Count);
        var entry = Assert.Single(await EventsAsync(organization.Id));
        Assert.Equal(CsvExport.MaxRows, entry.Details.GetProperty("RowCount").GetInt32());

        await AddRecordedPeopleAsync(organization.Id, 1);
        using var client = await SignedInClientAsync(subject);
        using var response = await client.PostAsync(ExportPath(organization), null, Token);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        var problem = (await response.Content.ReadFromJsonAsync<ProblemDetails>(Token))!;
        Assert.Equal("urn:umbrine:problem:export.too-many-rows", problem.Type);
        Assert.Single(await EventsAsync(organization.Id));
    }

    [Fact]
    public async Task PeopleExport_ExportedFile_IsRefusedByThePeopleImport()
    {
        var (owner, organization) = await OrganizationAsync();
        await ImportAsync(owner, organization.Id, "hr-1,Riley Chen,riley@example.test\n");
        var file = await ExportAsync(owner, organization.Id);

        await using var scope = fixture.Services(owner, organization.Id);
        var preview = await scope
            .GetRequiredService<IPersonnelBaselineImport>()
            .PreviewAsync(new(Encoding.UTF8.GetString(file.Content)), Token);

        Assert.Null(preview.Revision);
        Assert.Equal("import.header-invalid", Assert.Single(preview.Rows).Error);
    }

    [Fact]
    public async Task PeopleExport_Http_RequiresCsrfAndReturnsAnUncachedAttachment()
    {
        var subject = Guid.NewGuid().ToString();
        var (owner, organization) = await OrganizationAsync(subject);
        await using var scope = fixture.Services(owner, organization.Id);
        await RecordedAsync(scope.GetRequiredService<IPeople>(), new("Олена Коваль", null));

        using (var withoutProof = fixture.Client(subject))
        {
            using var refused = await withoutProof.PostAsync(ExportPath(organization), null, Token);
            Assert.Equal(HttpStatusCode.BadRequest, refused.StatusCode);
        }

        using var client = await SignedInClientAsync(subject);
        using var read = await client.GetAsync(ExportPath(organization), Token);
        Assert.False(read.IsSuccessStatusCode);
        Assert.Empty(await EventsAsync(organization.Id));

        using var response = await client.PostAsync(ExportPath(organization), null, Token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/csv", response.Content.Headers.ContentType!.MediaType);
        Assert.Equal("attachment", response.Content.Headers.ContentDisposition!.DispositionType);
        Assert.Matches(
            @"^umbrine-people-\d{4}-\d{2}-\d{2}\.csv$",
            response.Content.Headers.ContentDisposition.FileName!
        );
        Assert.True(response.Headers.CacheControl!.NoStore);
        var content = await response.Content.ReadAsByteArrayAsync(Token);
        Assert.Equal([0xEF, 0xBB, 0xBF], content[..3]);
        Assert.Equal("Олена Коваль", Read(content)[1][2]);
        Assert.Single(await EventsAsync(organization.Id));

        await scope
            .GetRequiredService<IBusinessPermissions>()
            .ChangeAsync(owner, new(PersonnelPermissions.Manage, false, 1), Token);
        using var denied = await client.PostAsync(ExportPath(organization), null, Token);
        Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);
        Assert.Single(await EventsAsync(organization.Id));
    }

    private static string ExportPath(OrganizationSummary organization) =>
        $"/api/organizations/{organization.Slug}/personnel/people/export";

    private static async Task AssertNoFileAsync(HttpResponseMessage response)
    {
        Assert.NotEqual("text/csv", response.Content.Headers.ContentType?.MediaType);
        Assert.DoesNotContain(
            "Riley",
            await response.Content.ReadAsStringAsync(Token),
            StringComparison.Ordinal
        );
    }

    private async Task<CsvFile> ExportAsync(Guid user, Guid organization)
    {
        await using var scope = fixture.Services(user, organization);
        return await scope.GetRequiredService<IPeopleExport>().ExportAsync(Token);
    }

    private static async Task<PersonDetail> RecordedAsync(IPeople people, PersonProfile profile)
    {
        var draft = await people.CreateAsync(profile, Token);
        return await people.ApplyAsync(draft.Slug, draft.Version, Token);
    }

    private async Task ImportAsync(Guid user, Guid organization, string rows)
    {
        var csv = ImportHeader + rows;
        await using var scope = fixture.Services(user, organization);
        var service = scope.GetRequiredService<IPersonnelBaselineImport>();
        var preview = await service.PreviewAsync(new(csv), Token);
        Assert.NotNull(preview.Revision);
        await service.ApplyAsync(new(csv, preview.Revision), Token);
    }

    private async Task AddRecordedPeopleAsync(Guid organization, int count)
    {
        await using var connection = new NpgsqlConnection(fixture.SetupConnectionString);
        await connection.OpenAsync(Token);
        await using var command = new NpgsqlCommand(
            """
            INSERT INTO personnel.people
                ("OrganizationId", "Id", "Slug", "DraftName", "RecordedName", "ResponsibleHrUserIds", "Version")
            SELECT @organization, id, 'person-' || id, 'Person', 'Person', '{}', 1
            FROM (SELECT gen_random_uuid() AS id FROM generate_series(1, @count)) AS people
            """,
            connection
        );
        command.Parameters.AddWithValue("organization", organization);
        command.Parameters.AddWithValue("count", count);
        await command.ExecuteNonQueryAsync(Token);
    }

    private async Task<IReadOnlyList<ExportEvent>> EventsAsync(Guid organization)
    {
        await using var connection = new NpgsqlConnection(fixture.SetupConnectionString);
        await connection.OpenAsync(Token);
        await using var command = new NpgsqlCommand(
            """
            SELECT to_jsonb(entry)::text
            FROM personnel.history AS entry
            WHERE tenant_key = @organization AND action = 'people.exported'
            """,
            connection
        );
        command.Parameters.AddWithValue("organization", organization.ToString("D"));

        var events = new List<ExportEvent>();
        await using var reader = await command.ExecuteReaderAsync(Token);
        while (await reader.ReadAsync(Token))
            events.Add(ExportEvent.Parse(reader.GetString(0)));

        return events;
    }

    private static List<string[]> Read(byte[] content)
    {
        using var parser = new TextFieldParser(new MemoryStream(content), Encoding.UTF8);
        parser.SetDelimiters(",");
        parser.HasFieldsEnclosedInQuotes = true;
        parser.TrimWhiteSpace = false;

        var rows = new List<string[]>();
        while (parser.ReadFields() is { } fields)
            rows.Add(fields);

        return rows;
    }

    private async Task<HttpClient> SignedInClientAsync(string subject)
    {
        var client = fixture.Client(subject);
        var session = (await client.GetFromJsonAsync<Session>("/api/session", Token))!;
        client.DefaultRequestHeaders.Add("X-CSRF-TOKEN", session.CsrfToken);
        return client;
    }

    private async Task<(Guid Owner, OrganizationSummary Organization)> OrganizationAsync(
        string? subject = null
    )
    {
        var owner = (await fixture.Account(subject ?? Guid.NewGuid().ToString())).Id;
        await using var global = fixture.Services(owner, null);
        var organization = await global
            .GetRequiredService<IOrganizationAccess>()
            .CreateAsync("People export", Token);
        await using var scope = fixture.Services(owner, organization.Id);
        await scope
            .GetRequiredService<IBusinessPermissions>()
            .ChangeAsync(owner, new(PersonnelPermissions.Manage, true, 0), Token);

        return (owner, organization);
    }

    private async Task<Guid> MemberAsync(Guid owner, Guid organization, string? subject = null)
    {
        var user = await fixture.Account(subject ?? Guid.NewGuid().ToString());
        var email = $"{Guid.NewGuid():N}@example.test";
        await using var admin = fixture.Services(owner, organization);
        var invite = await admin
            .GetRequiredService<IOrganizationInvitations>()
            .CreateAsync(email, Token);
        await using var recipient = fixture.Services(user.Id, null, email);
        await recipient
            .GetRequiredService<IOrganizationInvitations>()
            .AcceptAsync(invite.Token, Token);

        return user.Id;
    }

    private sealed record ExportEvent(
        string Row,
        string ActorKey,
        string SubjectKey,
        DateTimeOffset OccurredAt,
        JsonElement Details
    )
    {
        internal static ExportEvent Parse(string row)
        {
            using var document = JsonDocument.Parse(row);
            var entry = document.RootElement;
            return new(
                row,
                entry.GetProperty("actor_key").GetString()!,
                entry.GetProperty("subject_key").GetString()!,
                entry.GetProperty("occurred_at").GetDateTimeOffset(),
                entry.GetProperty("details").Clone()
            );
        }
    }

    private sealed record Session(string CsrfToken);
}
