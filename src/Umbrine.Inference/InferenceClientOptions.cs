using Umbrine.Inference.Foundry;

namespace Umbrine.Inference;

// A class avoids generated record diagnostics that could include credentials.
public sealed class InferenceClientOptions
{
    public string Provider { get; set; } = "OpenAI";
    public OpenAIProviderOptions OpenAI { get; set; } = new();
    public FoundryOptions Foundry { get; set; } = new();

    public string ApiKey =>
        Provider switch
        {
            "OpenAI" => OpenAI.ApiKey,
            "Foundry" => Foundry.ApiKey,
            _ => throw new ArgumentException("Select OpenAI or Foundry for Inference:Provider."),
        };

    public Uri Endpoint =>
        Provider switch
        {
            "OpenAI" => new("https://api.openai.com/v1/"),
            "Foundry" => Foundry.ResolveEndpoints().OpenAI,
            _ => throw new ArgumentException("Select OpenAI or Foundry for Inference:Provider."),
        };

    public string Model(string model) =>
        Provider switch
        {
            "OpenAI" => OpenAI.Model(model),
            "Foundry" => Foundry.Deployment(model),
            _ => throw new ArgumentException("Select OpenAI or Foundry for Inference:Provider."),
        };
}

public sealed class OpenAIProviderOptions
{
    public string ApiKey { get; set; } = "";
    public string TerraModel { get; set; } = "gpt-6.1-terra";
    public string SolModel { get; set; } = "gpt-6.1-sol";

    public string Model(string model)
    {
        var configured = model switch
        {
            "gpt-6.1-terra" => TerraModel,
            "gpt-6.1-sol" => SolModel,
            _ => throw new ArgumentException("Select gpt-6.1-terra or gpt-6.1-sol."),
        };
        return !string.IsNullOrWhiteSpace(configured)
            ? configured.Trim()
            : throw new ArgumentException("Configure the selected OpenAI model name.");
    }
}
