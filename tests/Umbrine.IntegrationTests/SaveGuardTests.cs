using System.Runtime.CompilerServices;
using System.Text.Json;
using Gloaming.ActorIdentity;
using Gloaming.Auditing.EntityFrameworkCore;
using Gloaming.EntityFrameworkCore.CapabilityAuthoring;
using Gloaming.Tenancy;
using Gloaming.Tenancy.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Umbrine.Access.Availability;
using Umbrine.Access.Operations;
using Umbrine.Access.Persistence;
using Umbrine.Growth.Persistence;
using Umbrine.Handbook.Persistence;
using Umbrine.Hiring.Persistence;
using Umbrine.Inference.Allowance;
using Umbrine.Personnel.Contracts;
using Umbrine.Personnel.Persistence;
using Umbrine.Projects.Persistence;
using Umbrine.TimeReporting.Persistence;

namespace Umbrine.IntegrationTests;

/// <summary>Checks the save guards of every persistence context as its host registers it.</summary>
[Collection("Foundation")]
public sealed class SaveGuardTests(FoundationFixture fixture)
{
    private const string Customer = "customer";
    private const string Operator = "operator";
    private const string Worker = "worker";

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public static TheoryData<string, Type> AuditedContexts =>
        new()
        {
            { Customer, typeof(AccessDbContext) },
            { Customer, typeof(OrganizationOperationsDbContext) },
            { Customer, typeof(InferenceUsageDbContext) },
            { Customer, typeof(PersonnelDbContext) },
            { Customer, typeof(GrowthDbContext) },
            { Customer, typeof(HiringDbContext) },
            { Customer, typeof(TimeReportingDbContext) },
            { Customer, typeof(ProjectsDbContext) },
            { Customer, typeof(HandbookDbContext) },
            { Operator, typeof(OrganizationAvailabilityDbContext) },
            { Operator, typeof(OrganizationOperationsDbContext) },
            { Operator, typeof(InferenceUsageDbContext) },
            { Worker, typeof(AccessDbContext) },
        };

    [Theory]
    [MemberData(nameof(AuditedContexts))]
    public async Task AuditSaveGuard_ChangedOrDeletedRecord_IsRefused(string host, Type contextType)
    {
        await using var services = Host(host);
        foreach (var state in new[] { EntityState.Modified, EntityState.Deleted })
        {
            await using var scope = services.CreateScope();
            var db = (DbContext)scope.ServiceProvider.GetRequiredService(contextType);
            var entry = db.Entry(Uninitialized<AuditRecord>());
            entry.Property(record => record.Id).CurrentValue = Guid.NewGuid();
            entry.State = state;

            await AssertRefusedAsync(db, "Tracked audit records cannot be edited or deleted.");
        }
    }

    [Theory]
    [MemberData(nameof(AuditedContexts))]
    public async Task AuditSaveGuard_StagingTransactionRolledBack_IsRefused(
        string host,
        Type contextType
    )
    {
        await using var services = Host(host);
        await using var scope = services.CreateScope();
        var db = (DbContext)scope.ServiceProvider.GetRequiredService(contextType);
        await using (var staging = await db.Database.BeginTransactionAsync(Token))
        {
            Stage(db);
            await staging.RollbackAsync(Token);
        }

        const string message = "Save audits in the active native transaction that staged them.";
        await AssertRefusedAsync(db, message);

        await using var retry = await db.Database.BeginTransactionAsync(Token);
        await AssertRefusedAsync(db, message);
    }

    [Theory]
    [InlineData(typeof(PersonnelDbContext))]
    [InlineData(typeof(GrowthDbContext))]
    [InlineData(typeof(HiringDbContext))]
    [InlineData(typeof(TimeReportingDbContext))]
    [InlineData(typeof(ProjectsDbContext))]
    [InlineData(typeof(HandbookDbContext))]
    public async Task TenantOwnershipSaveGuard_ForeignOrganizationRow_IsRefusedForEveryOwnedType(
        Type contextType
    )
    {
        await using var services = Host(Customer);
        IEntityType[] owned;
        await using (var scope = services.CreateScope())
        {
            var db = (DbContext)scope.ServiceProvider.GetRequiredService(contextType);
            owned =
            [
                .. db
                    .Model.GetEntityTypes()
                    .Where(type => type.FindTenantOwnershipProperty() is not null),
            ];
        }

        Assert.NotEmpty(owned);
        foreach (var type in owned)
        {
            await using var scope = services.CreateScope();
            var db = (DbContext)scope.ServiceProvider.GetRequiredService(contextType);
            AddRow(db, type, type.FindTenantOwnershipProperty()!.Name, Guid.NewGuid());

            var refused = await Assert.ThrowsAsync<TenantOwnershipException>(() =>
                db.SaveChangesAsync(Token)
            );
            Assert.Equal(TenantOwnershipFailure.ForeignOwner, refused.Reason);
            Assert.Throws<TenantOwnershipException>(() => db.SaveChanges());
        }
    }

    [Theory]
    [InlineData(typeof(GrowthDbContext))]
    [InlineData(typeof(HiringDbContext))]
    public async Task PartitionedRecordsSaveGuard_ForeignOrganizationRecord_IsRefusedForEveryRecordType(
        Type contextType
    )
    {
        await using var services = Host(Customer);
        IEntityType[] partitioned;
        await using (var scope = services.CreateScope())
        {
            var db = (DbContext)scope.ServiceProvider.GetRequiredService(contextType);
            partitioned =
            [
                .. db
                    .Model.GetEntityTypes()
                    .Where(type => type.ClrType.IsAssignableTo(typeof(IPartitionedRecord))),
            ];
        }

        Assert.NotEmpty(partitioned);
        foreach (var type in partitioned)
        {
            await using var scope = services.CreateScope();
            var db = (DbContext)scope.ServiceProvider.GetRequiredService(contextType);
            AddRow(db, type, nameof(IPartitionedRecord.PartitionKey), Guid.NewGuid().ToString("D"));

            await AssertRefusedAsync(db, "The record belongs to another partition.");
        }
    }

    // The writer joins Personnel's transaction on a second context of the operation.
    [Fact]
    public async Task AbsenceReportingWriter_ContextFromTheFactory_KeepsTheSaveGuards()
    {
        await using var services = Host(Customer);
        await using var scope = services.CreateScope();
        await using var db = await scope
            .ServiceProvider.GetRequiredService<IDbContextFactory<TimeReportingDbContext>>()
            .CreateDbContextAsync(Token);
        Assert.NotSame(db, scope.ServiceProvider.GetRequiredService<TimeReportingDbContext>());

        var type = db
            .Model.GetEntityTypes()
            .First(item => item.FindTenantOwnershipProperty() is not null);
        AddRow(db, type, type.FindTenantOwnershipProperty()!.Name, Guid.NewGuid());
        var foreign = await Assert.ThrowsAsync<TenantOwnershipException>(() =>
            db.SaveChangesAsync(Token)
        );
        Assert.Equal(TenantOwnershipFailure.ForeignOwner, foreign.Reason);

        db.ChangeTracker.Clear();
        var audit = db.Entry(Uninitialized<AuditRecord>());
        audit.Property(record => record.Id).CurrentValue = Guid.NewGuid();
        audit.State = EntityState.Deleted;
        await AssertRefusedAsync(db, "Tracked audit records cannot be edited or deleted.");
    }

    [Fact]
    public async Task AbsenceReportingWriter_TransactionThatPersonnelDidNotBegin_IsRefused()
    {
        await using var services = Host(Customer);
        await using var scope = services.CreateScope();
        await using var connection = new NpgsqlConnection(fixture.ConnectionString);
        await connection.OpenAsync(Token);
        await using var transaction = await connection.BeginTransactionAsync(Token);
        var day = new DateOnly(2030, 6, 10);

        var refused = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            scope
                .ServiceProvider.GetRequiredService<AbsenceReportingWriter>()
                .RecordAsync(
                    new(
                        Guid.NewGuid(),
                        Guid.NewGuid(),
                        AbsenceKind.Leave,
                        AbsenceStatus.Pending,
                        new(day, day, null),
                        true,
                        1
                    ),
                    transaction,
                    Token
                )
        );
        Assert.StartsWith("Adopt only an open RLS transaction", refused.Message);
    }

    private static async Task AssertRefusedAsync(DbContext db, string message)
    {
        var asynchronous = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            db.SaveChangesAsync(Token)
        );
        Assert.Equal(message, asynchronous.Message);
        var synchronous = Assert.Throws<InvalidOperationException>(() => db.SaveChanges());
        Assert.Equal(message, synchronous.Message);
    }

    private static T Uninitialized<T>() => (T)RuntimeHelpers.GetUninitializedObject(typeof(T));

    // The guards read the owner alone, so a row carries only its keys and the foreign owner.
    private static void AddRow(DbContext db, IEntityType type, string owner, object value)
    {
        var entry = db.Entry(RuntimeHelpers.GetUninitializedObject(type.ClrType));
        foreach (var key in type.GetKeys().SelectMany(key => key.Properties))
            if (key.ClrType == typeof(string))
                entry.Property(key.Name).CurrentValue = Guid.NewGuid().ToString("D");
            else if (key.ClrType == typeof(Guid))
                entry.Property(key.Name).CurrentValue = Guid.NewGuid();

        entry.Property(owner).CurrentValue = value;
        entry.State = EntityState.Added;
    }

    private static void Stage(DbContext db)
    {
        var audit = Activator.CreateInstance(
            typeof(EfAudit<>).MakeGenericType(db.GetType()),
            db,
            1024
        )!;
        var entry = new AuditEntry(
            Guid.NewGuid(),
            DateTimeOffset.UtcNow,
            new ActorContext(Actor.Human(new ActorId(Guid.NewGuid().ToString("D")))),
            "tests",
            "guard.checked",
            "guard",
            null,
            1,
            JsonSerializer.SerializeToElement(new { })
        );
        audit.GetType().GetMethod(nameof(EfAudit<DbContext>.Stage))!.Invoke(audit, [entry]);
    }

    private HostServices Host(string host)
    {
        if (host == Customer)
            return new(fixture.Application.Services, null);

        if (host == Worker)
        {
            var delivery = fixture.DeliveryServices();
            return new(delivery, delivery);
        }

        var application = new OperatorApplication(fixture.OperatorConnectionString);
        return new(application.Services, application);
    }

    private sealed record HostServices(IServiceProvider Services, IAsyncDisposable? Owned)
        : IAsyncDisposable
    {
        internal AsyncServiceScope CreateScope()
        {
            var scope = Services.CreateAsyncScope();
            scope
                .ServiceProvider.GetService<TenantContextAccessor>()
                ?.Initialize(TenantContext.ForTenant(new TenantId(Guid.NewGuid().ToString("D"))));
            return scope;
        }

        public ValueTask DisposeAsync() => Owned?.DisposeAsync() ?? ValueTask.CompletedTask;
    }
}
