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
    public async Task Unit_WorkflowEmail_ClaimedNotice_RechecksOnlyItsKeyThroughTheSourceSeam()
    {
        var recipient = await fixture.Account(Guid.NewGuid().ToString());
        await using var global = fixture.Services(recipient.Id, null);
        var organization = await global
            .GetRequiredService<IOrganizationAccess>()
            .CreateAsync("Workflow keyed recheck", Token);
        await using var scope = fixture.Services(recipient.Id, organization.Id);
        var receipts = scope.GetRequiredService<IWorkflowNoticeReceipts>();

        var kept = Notice(HandbookNoticeKinds.Published, 1);
        var withdrawn = Notice(ExpertNoticeKinds.Invited, 2);
        var replaced = Notice(ExpertNoticeKinds.Accepted, 3);
        var moved = Notice(ExpertNoticeKinds.Declined, 4);
        var source = new KeyedSource(kept, withdrawn, replaced, moved)
        {
            // Another occurrence of the subject is not a match.
            Current =
            {
                [replaced.Key] = replaced with { Key = replaced.Key with { Occurrence = 9 } },
                // Activity before the email start stays in-app after the recheck.
                [moved.Key] = moved with
                {
                    ActivityAt = DateTimeOffset.UnixEpoch.AddDays(-1),
                },
            },
        };
        source.Current.Remove(withdrawn.Key);
        var sent = new List<string>();

        await new WorkflowNotices([source], receipts, new CapturingLogger()).DeliverAsync(
            (_, _, subject, _, _) =>
            {
                sent.Add(subject);

                return Task.FromResult(true);
            },
            Options(),
            new(organization.Id, organization.Slug, organization.Name),
            recipient.Id,
            new FixedAudience(new("workflow-keyed@example.test", DateTimeOffset.UnixEpoch)),
            Token
        );

        Assert.Equal([WorkflowNotices.SubjectFor(kept.Key.Kind)!], sent);
        Assert.Equal(1, source.Lists);
        Assert.Equal(
            [kept.Key, withdrawn.Key, replaced.Key, moved.Key],
            source.Rechecked.ToArray()
        );
        var stored = await receipts.ListCurrentAsync(
            [
                kept.Key.SubjectId,
                withdrawn.Key.SubjectId,
                replaced.Key.SubjectId,
                moved.Key.SubjectId,
            ],
            Token
        );
        Assert.Equal(kept.Key, Assert.Single(stored, receipt => receipt.WasEmailed).Key);
    }

    [Fact]
    public async Task Unit_WorkflowEmail_SourceWithoutKeyedRecheck_ListsAgainForEachClaim()
    {
        var recipient = await fixture.Account(Guid.NewGuid().ToString());
        await using var global = fixture.Services(recipient.Id, null);
        var organization = await global
            .GetRequiredService<IOrganizationAccess>()
            .CreateAsync("Workflow fallback recheck", Token);
        await using var scope = fixture.Services(recipient.Id, organization.Id);
        var receipts = scope.GetRequiredService<IWorkflowNoticeReceipts>();
        var first = Notice(HandbookNoticeKinds.Published, 1);
        var second = Notice(ExpertNoticeKinds.Invited, 2);
        var source = new FixedSource(first, second);
        var sent = new List<string>();

        await new WorkflowNotices([source], receipts, new CapturingLogger()).DeliverAsync(
            (_, _, subject, _, _) =>
            {
                sent.Add(subject);

                return Task.FromResult(true);
            },
            Options(),
            new(organization.Id, organization.Slug, organization.Name),
            recipient.Id,
            new FixedAudience(new("workflow-fallback@example.test", DateTimeOffset.UnixEpoch)),
            Token
        );

        Assert.Equal(2, sent.Count);
        Assert.Equal(3, source.Lists);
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
        public int Lists { get; private set; }

        public Task<IReadOnlyList<WorkflowNotice>> ListCurrentAsync(
            CancellationToken cancellationToken
        )
        {
            Lists++;

            return Task.FromResult<IReadOnlyList<WorkflowNotice>>(notices);
        }
    }

    private sealed class KeyedSource(params WorkflowNotice[] notices) : IWorkflowNoticeSource
    {
        public Dictionary<WorkflowNoticeKey, WorkflowNotice> Current { get; } =
            notices.ToDictionary(notice => notice.Key);

        public int Lists { get; private set; }

        public List<WorkflowNoticeKey> Rechecked { get; } = [];

        private readonly WorkflowNotice[] listed = notices;

        public Task<IReadOnlyList<WorkflowNotice>> ListCurrentAsync(
            CancellationToken cancellationToken
        )
        {
            Lists++;

            return Task.FromResult<IReadOnlyList<WorkflowNotice>>(listed);
        }

        public Task<WorkflowNotice?> FindCurrentAsync(
            WorkflowNoticeKey key,
            CancellationToken cancellationToken
        )
        {
            Rechecked.Add(key);

            return Task.FromResult(Current.GetValueOrDefault(key));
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
