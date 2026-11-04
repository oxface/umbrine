namespace Umbrine.Inference.Foundry;

// Deliberately not a record: configuration diagnostics must not stringify the credential.
public sealed class FoundryOptions
{
    public string ResourceName { get; set; } = "";
    public string ResourceEndpoint { get; set; } = "";
    public string OpenAIEndpoint { get; set; } = "";
    public string ApiKey { get; set; } = "";
    public string TerraDeployment { get; set; } = "";
    public string SolDeployment { get; set; } = "";

    public FoundryEndpoints ResolveEndpoints()
    {
        var resource = ResourceName.Trim();
        if (
            resource.Length > 63
            || resource.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '-')
            || resource.StartsWith('-')
            || resource.EndsWith('-')
        )
            throw new ArgumentException("Foundry resource name must be a DNS label.");

        if (resource.Length == 0 && (ResourceEndpoint.Length == 0 || OpenAIEndpoint.Length == 0))
            throw new ArgumentException(
                "Configure Inference:Foundry:ResourceName or both endpoint overrides."
            );

        var root = Endpoint(ResourceEndpoint, $"https://{resource}.services.ai.azure.com/");
        var openAi = Endpoint(OpenAIEndpoint, $"https://{resource}.openai.azure.com/openai/v1/");
        if (!openAi.AbsolutePath.EndsWith("/openai/v1/", StringComparison.Ordinal))
            throw new ArgumentException(
                "Inference:Foundry:OpenAIEndpoint must end with /openai/v1/."
            );

        return new(root, openAi);
    }

    public string Deployment(string model) =>
        model switch
        {
            "gpt-6.1-terra" => Required(TerraDeployment),
            "gpt-6.1-sol" => Required(SolDeployment),
            _ => throw new ArgumentException("Select gpt-6.1-terra or gpt-6.1-sol."),
        };

    private static string Required(string value) =>
        !string.IsNullOrWhiteSpace(value)
            ? value.Trim()
            : throw new ArgumentException("Configure the selected Foundry model deployment name.");

    private static Uri Endpoint(string configured, string fallback)
    {
        if (
            !Uri.TryCreate(
                (configured.Length == 0 ? fallback : configured).TrimEnd('/') + "/",
                UriKind.Absolute,
                out var uri
            )
            || uri.Scheme != Uri.UriSchemeHttps
            || uri.UserInfo.Length != 0
            || uri.Query.Length != 0
            || uri.Fragment.Length != 0
        )
            throw new ArgumentException(
                "Foundry endpoints require HTTPS without credentials, query or fragment."
            );

        return uri;
    }
}

public sealed record FoundryEndpoints(Uri Resource, Uri OpenAI);
