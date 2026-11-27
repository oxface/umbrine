using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;

namespace Umbrine.IntegrationTests;

internal static class WorkflowNoticeAssertions
{
    internal static async Task<IReadOnlyList<WorkflowNotice>> ListWorkflowNoticesAsync(
        IServiceProvider services,
        string kindPrefix,
        CancellationToken cancellationToken
    )
    {
        var notices = new List<WorkflowNotice>();
        foreach (var source in services.GetServices<IWorkflowNoticeSource>())
            notices.AddRange(
                (await source.ListCurrentAsync(cancellationToken)).Where(item =>
                    item.Key.Kind.StartsWith(kindPrefix, StringComparison.Ordinal)
                )
            );

        return notices;
    }
}
