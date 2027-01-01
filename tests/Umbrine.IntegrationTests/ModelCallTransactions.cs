using System.Collections.Concurrent;

namespace Umbrine.IntegrationTests;

/// <summary>Counts the customer login's open transactions during each model call of a test.</summary>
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

    internal void AssertNoneOpen()
    {
        Assert.NotEmpty(openDuringCalls);
        Assert.All(openDuringCalls, count => Assert.Equal(0, count));
    }

    public void Dispose() => fixture.InferenceClients.BeforeResponse = null;
}
