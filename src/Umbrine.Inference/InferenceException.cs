namespace Umbrine.Inference;

public enum InferenceFailure
{
    Authentication = 1,
    RateLimited = 2,
    Provider = 3,
    Timeout = 4,
    Refused = 5,
    Incomplete = 6,
    InvalidOutput = 7,
    CallLimit = 8,
}

public sealed class InferenceException(InferenceFailure failure)
    : Exception($"Inference failed: {failure}.")
{
    public InferenceFailure Failure { get; } = failure;
}
