using Umbrine.Personnel.Contracts;
using Umbrine.Projects.Contracts;

namespace Umbrine.Projects.ExpertRequests;

internal sealed class ExpertInterest
{
    private ExpertInterest() { }

    internal Guid OrganizationId { get; private set; }
    internal Guid Id { get; private set; }
    internal Guid RequestId { get; private set; }
    internal Guid PersonId { get; private set; }
    internal Guid UserId { get; private set; }
    internal string DisplayName { get; private set; } = null!;
    internal string? Note { get; private set; }
    internal ExpertInterestStatus Status { get; private set; }

    internal static ExpertInterest Express(
        Guid organizationId,
        Guid requestId,
        PersonnelDirectoryEntry person,
        string? note
    )
    {
        var trimmed = note?.Trim();
        if (trimmed is { Length: > 1000 })
            throw new ProjectValidationException("projects.experts.interest-note-invalid");

        return new()
        {
            OrganizationId = organizationId,
            Id = Guid.CreateVersion7(),
            RequestId = requestId,
            PersonId = person.Id,
            UserId = person.UserId!.Value,
            DisplayName = person.DisplayName,
            Note = string.IsNullOrEmpty(trimmed) ? null : trimmed,
            Status = ExpertInterestStatus.Interested,
        };
    }

    internal void Withdraw() => Respond(ExpertInterestStatus.Withdrawn);

    internal void Select() => Respond(ExpertInterestStatus.Selected);

    private void Respond(ExpertInterestStatus status)
    {
        if (Status != ExpertInterestStatus.Interested)
            throw new ExpertRequestConflictException();

        Status = status;
    }
}
