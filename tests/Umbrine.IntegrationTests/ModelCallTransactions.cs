using System.Collections.Concurrent;

namespace Umbrine.IntegrationTests;

/// <summary>Counts the customer login's open transactions during each model call of a test.</summary>
/// <remarks>Each assertion covers the calls since the previous one and fails when there were none.</remarks>
internal sealed class ModelCallTransactions : IDisposable
{
    private readonly FoundationFixture fixture;
    private readonly ConcurrentQueue<long> openDuringCalls = new();

    internal ModelCallTransactions(FoundationFixture fixture)
    {
        this.fixture = fixture;
        fixture.InferenceClients.BeforeResponse = async cancellationToken =>
            openDuringCalls.Enqueue(
                await fixture.CountOpenCustomerTransactionsAsync(cancellationToken)
            );
    }

    internal void AssertNoneOpen() => AssertEachCallSaw(0);

    /// <summary>
    /// For the Growth and Hiring assistants, which keep their own transaction across the model call
    /// by the decision of ADR 0011. A second open transaction fails as well.
    /// </summary>
    internal void AssertOnlyTheAssistantsOwnOpen() => AssertEachCallSaw(1);

    private void AssertEachCallSaw(long expected)
    {
        var counts = new List<long>();
        while (openDuringCalls.TryDequeue(out var count))
            counts.Add(count);

        Assert.NotEmpty(counts);
        Assert.All(counts, count => Assert.Equal(expected, count));
    }

    public void Dispose() => fixture.InferenceClients.BeforeResponse = null;
}
