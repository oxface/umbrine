using System.ClientModel;
using System.ClientModel.Primitives;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using OpenAI.Responses;

namespace Umbrine.Inference;

public static class InferenceChatClientFactory
{
    public static IChatClient Create(
        InferenceClientOptions options,
        string model,
        int timeoutSeconds = 900,
        HttpClient? transport = null
    )
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentException.ThrowIfNullOrWhiteSpace(options.ApiKey);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(timeoutSeconds);

#pragma warning disable OPENAI001, MAAI001
        var settings = new ResponsesClientOptions
        {
            Endpoint = options.Endpoint,
            RetryPolicy = new ClientRetryPolicy(maxRetries: 0),
            NetworkTimeout = TimeSpan.FromSeconds(timeoutSeconds),
        };
        if (transport is not null)
            settings.Transport = new HttpClientPipelineTransport(transport);

        var client = new ResponsesClient(new ApiKeyCredential(options.ApiKey), settings);
        return client.AsIChatClientWithStoredOutputDisabled(options.Model(model));
#pragma warning restore OPENAI001, MAAI001
    }
}
