namespace Umbrine.Personnel.Contracts;

public sealed record DraftChecklistActivities(
    string Instruction,
    long ExpectedCaseVersion,
    long ExpectedConversationVersion,
    bool StartFresh
);

public sealed record ChecklistDraftTurn(string Instruction, IReadOnlyList<string> Suggestions);

public sealed record ChecklistDraftConversation(
    long Version,
    long CaseVersion,
    IReadOnlyList<ChecklistDraftTurn> Turns
);

public sealed record ChecklistDraftAssistantWorkspace(
    bool IsConfigured,
    ChecklistDraftConversation? Conversation
);

/// <summary>Prepares private, editable suggestions for a checklist coordinated by the caller.</summary>
public interface IChecklistDraftAssistant
{
    /// <summary>Reads the caller's proposal for an editable onboarding or offboarding checklist.</summary>
    Task<ChecklistDraftAssistantWorkspace> GetAsync(
        string personSlug,
        ChecklistPurpose purpose,
        Guid? periodId,
        CancellationToken cancellationToken
    );

    /// <summary>Generates or refines suggestions while leaving the saved checklist intact.</summary>
    Task<ChecklistDraftAssistantWorkspace> SendAsync(
        string personSlug,
        ChecklistPurpose purpose,
        Guid? periodId,
        DraftChecklistActivities request,
        CancellationToken cancellationToken
    );
}

public sealed class ChecklistDraftUnavailableException : Exception;
