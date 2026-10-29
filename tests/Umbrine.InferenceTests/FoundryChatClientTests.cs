using System.ClientModel;
using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.AI;
using Umbrine.Inference.Foundry;

namespace Umbrine.InferenceTests;

public sealed class FoundryChatClientTests
{
    [Fact]
    public async Task FoundryChatClientFactory_CallerGenerationOptions_PreservesOptionsAndDisablesStorage()
    {
        using var handler = new ProviderHandler(HttpStatusCode.OK);
        using var http = new HttpClient(handler);
        using var client = FoundryChatClientFactory.Create(
            Options(),
            "gpt-6.1-terra",
            timeoutSeconds: 1800,
            transport: http
        );
        Assert.Equal("terra-deployment", client.GetService<ChatClientMetadata>()?.DefaultModelId);
        await client.GetResponseAsync(
            "Test",
            new ChatOptions
            {
                Temperature = 0.4f,
                Reasoning = new() { Effort = ReasoningEffort.High },
                MaxOutputTokens = 8192,
            },
            TestContext.Current.CancellationToken
        );

        using var body = JsonDocument.Parse(handler.Body!);
        Assert.False(body.RootElement.GetProperty("store").GetBoolean());
        Assert.Equal("terra-deployment", body.RootElement.GetProperty("model").GetString());
        Assert.Equal(0.4, body.RootElement.GetProperty("temperature").GetDouble(), precision: 5);
        Assert.Equal(
            "high",
            body.RootElement.GetProperty("reasoning").GetProperty("effort").GetString()
        );
        Assert.Equal(8192, body.RootElement.GetProperty("max_output_tokens").GetInt32());
        Assert.Equal(
            "https://sample-foundry.openai.azure.com/openai/v1/responses",
            handler.RequestUri!.AbsoluteUri
        );
    }

    [Fact]
    public async Task FoundryChatClientFactory_RateLimitedRequest_DoesNotRetry()
    {
        using var handler = new ProviderHandler(HttpStatusCode.TooManyRequests);
        using var http = new HttpClient(handler);
        using var client = FoundryChatClientFactory.Create(
            Options(),
            "gpt-6.1-terra",
            transport: http
        );
        var error = await Assert.ThrowsAsync<ClientResultException>(() =>
            client.GetResponseAsync(
                "Test",
                cancellationToken: TestContext.Current.CancellationToken
            )
        );
        Assert.Equal(429, error.Status);
        Assert.Equal(1, handler.Calls);
    }

    [Fact]
    public void FoundryOptions_DeploymentAlias_ResolvesIndependentlyOfEndpoint()
    {
        var options = Options();
        Assert.Equal("terra-deployment", options.Deployment("gpt-6.1-terra"));
        options.OpenAIEndpoint = "https://gateway.example.test/project/openai/v1/";
        Assert.Equal("/project/openai/v1/", options.ResolveEndpoints().OpenAI.AbsolutePath);
        options.TerraDeployment = "";
        Assert.Throws<ArgumentException>(() => options.Deployment("gpt-6.1-terra"));
    }

    [Theory]
    [InlineData("http://example.test/openai/v1/")]
    [InlineData("https://key:secret@example.test/openai/v1/")]
    [InlineData("https://example.test/openai/v1/?api-key=secret")]
    [InlineData("https://example.test/models")]
    public void FoundryOptions_InvalidEndpoint_RejectsConfiguration(string endpoint)
    {
        var options = Options();
        options.OpenAIEndpoint = endpoint;
        Assert.Throws<ArgumentException>(() => options.ResolveEndpoints());
    }

    private static FoundryOptions Options() =>
        new()
        {
            ResourceName = "sample-foundry",
            ApiKey = "TEST-CREDENTIAL",
            TerraDeployment = "terra-deployment",
            SolDeployment = "sol-deployment",
        };

    private sealed class ProviderHandler(HttpStatusCode status) : HttpMessageHandler
    {
        public Uri? RequestUri { get; private set; }
        public string? Body { get; private set; }
        public int Calls { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken
        )
        {
            Calls++;
            RequestUri = request.RequestUri;
            Body = await request.Content!.ReadAsStringAsync(cancellationToken);
            var content =
                status == HttpStatusCode.OK
                    ? """
                        {"id":"resp-test","object":"response","created_at":1,"status":"completed",
                         "model":"terra-deployment","output":[{"type":"message","id":"msg-test",
                         "role":"assistant","status":"completed","content":[{"type":"output_text",
                         "text":"Test response","annotations":[]}]}]}
                        """
                    : """{"error":{"message":"Synthetic provider failure"}}""";
            return new HttpResponseMessage(status)
            {
                Content = new StringContent(content, Encoding.UTF8, "application/json"),
            };
        }
    }
}
