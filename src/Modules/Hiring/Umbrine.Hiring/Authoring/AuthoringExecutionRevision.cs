namespace Umbrine.Hiring.Authoring;

/// <summary>Identifies the checkpoint contract and implementation/prompts used by an authoring operation.</summary>
/// <remarks>
/// Only CheckpointVersion controls recovery admission and persisted graph identity. Increment
/// ImplementationRevision for compatible code changes; agent PromptVersions track instructions
/// independently. Retain this metadata per transcript entry rather than overwriting earlier turns.
/// </remarks>
public sealed record AuthoringExecutionRevision(
    string CheckpointVersion,
    int ImplementationRevision,
    IReadOnlyList<string> PromptVersions
);
