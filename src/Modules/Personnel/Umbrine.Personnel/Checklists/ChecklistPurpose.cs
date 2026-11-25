using Umbrine.Personnel.Contracts;

namespace Umbrine.Personnel.Checklists;

internal enum ChecklistPurpose
{
    Onboarding = 1,
    Offboarding = 2,
}

internal static class ChecklistPurposeRules
{
    internal static bool Supports(this ChecklistPurpose purpose, ChecklistActivityKind kind) =>
        kind == ChecklistActivityKind.External
        || (purpose == ChecklistPurpose.Onboarding && kind == ChecklistActivityKind.DirectManager);

    internal static DateOnly? Anchor(
        this ChecklistPurpose purpose,
        DateOnly startsOn,
        DateOnly? endsOn
    ) =>
        purpose == ChecklistPurpose.Offboarding ? endsOn
        : endsOn is null ? startsOn
        : null;

    internal static string ManagePermission(this ChecklistPurpose purpose) =>
        purpose == ChecklistPurpose.Offboarding
            ? OffboardingPermissions.Manage
            : OnboardingPermissions.Manage;

    internal static string PresetPermission(this ChecklistPurpose purpose) =>
        purpose == ChecklistPurpose.Offboarding
            ? OffboardingPermissions.MaintainPresets
            : OnboardingPermissions.MaintainPresets;

    internal static string AuditPrefix(this ChecklistPurpose purpose) =>
        purpose == ChecklistPurpose.Offboarding ? "offboarding" : "onboarding";
}
