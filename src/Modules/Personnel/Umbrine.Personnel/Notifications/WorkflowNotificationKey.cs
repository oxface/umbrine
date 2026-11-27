namespace Umbrine.Personnel.Notifications;

internal readonly record struct WorkflowNotificationKey(
    Guid SubjectId,
    string Kind,
    long Occurrence
);
