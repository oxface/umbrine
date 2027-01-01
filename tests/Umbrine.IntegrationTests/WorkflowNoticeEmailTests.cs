using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Umbrine.Access.Contracts;
using Umbrine.Handbook.Pages;
using Umbrine.Projects.ExpertRequests;
using Umbrine.Server.Notifications;

namespace Umbrine.IntegrationTests;

[Collection("Foundation")]
public sealed class WorkflowNoticeEmailTests(FoundationFixture fixture)
{
    private const string UnmappedKind = "test.unmapped-kind";

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Unit_WorkflowEmail_UnmappedKind_SkipsOnlyThatNoticeWithoutALease()
    {
        var recipient = await fixture.Account(Guid.NewGuid().ToString());
        await using var global = fixture.Services(recipient.Id, null);
        var organization = await global
            .GetRequiredService<IOrganizationAccess>()
            .CreateAsync("Workflow email", Token);
        await using var scope = fixture.Services(recipient.Id, organization.Id);
        var receipts = scope.GetRequiredService<IWorkflowNoticeReceipts>();

        var unmapped = Notice(UnmappedKind, 1);
        var first = Notice(HandbookNoticeKinds.Published, 2);
        var second = Notice(ExpertNoticeKinds.Invited, 3);
        var logger = new CapturingLogger();
        var delivery = new WorkflowNotices(
            [new FixedSource(unmapped, first, second)],
            receipts,
            logger
        );
        var sent = new List<string>();
        Task<bool> Send(
            string deliveryId,
            string address,
            string subject,
            string text,
            CancellationToken cancellationToken
        )
        {
            sent.Add(subject);

            return Task.FromResult(true);
        }

        await delivery.DeliverAsync(
            Send,
            Options(),
            new(organization.Id, organization.Slug, organization.Name),
            recipient.Id,
            new FixedAudience(new("workflow-email@example.test", DateTimeOffset.UnixEpoch)),
            Token
        );

        Assert.Equal(
            [
                WorkflowNotices.SubjectFor(first.Key.Kind)!,
                WorkflowNotices.SubjectFor(second.Key.Kind)!,
            ],
            sent
        );
        var stored = await receipts.ListCurrentAsync(
            [unmapped.Key.SubjectId, first.Key.SubjectId, second.Key.SubjectId],
            Token
        );
        Assert.DoesNotContain(stored, receipt => receipt.Key == unmapped.Key);
        Assert.All(stored, receipt => Assert.True(receipt.WasEmailed, receipt.Key.Kind));
        Assert.Equal(2, stored.Count);
        Assert.NotNull(await receipts.ClaimEmailAsync(unmapped.Key, Token));

        var warning = Assert.Single(logger.Messages);
        Assert.Contains(UnmappedKind, warning);
        Assert.Contains(nameof(FixedSource), warning);
        Assert.DoesNotContain("workflow-email@example.test", warning);
    }

    [Fact]
    public async Task Unit_WorkflowEmail_SourceWithItsOwnCheck_IsAskedOnlyForEachClaimedKey()
    {
        await using var scenario = await StartAsync("Workflow email check");
        var kept = Notice(HandbookNoticeKinds.Published, 1);
        var cleared = Notice(ExpertNoticeKinds.Invited, 2);
        var source = new CheckingSource([kept, cleared], current: [kept]);

        Assert.Equal(
            [WorkflowNotices.SubjectFor(kept.Key.Kind)!],
            await scenario.DeliverAsync(source)
        );

        Assert.Equal(1, source.Listings);
        Assert.Equal([kept.Key, cleared.Key], source.Checked);
    }

    [Fact]
    public async Task Unit_WorkflowEmail_SourceWithoutItsOwnCheck_IsListedAgainForEachClaim()
    {
        await using var scenario = await StartAsync("Workflow email default check");
        var kept = Notice(HandbookNoticeKinds.Published, 1);
        var cleared = Notice(ExpertNoticeKinds.Invited, 2);
        var replaced = Notice(ExpertNoticeKinds.Accepted, 3);
        var another = replaced with { Key = replaced.Key with { Occurrence = 1 } };
        var source = new ListingSource([kept, cleared, replaced], [kept, another]);

        Assert.Equal(
            [WorkflowNotices.SubjectFor(kept.Key.Kind)!],
            await scenario.DeliverAsync(source)
        );

        Assert.Equal(4, source.Listings);
    }

    private async Task<DeliveryScenario> StartAsync(string name)
    {
        var recipient = await fixture.Account(Guid.NewGuid().ToString());
        await using var global = fixture.Services(recipient.Id, null);
        var organization = await global
            .GetRequiredService<IOrganizationAccess>()
            .CreateAsync(name, Token);

        return new(
            fixture.Services(recipient.Id, organization.Id),
            new(organization.Id, organization.Slug, organization.Name),
            recipient.Id
        );
    }

    private static WorkflowNotice Notice(string kind, int ordinal) =>
        new(
            new(kind, Guid.NewGuid()),
            DateTimeOffset.UnixEpoch.AddDays(ordinal),
            WorkflowNoticePortal.Employee,
            $"/notice/{ordinal}",
            $"Notice {ordinal}"
        );

    private static ReviewReminderEmailOptions Options() =>
        new() { EmployeeOrigin = "https://employee.example.test" };

    private sealed class FixedSource(params WorkflowNotice[] notices) : IWorkflowNoticeSource
    {
        public Task<IReadOnlyList<WorkflowNotice>> ListCurrentAsync(
            CancellationToken cancellationToken
        ) => Task.FromResult<IReadOnlyList<WorkflowNotice>>(notices);
    }

    private sealed record DeliveryScenario(
        ServiceProvider Services,
        NotificationOrganization Organization,
        Guid RecipientId
    ) : IAsyncDisposable
    {
        /// <summary>Returns the subjects of the emails sent for the source's notices.</summary>
        public async Task<string[]> DeliverAsync(IWorkflowNoticeSource source)
        {
            var sent = new List<string>();
            await new WorkflowNotices(
                [source],
                Services.GetRequiredService<IWorkflowNoticeReceipts>(),
                new CapturingLogger()
            ).DeliverAsync(
                (_, _, subject, _, _) =>
                {
                    sent.Add(subject);

                    return Task.FromResult(true);
                },
                Options(),
                Organization,
                RecipientId,
                new FixedAudience(new("workflow-email@example.test", DateTimeOffset.UnixEpoch)),
                Token
            );

            return [.. sent];
        }

        public ValueTask DisposeAsync() => Services.DisposeAsync();
    }

    /// <summary>Returns the first list once and the second one from then on.</summary>
    private sealed class ListingSource(WorkflowNotice[] first, WorkflowNotice[] next)
        : IWorkflowNoticeSource
    {
        public int Listings { get; private set; }

        public Task<IReadOnlyList<WorkflowNotice>> ListCurrentAsync(
            CancellationToken cancellationToken
        ) => Task.FromResult<IReadOnlyList<WorkflowNotice>>(Listings++ == 0 ? first : next);
    }

    private sealed class CheckingSource(WorkflowNotice[] listed, WorkflowNotice[] current)
        : IWorkflowNoticeSource
    {
        public int Listings { get; private set; }

        public List<WorkflowNoticeKey> Checked { get; } = [];

        public Task<IReadOnlyList<WorkflowNotice>> ListCurrentAsync(
            CancellationToken cancellationToken
        )
        {
            Listings++;

            return Task.FromResult<IReadOnlyList<WorkflowNotice>>(listed);
        }

        public Task<WorkflowNotice?> FindCurrentAsync(
            WorkflowNoticeKey key,
            CancellationToken cancellationToken
        )
        {
            Checked.Add(key);

            return Task.FromResult(current.SingleOrDefault(notice => notice.Key == key));
        }
    }

    private sealed class FixedAudience(NotificationEmailTarget target) : INotificationAudience
    {
        public Task<NotificationEmailTarget?> FindEmailTargetAsync(
            Guid organizationId,
            Guid userId,
            CancellationToken cancellationToken
        ) => Task.FromResult<NotificationEmailTarget?>(target);

        public Task RecordVerifiedEmailAsync(
            Guid userId,
            string? verifiedEmail,
            CancellationToken cancellationToken
        ) => throw new NotSupportedException();

        public Task<IReadOnlyList<NotificationOrganization>> ListOrganizationsAsync(
            Guid afterId,
            int limit,
            CancellationToken cancellationToken
        ) => throw new NotSupportedException();

        public Task<IReadOnlyList<NotificationRecipient>> ListRecipientsAsync(
            Guid organizationId,
            Guid afterUserId,
            int limit,
            CancellationToken cancellationToken
        ) => throw new NotSupportedException();
    }

    private sealed class CapturingLogger : ILogger<WorkflowNotices>
    {
        public List<string> Messages { get; } = [];

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => NullScope.Instance;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter
        )
        {
            if (logLevel == LogLevel.Warning)
                Messages.Add(formatter(state, exception));
        }

        private sealed class NullScope : IDisposable
        {
            public static readonly NullScope Instance = new();

            public void Dispose() { }
        }
    }
}
