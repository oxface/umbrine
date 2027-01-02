using System.Data.Common;
using Gloaming.Agents.EntityFrameworkCore;
using Gloaming.Agents.Workflows.EntityFrameworkCore;
using Gloaming.Conversations.EntityFrameworkCore;
using Gloaming.Tenancy;
using Gloaming.Tenancy.EntityFrameworkCore.Postgres;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Umbrine.Access.Contracts;
using Umbrine.Growth;
using Umbrine.Growth.Contracts;
using Umbrine.Growth.Persistence;
using Umbrine.Growth.Persistence.Setup;
using Umbrine.Handbook;
using Umbrine.Handbook.Contracts;
using Umbrine.Handbook.Persistence;
using Umbrine.Handbook.Persistence.Setup;
using Umbrine.Hiring;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Persistence;
using Umbrine.Hiring.Persistence.Setup;
using Umbrine.Personnel.Contracts;
using Umbrine.Personnel.Persistence;
using Umbrine.Personnel.Persistence.Setup;
using Umbrine.Projects.Contracts;
using Umbrine.Projects.Persistence;
using Umbrine.TimeReporting;
using Umbrine.TimeReporting.Contracts;
using Umbrine.TimeReporting.Persistence;

namespace Umbrine.IntegrationTests;

/// <summary>Proves in PostgreSQL that the customer login reaches only the current organization's rows.</summary>
/// <remarks>
/// These tests send SQL without an organization condition, so the EF filters and save guards
/// cannot make them pass.
/// </remarks>
[Collection("Foundation")]
public sealed class RowLevelSecurityTests(FoundationFixture fixture)
{
    /// <summary>The schemas of the module contexts that ADR 0013 protects.</summary>
    private static readonly string[] ProtectedSchemas =
    [
        "growth",
        "handbook",
        "hiring",
        "personnel",
        "projects",
        "time_reporting",
    ];

    /// <summary>
    /// The schemas that ADR 0013 leaves without policies. Access is read before an organization is
    /// known, and its outbox relay and reminder scan read across organizations. Inference mixes
    /// installation-wide rows with organization rows, and one transaction touches both.
    /// </summary>
    private static readonly string[] SchemasWithoutPolicies = ["access", "inference"];

    private const string Setting = "umbrine.organization_id";
    private const string PolicyViolation = "violates row-level security policy";

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    /// <summary>One table with a <c>uuid</c> policy per context, and a column that the login may update.</summary>
    public static TheoryData<string, string> OwnedTables =>
        new()
        {
            { "growth.skills", "Version" },
            { "handbook.pages", "DraftTitle" },
            { "hiring.criteria", "Version" },
            { "personnel.people", "DraftName" },
            { "projects.projects", "Name" },
            { "time_reporting.settings", "Version" },
        };

    /// <summary>Every kind of table with a text policy, and its policy column.</summary>
    public static TheoryData<string, string> TextKeyedTables =>
        new()
        {
            { "growth.history", "tenant_key" },
            { "growth.agent_checkpoints", "partition_key" },
            { "growth.agent_history", "partition_key" },
            { "growth.conversation_entries", "partition_key" },
            { "handbook.history", "tenant_key" },
            { "hiring.history", "tenant_key" },
            { "hiring.agent_checkpoints", "partition_key" },
            { "hiring.agent_history", "partition_key" },
            { "hiring.conversation_entries", "partition_key" },
            { "personnel.history", "tenant_key" },
            { "projects.history", "tenant_key" },
            { "time_reporting.history", "tenant_key" },
        };

    public static TheoryData<Type> ProtectedContexts =>
        new(
            typeof(GrowthDbContext),
            typeof(HandbookDbContext),
            typeof(HiringDbContext),
            typeof(PersonnelDbContext),
            typeof(ProjectsDbContext),
            typeof(TimeReportingDbContext)
        );

    public static TheoryData<string> ProtectedSchemaNames => new(ProtectedSchemas);

    /// <summary>An object of each kind that reads past the policies, as SQL that creates it.</summary>
    public static TheoryData<string, string> BypassingObjects =>
        new()
        {
            {
                "view projects.bypass",
                "CREATE VIEW projects.bypass AS SELECT * FROM projects.projects"
            },
            {
                "materialized view projects.bypass",
                """
                CREATE MATERIALIZED VIEW projects.bypass AS SELECT * FROM projects.projects;
                GRANT SELECT ON projects.bypass TO umbrine_customer
                """
            },
            {
                "function projects.bypass()",
                """
                CREATE FUNCTION projects.bypass() RETURNS bigint LANGUAGE sql SECURITY DEFINER
                AS 'SELECT count(*) FROM projects.projects'
                """
            },
        };

    /// <summary>Keeps <see cref="ProtectedSchemas"/>, which the other tests use, complete.</summary>
    [Fact]
    public async Task Catalog_EverySchemaWithTables_IsProtectedOrAKnownException() =>
        Assert.Equal(ProtectedSchemas, await ListSchemasThatNeedPoliciesAsync());

    [Fact]
    public async Task Catalog_EveryTableOutsideTheKnownExceptions_HasForcedRowSecurityAndTheTenantPolicy()
    {
        var unprotected = await QueryAsync(
            fixture.SetupConnectionString,
            """
            SELECT n.nspname || '.' || c.relname
            FROM pg_class c
            JOIN pg_namespace n ON n.oid = c.relnamespace
            WHERE n.nspname = ANY (@schemas)
              AND c.relkind IN ('r', 'p', 'f')
              AND c.relname <> '__migrations'
              AND NOT (
                  c.relrowsecurity
                  AND c.relforcerowsecurity
                  AND EXISTS (
                      SELECT 1 FROM pg_policy p
                      WHERE p.polrelid = c.oid AND p.polname = 'gloaming_tenant'
                  )
              )
            ORDER BY 1
            """,
            ("schemas", await ListSchemasThatNeedPoliciesAsync())
        );

        Assert.Empty(unprotected);
    }

    [Fact]
    public async Task Catalog_ViewsAndFunctionsOfProtectedSchemas_DoNotBypassThePolicies()
    {
        await using var setup = new NpgsqlConnection(fixture.SetupConnectionString);
        await setup.OpenAsync(Token);

        Assert.Empty(await ListBypassingObjectsAsync(setup));
    }

    [Theory]
    [MemberData(nameof(BypassingObjects))]
    public async Task Catalog_ObjectThatReadsPastThePolicies_IsFound(string name, string create)
    {
        await using var setup = new NpgsqlConnection(fixture.SetupConnectionString);
        await setup.OpenAsync(Token);

        // Never committed, so the other tests do not meet the object.
        await using var transaction = await setup.BeginTransactionAsync(Token);
        await ExecuteAsync(setup, create);

        Assert.Equal([name], await ListBypassingObjectsAsync(setup));
    }

    [Fact]
    public async Task Verification_CustomerLogin_PassesForEveryTableWithoutRestrictivePolicyOrExemptRole()
    {
        var verified = await VerifyAsync();

        Assert.Equal(
            await ListProtectedTablesAsync(),
            verified.Select(table => table.Table).Order()
        );
        Assert.All(verified, table =>
        {
            Assert.Equal(Setting, table.Setting);
            Assert.Empty(table.RestrictivePolicies);
            Assert.Empty(table.ExemptRoles);
        });
    }

    [Theory]
    [MemberData(nameof(ProtectedSchemaNames))]
    public async Task Migrator_ExtraPermissivePolicy_FailsUntilRemovedAndThenChangesNothing(
        string schema
    )
    {
        var table = (await ListProtectedTablesAsync()).First(name =>
            name.StartsWith($"{schema}.", StringComparison.Ordinal)
        );
        var before = await DescribePoliciesAsync();
        await ExecuteSetupAsync($"CREATE POLICY widened ON {table} FOR SELECT USING (true)");
        try
        {
            var failure = await Assert.ThrowsAsync<InvalidOperationException>(() =>
                fixture.RerunMigratorAsync()
            );

            Assert.Contains($"{table}: extra permissive policy widened", failure.Message);
        }
        finally
        {
            await ExecuteSetupAsync($"DROP POLICY widened ON {table}");
        }

        await fixture.RerunMigratorAsync();
        Assert.Equal(before, await DescribePoliciesAsync());
    }

    [Fact]
    public async Task CustomerLogin_WithoutAnOrganization_SeesNoRowInAnyProtectedTable()
    {
        await SeedAsync();
        var tables = await ListProtectedTablesAsync();
        await using var customer = await OpenCustomerAsync(null);

        foreach (var table in tables)
            Assert.Equal(0L, await ScalarAsync<long>(customer, $"SELECT count(*) FROM {table}"));

        await using var setup = new NpgsqlConnection(fixture.SetupConnectionString);
        await setup.OpenAsync(Token);
        foreach (
            var table in OwnedTables
                .Select(row => row.Data.Item1)
                .Concat(TextKeyedTables.Select(row => row.Data.Item1))
        )
            Assert.NotEqual(0L, await ScalarAsync<long>(setup, $"SELECT count(*) FROM {table}"));
    }

    [Theory]
    [MemberData(nameof(OwnedTables))]
    public async Task OwnedTable_RawSqlWithoutOrganizationCondition_ReachesOnlyOwnRows(
        string table,
        string column
    )
    {
        var (own, other) = await SeedAsync();
        await using var customer = await OpenCustomerAsync(own);

        Assert.Equal(
            [own.ToString("D")],
            await QueryAsync(customer, $"SELECT DISTINCT \"OrganizationId\"::text FROM {table}")
        );

        // The same statement changes the organization's own rows, so the grant is not what stops it.
        var update = $"UPDATE {table} SET \"{column}\" = \"{column}\"";
        Assert.Equal(
            await CountAsync(table, "\"OrganizationId\"::text", own),
            await ExecuteAsync(customer, update)
        );
        Assert.NotEqual(0, await CountAsync(table, "\"OrganizationId\"::text", other));
        Assert.Equal(
            0,
            await ExecuteAsync(customer, $"{update} WHERE \"OrganizationId\" = '{other:D}'")
        );

        await AssertInsertRefusedForOtherAsync(customer, table, "OrganizationId", own, other);
    }

    [Theory]
    [MemberData(nameof(TextKeyedTables))]
    public async Task TextKeyedTable_RawSqlWithoutOrganizationCondition_ReachesOnlyOwnRows(
        string table,
        string column
    )
    {
        var (own, other) = await SeedAsync();
        await using var customer = await OpenCustomerAsync(own);

        Assert.Equal(
            [own.ToString("D")],
            await QueryAsync(customer, $"SELECT DISTINCT {column} FROM {table}")
        );
        Assert.NotEqual(0, await CountAsync(table, column, other));

        // Nobody may change these rows with this login, not even those of its own organization.
        Assert.Empty(
            await QueryAsync(
                fixture.SetupConnectionString,
                """
                SELECT attname::text FROM pg_attribute
                WHERE attrelid = @table::regclass AND attnum > 0 AND NOT attisdropped
                  AND has_column_privilege('umbrine_customer', attrelid, attnum, 'UPDATE')
                ORDER BY attnum
                """,
                ("table", table)
            )
        );

        await AssertInsertRefusedForOtherAsync(customer, table, column, own, other);
    }

    [Fact]
    public async Task ConnectionPool_OneConnectionSharedByTwoOrganizations_KeepsTheirRowsApart()
    {
        var (first, second) = await SeedAsync();
        var pool = new NpgsqlConnectionStringBuilder(fixture.ConnectionString)
        {
            MaxPoolSize = 1,
            ApplicationName = $"rls-pool-{Guid.NewGuid():N}",
        }.ConnectionString;
        await using var services = new ServiceCollection()
            .AddLogging()
            .AddTenantContext()
            .AddGrowthModule(pool)
            .AddHandbookModule(pool)
            .AddHiringModule(pool)
            .BuildServiceProvider();
        (Type Context, string Owners)[] reads =
        [
            (
                typeof(GrowthDbContext),
                "SELECT DISTINCT \"OrganizationId\" AS \"Value\" FROM growth.skills"
            ),
            (
                typeof(HandbookDbContext),
                "SELECT DISTINCT \"OrganizationId\" AS \"Value\" FROM handbook.pages"
            ),
            (
                typeof(HiringDbContext),
                "SELECT DISTINCT \"OrganizationId\" AS \"Value\" FROM hiring.criteria"
            ),
        ];
        var backends = new HashSet<int>();

        foreach (var organization in new[] { first, second, first, second })
        {
            await using var scope = CreateScope(services, organization);

            foreach (var (context, owners) in reads)
            {
                var db = (DbContext)scope.ServiceProvider.GetRequiredService(context);

                Assert.Equal([organization], await ReadOwnersAsync(db, owners));
                await using (await db.Database.BeginTransactionAsync(Token))
                    Assert.Equal([organization], await ReadOwnersAsync(db, owners));

                backends.Add(
                    await db
                        .Database.SqlQuery<int>($"SELECT pg_backend_pid() AS \"Value\"")
                        .SingleAsync(Token)
                );
            }
        }

        Assert.Single(backends);

        // The next user of the connection finds no organization left on it.
        await using var next = new NpgsqlConnection(pool);
        await next.OpenAsync(Token);
        Assert.Contains(next.ProcessID, backends);
        Assert.Equal(
            "",
            await ScalarAsync<string>(
                next,
                $"SELECT coalesce(current_setting('{Setting}', true), '')"
            )
        );
        await next.CloseAsync();
        NpgsqlConnection.ClearPool(next);

        static Task<Guid[]> ReadOwnersAsync(DbContext db, string owners) =>
            db.Database.SqlQueryRaw<Guid>(owners).ToArrayAsync(Token);
    }

    [Theory]
    [MemberData(nameof(ProtectedContexts))]
    public async Task ModuleContext_WithoutAnOrganization_ThrowsBeforeItSendsSql(Type contextType)
    {
        var sent = new SentCommands();
        await using var services = fixture.Services(
            Guid.NewGuid(),
            null,
            configureServices: collection =>
            {
                collection.AddTimeReportingModule(fixture.ConnectionString);
                collection.ConfigureDbContext<GrowthDbContext>(Record);
                collection.ConfigureDbContext<HandbookDbContext>(Record);
                collection.ConfigureDbContext<HiringDbContext>(Record);
                collection.ConfigureDbContext<PersonnelDbContext>(Record);
                collection.ConfigureDbContext<ProjectsDbContext>(Record);
                collection.ConfigureDbContext<TimeReportingDbContext>(Record);
            }
        );
        var db = (DbContext)services.GetRequiredService(contextType);

        await Assert.ThrowsAsync<TenantRequiredException>(() =>
            db.Database.ExecuteSqlRawAsync("SELECT 1", Token)
        );
        await Assert.ThrowsAsync<TenantRequiredException>(() =>
            db.Database.BeginTransactionAsync(Token)
        );
        Assert.Equal(0, sent.Count);

        void Record(DbContextOptionsBuilder options) => options.AddInterceptors(sent);
    }

    [Fact]
    public async Task AbsenceReportingWriter_TransactionOfAnotherOrganization_IsRefused()
    {
        var services = fixture.Application.Services;
        await using var owner = CreateScope(services, Guid.NewGuid());
        await using var stranger = CreateScope(services, Guid.NewGuid());
        var personnel = owner.ServiceProvider.GetRequiredService<PersonnelDbContext>();
        await using var transaction = await personnel.Database.BeginTransactionAsync(Token);
        var refusedLeave = PendingLeave();

        var refused = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            stranger
                .ServiceProvider.GetRequiredService<AbsenceReportingWriter>()
                .RecordAsync(refusedLeave, transaction.GetDbTransaction(), Token)
        );
        Assert.StartsWith("Adopt only an open RLS transaction", refused.Message);

        // The refusal leaves the transaction to its owner, whose own write still commits.
        var acceptedLeave = PendingLeave();
        await owner
            .ServiceProvider.GetRequiredService<AbsenceReportingWriter>()
            .RecordAsync(acceptedLeave, transaction.GetDbTransaction(), Token);
        await transaction.CommitAsync(Token);

        Assert.Equal(0, await CountLeaveAsync(refusedLeave.Id));
        Assert.Equal(1, await CountLeaveAsync(acceptedLeave.Id));
    }

    [Fact]
    public async Task AbsenceReportingWriter_PersonnelRollsBack_RemovesTheTimeReportingRows()
    {
        await using var scope = CreateScope(fixture.Application.Services, Guid.NewGuid());
        var personnel = scope.ServiceProvider.GetRequiredService<PersonnelDbContext>();
        var leave = PendingLeave();

        await using (var transaction = await personnel.Database.BeginTransactionAsync(Token))
        {
            await scope
                .ServiceProvider.GetRequiredService<AbsenceReportingWriter>()
                .RecordAsync(leave, transaction.GetDbTransaction(), Token);
            Assert.Equal(
                1,
                await personnel
                    .Database.SqlQuery<int>(
                        $"SELECT count(*)::int AS \"Value\" FROM time_reporting.leave_entries WHERE \"Id\" = {leave.Id}"
                    )
                    .SingleAsync(Token)
            );
            await transaction.RollbackAsync(Token);
        }

        Assert.Equal(0, await CountLeaveAsync(leave.Id));
    }

    [Fact]
    public async Task OpenTransactionCount_CustomerTransaction_IsSeen()
    {
        await using var services = fixture.Services(Guid.NewGuid(), Guid.NewGuid());
        var db = services.GetRequiredService<HandbookDbContext>();
        Assert.Equal(0, await fixture.CountOpenCustomerTransactionsAsync(Token));

        // The assistant tests rely on this count to show that no model call holds a transaction.
        await using var transaction = await db.Database.BeginTransactionAsync(Token);
        Assert.Equal(1, await fixture.CountOpenCustomerTransactionsAsync(Token));
    }

    private static async Task AssertInsertRefusedForOtherAsync(
        NpgsqlConnection customer,
        string table,
        string policyColumn,
        Guid own,
        Guid other
    )
    {
        // For its own organization the same insert passes the policy and meets the primary key.
        var duplicate = await Assert.ThrowsAsync<PostgresException>(() =>
            ExecuteAsync(customer, CopyRowTo(own))
        );
        Assert.Equal(PostgresErrorCodes.UniqueViolation, duplicate.SqlState);

        var refused = await Assert.ThrowsAsync<PostgresException>(() =>
            ExecuteAsync(customer, CopyRowTo(other))
        );
        Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, refused.SqlState);
        Assert.Contains(PolicyViolation, refused.MessageText);

        string CopyRowTo(Guid organization) => $$"""
            INSERT INTO {{table}}
            SELECT (jsonb_populate_record(stored_row, '{"{{policyColumn}}": "{{organization:D}}"}')).*
            FROM {{table}} AS stored_row LIMIT 1
            """;
    }

    /// <summary>Creates two organizations with a row and its history in every protected context.</summary>
    private async Task<(Guid Own, Guid Other)> SeedAsync() =>
        (await SeedOrganizationAsync(), await SeedOrganizationAsync());

    private async Task<Guid> SeedOrganizationAsync()
    {
        var owner = await fixture.Account(Guid.NewGuid().ToString());
        await using var global = fixture.Services(owner.Id, null);
        var organization = await global
            .GetRequiredService<IOrganizationAccess>()
            .CreateAsync("Row security", Token);
        await using var services = fixture.Services(
            owner.Id,
            organization.Id,
            configureServices: collection =>
                collection.AddTimeReportingModule(fixture.ConnectionString)
        );
        var grants = services.GetRequiredService<IBusinessPermissions>();
        foreach (
            var permission in new[]
            {
                GrowthPermissions.MaintainFramework,
                HandbookPermissions.ManageDrafts,
                HiringPermissions.Maintain,
                PersonnelPermissions.Manage,
                ProjectPermissions.ManageCatalogue,
                TimeReportingPermissions.ManageSettings,
            }
        )
            await grants.ChangeAsync(owner.Id, new(permission, true, 0), Token);

        await services.GetRequiredService<ISkills>().CreateAsync(Token);
        await AddAgentRecordsAsync(services.GetRequiredService<GrowthDbContext>(), organization.Id);
        await services.GetRequiredService<ICriteriaService>().CreateAsync(Token);
        await AddAgentRecordsAsync(services.GetRequiredService<HiringDbContext>(), organization.Id);
        await services
            .GetRequiredService<IHandbookAuthoring>()
            .CreateAsync(new("row-security", "Row security", "Tests", 10, "Text"), Token);
        await services
            .GetRequiredService<IPeople>()
            .CreateAsync(new PersonProfile("Riley Isolated", null), Token);
        await services
            .GetRequiredService<IProjectCatalogue>()
            .CreateProjectAsync(new("Isolated", null), Token);
        await services
            .GetRequiredService<ITimeReportingSettings>()
            .SaveAsync(new SaveTimeReportingSettings(40, [], [], 0), Token);

        return organization.Id;
    }

    /// <summary>Stores a checkpoint, a history snapshot and a transcript entry, as the assistants do.</summary>
    private static async Task AddAgentRecordsAsync(DbContext db, Guid organization)
    {
        var partition = organization.ToString("D");
        await using var transaction = await db.Database.BeginTransactionAsync(Token);
        db.AddRange(
            new AgentCheckpoint
            {
                PartitionKey = partition,
                ConversationKey = "isolated",
                SessionId = "session",
                CheckpointId = "head",
                Payload = "{}",
            },
            new AgentHistorySnapshot
            {
                PartitionKey = partition,
                ConversationKey = "isolated",
                AgentKey = "agent",
                SessionKey = "session",
                Id = "head",
                Messages = "[]",
            },
            new ConversationEntry
            {
                PartitionKey = partition,
                ConversationKey = "isolated",
                Id = Guid.NewGuid(),
                Type = "example",
                SchemaVersion = 1,
                Payload = "{}",
            }
        );
        await db.SaveChangesAsync(Token);
        await transaction.CommitAsync(Token);
    }

    private static AsyncServiceScope CreateScope(IServiceProvider services, Guid organization)
    {
        var scope = services.CreateAsyncScope();
        scope
            .ServiceProvider.GetRequiredService<TenantContextAccessor>()
            .Initialize(TenantContext.ForTenant(new TenantId(organization.ToString("D"))));
        return scope;
    }

    private static ReportableAbsence PendingLeave()
    {
        var day = new DateOnly(2030, 6, 10);
        return new(
            Guid.NewGuid(),
            Guid.NewGuid(),
            AbsenceKind.Leave,
            AbsenceStatus.Pending,
            new(day, day, null),
            true,
            1
        );
    }

    private async Task<TenantRlsTable[]> VerifyAsync()
    {
        await using var customer = await OpenCustomerAsync(null);
        return
        [
            .. await GrowthDatabaseSetup.VerifyRowSecurityAsync(customer, Token),
            .. await HandbookDatabaseSetup.VerifyRowSecurityAsync(customer, Token),
            .. await HiringDatabaseSetup.VerifyRowSecurityAsync(customer, Token),
            .. await PersonnelDatabaseSetup.VerifyRowSecurityAsync(customer, Token),
            .. await ProjectsDatabaseSetup.VerifyRowSecurityAsync(customer, Token),
            .. await TimeReportingDatabaseSetup.VerifyRowSecurityAsync(customer, Token),
        ];
    }

    /// <summary>Lists every schema with tables that is neither PostgreSQL's own nor an exception.</summary>
    private Task<string[]> ListSchemasThatNeedPoliciesAsync() =>
        QueryAsync(
            fixture.SetupConnectionString,
            """
            SELECT n.nspname::text
            FROM pg_namespace n
            WHERE n.nspname <> ALL (@exceptions)
              AND n.nspname <> 'information_schema'
              AND n.nspname NOT LIKE 'pg\_%'
              AND EXISTS (
                  SELECT 1 FROM pg_class c
                  WHERE c.relnamespace = n.oid AND c.relkind IN ('r', 'p', 'f')
              )
            ORDER BY n.nspname::text COLLATE "C"
            """,
            ("exceptions", SchemasWithoutPolicies)
        );

    private Task<string[]> ListProtectedTablesAsync() =>
        QueryAsync(
            fixture.SetupConnectionString,
            """
            SELECT schemaname || '.' || tablename FROM pg_tables
            WHERE schemaname = ANY (@schemas) AND tablename <> '__migrations'
            ORDER BY (schemaname || '.' || tablename) COLLATE "C"
            """,
            ("schemas", ProtectedSchemas)
        );

    /// <summary>
    /// Lists the objects of the protected schemas that run with their owner's rights, which bypass
    /// the policies: views without <c>security_invoker</c>, and the materialized views and
    /// <c>SECURITY DEFINER</c> functions that the customer login may use.
    /// </summary>
    private static Task<string[]> ListBypassingObjectsAsync(NpgsqlConnection setup) =>
        QueryAsync(
            setup,
            """
            SELECT CASE c.relkind WHEN 'v' THEN 'view ' ELSE 'materialized view ' END
                || n.nspname || '.' || c.relname
            FROM pg_class c
            JOIN pg_namespace n ON n.oid = c.relnamespace
            WHERE n.nspname = ANY (@schemas)
              AND (
                  c.relkind = 'v' AND NOT EXISTS (
                      SELECT 1 FROM pg_options_to_table(c.reloptions)
                      WHERE option_name = 'security_invoker' AND option_value::boolean
                  )
                  OR c.relkind = 'm'
                      AND has_any_column_privilege('umbrine_customer', c.oid, 'SELECT')
              )
            UNION ALL
            SELECT 'function ' || n.nspname || '.' || p.proname
                || '(' || pg_get_function_identity_arguments(p.oid) || ')'
            FROM pg_proc p
            JOIN pg_namespace n ON n.oid = p.pronamespace
            WHERE n.nspname = ANY (@schemas)
              AND p.prosecdef
              AND has_function_privilege('umbrine_customer', p.oid, 'EXECUTE')
            ORDER BY 1
            """,
            ("schemas", ProtectedSchemas)
        );

    private Task<string[]> DescribePoliciesAsync() =>
        QueryAsync(
            fixture.SetupConnectionString,
            """
            SELECT p::text || c.relrowsecurity || c.relforcerowsecurity
            FROM pg_policies p
            JOIN pg_class c ON c.oid = format('%I.%I', p.schemaname, p.tablename)::regclass
            ORDER BY 1
            """
        );

    private async Task<int> CountLeaveAsync(Guid leaveId) =>
        await CountAsync("time_reporting.leave_entries", "\"Id\"::text", leaveId);

    /// <summary>Counts stored rows with the setup login, which bypasses the policies.</summary>
    private async Task<int> CountAsync(string table, string expression, Guid value)
    {
        await using var setup = new NpgsqlConnection(fixture.SetupConnectionString);
        await setup.OpenAsync(Token);
        return (int)
            await ScalarAsync<long>(
                setup,
                $"SELECT count(*) FROM {table} WHERE {expression} = '{value:D}'"
            );
    }

    private async Task ExecuteSetupAsync(string sql)
    {
        await using var setup = new NpgsqlConnection(fixture.SetupConnectionString);
        await setup.OpenAsync(Token);
        await ExecuteAsync(setup, sql);
    }

    /// <summary>Opens the customer login, with the organization set as Gloaming sets it.</summary>
    private async Task<NpgsqlConnection> OpenCustomerAsync(Guid? organization)
    {
        var connection = new NpgsqlConnection(fixture.ConnectionString);
        await connection.OpenAsync(Token);
        if (organization is { } id)
            await ScalarAsync<string>(
                connection,
                $"SELECT set_config('{Setting}', '{id:D}', false)"
            );

        return connection;
    }

    private static async Task<int> ExecuteAsync(NpgsqlConnection connection, string sql)
    {
        await using var command = new NpgsqlCommand(sql, connection);
        return await command.ExecuteNonQueryAsync(Token);
    }

    private static async Task<T> ScalarAsync<T>(NpgsqlConnection connection, string sql)
    {
        await using var command = new NpgsqlCommand(sql, connection);
        return (T)(await command.ExecuteScalarAsync(Token))!;
    }

    private static async Task<string[]> QueryAsync(
        string connectionString,
        string sql,
        params (string Name, object Value)[] parameters
    )
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync(Token);
        return await QueryAsync(connection, sql, parameters);
    }

    private static async Task<string[]> QueryAsync(
        NpgsqlConnection connection,
        string sql,
        params (string Name, object Value)[] parameters
    )
    {
        await using var command = new NpgsqlCommand(sql, connection);
        foreach (var (name, value) in parameters)
            command.Parameters.AddWithValue(name, value);

        await using var reader = await command.ExecuteReaderAsync(Token);
        var rows = new List<string>();
        while (await reader.ReadAsync(Token))
            rows.Add(reader.GetString(0));

        return [.. rows];
    }

    private sealed class SentCommands : DbCommandInterceptor
    {
        internal int Count { get; private set; }

        public override ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(
            DbCommand command,
            CommandEventData eventData,
            InterceptionResult<int> result,
            CancellationToken cancellationToken = default
        )
        {
            Count++;
            return ValueTask.FromResult(result);
        }

        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
            DbCommand command,
            CommandEventData eventData,
            InterceptionResult<DbDataReader> result,
            CancellationToken cancellationToken = default
        )
        {
            Count++;
            return ValueTask.FromResult(result);
        }
    }
}
