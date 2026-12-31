using Microsoft.Extensions.AI;
using Umbrine.Inference.Allowance;
using Umbrine.InferenceEvals;

namespace Umbrine.InferenceTests;

public sealed class AllowanceChatClientTests
{
    [Theory]
    [InlineData(false, 512000, true)]
    [InlineData(true, 512000, true)]
    [InlineData(false, 2097152, false)]
    [InlineData(true, 2097152, false)]
    public async Task AllowanceChatClient_EncodedMessageSize_AdmitsExpandedContextWithinTransportCap(
        bool streaming,
        int characters,
        bool admitted
    )
    {
        using var transport = FixtureChatClient.From("done");
        var allowance = new RecordingAllowance();
        using var client = new AllowanceChatClient(transport, allowance, Guid.NewGuid());
        ChatMessage[] messages = [new(ChatRole.User, new string('a', characters))];
        var cancellationToken = TestContext.Current.CancellationToken;

        async Task InvokeAsync()
        {
            if (streaming)
            {
                await foreach (
                    var _ in client.GetStreamingResponseAsync(
                        messages,
                        cancellationToken: cancellationToken
                    )
                ) { }
            }
            else
                await client.GetResponseAsync(messages, cancellationToken: cancellationToken);
        }

        if (admitted)
        {
            await InvokeAsync();
            Assert.True(Assert.Single(allowance.Reservations) > characters);
            Assert.Single(transport.Options);
        }
        else
        {
            var error = await Assert.ThrowsAsync<InferenceAllowanceException>(InvokeAsync);
            Assert.Equal("inference.input-too-large", error.Code);
            Assert.Empty(allowance.Reservations);
            Assert.Empty(transport.Options);
        }
    }

    private sealed class RecordingAllowance : IInferenceAllowance
    {
        internal List<long> Reservations { get; } = [];

        public Task<bool> IsConfiguredAsync(Guid organization, CancellationToken token) =>
            Task.FromResult(true);

        public Task ReserveAsync(Guid organization, long tokens, CancellationToken token)
        {
            Reservations.Add(tokens);
            return Task.CompletedTask;
        }
    }
}
