using Umbrine.Projects.Contracts;

namespace Umbrine.Projects.Catalogue;

internal sealed class ProjectDefinition : IDepartmentOwnedRecord
{
    private ProjectDefinition() { }

    public Guid OrganizationId { get; private init; }
    public Guid Id { get; private init; }
    public string Name { get; private set; } = "";
    public string? ImportSourceKey { get; private init; }
    public Guid? CustomerAccountId { get; private init; }
    public Guid? TimeReportReviewerPersonId { get; private set; }
    public Guid? TimeReportSubstituteReviewerPersonId { get; private set; }
    public Guid? TimeReportReviewerReadmissionId { get; private set; }
    public Guid? TimeReportSubstituteReviewerReadmissionId { get; private set; }
    public Guid? TimeReportReviewerDesignationId { get; private set; }
    public Guid? ManagerPersonId { get; private set; }
    public Guid? OvertimeApproverPersonId { get; private set; }
    public Guid? OvertimeApproverReadmissionId { get; private set; }
    public Guid? OvertimeApproverDesignationId { get; private set; }
    public ProjectStatus Status { get; private set; } = ProjectStatus.Active;
    public DateOnly? EndedOn { get; private set; }
    public string? CancellationReason { get; private set; }
    public long ArticlesRevision { get; private set; }
    public Guid? OwningDepartmentId { get; private set; }
    public long OwnershipVersion { get; private set; }

    DepartmentOwnership IDepartmentOwnedRecord.Ownership =>
        new(OwningDepartmentId, OwnershipVersion);

    void IDepartmentOwnedRecord.TransferDepartment(ChangeDepartmentOwnership request)
    {
        var next = new DepartmentOwnership(OwningDepartmentId, OwnershipVersion).Transfer(request);
        OwningDepartmentId = next.DepartmentId;
        OwnershipVersion = next.Version;
    }

    private readonly List<ReportingArticle> articles = [];
    public IReadOnlyList<ReportingArticle> Articles => articles.AsReadOnly();

    internal static ProjectDefinition Create(
        Guid organizationId,
        Guid id,
        string? name,
        Guid? customerAccountId,
        string? importSourceKey = null
    ) =>
        new()
        {
            OrganizationId = organizationId,
            Id = id,
            ImportSourceKey = importSourceKey,
            Name = ProjectLabels.Require(name, "projects.project.name-invalid"),
            CustomerAccountId = customerAccountId,
        };

    internal void EnsureActive()
    {
        if (Status != ProjectStatus.Active)
            throw new ProjectValidationException("projects.project.ended");
    }

    internal void Complete(DateOnly endsOn) => End(ProjectStatus.Completed, endsOn, null);

    internal void Cancel(DateOnly endsOn, string? reason)
    {
        var detail = reason?.Trim();
        if (detail is null || detail.Length is 0 or > 500)
            throw new ProjectValidationException("projects.project.cancellation-reason-invalid");

        End(ProjectStatus.Cancelled, endsOn, detail);
    }

    private void End(ProjectStatus status, DateOnly endsOn, string? reason)
    {
        EnsureActive();
        EnsureValidEndDate(endsOn);
        Status = status;
        EndedOn = endsOn;
        CancellationReason = reason;
    }

    internal static void EnsureValidEndDate(DateOnly endsOn)
    {
        if (endsOn == default)
            throw new ProjectValidationException("projects.project.end-date-invalid");
    }

    internal bool Rename(string name, string expectedName)
    {
        var next = ProjectLabels.Require(name, "projects.project.name-invalid");
        if (Name == next)
            return false;

        if (Name != expectedName)
            throw new ProjectNameConflictException();

        Name = next;
        return true;
    }

    internal ReportingArticle AddArticle(string name)
    {
        var label = ProjectLabels.Require(name, "projects.article.name-invalid");
        EnsureUniqueArticleName(label);

        var article = ReportingArticle.Create(OrganizationId, Id, label);
        articles.Add(article);
        ArticlesRevision++;
        return article;
    }

    internal (ReportingArticle Article, bool Changed) RenameArticle(
        Guid articleId,
        string name,
        string expectedName
    )
    {
        var article = articles.SingleOrDefault(item => item.Id == articleId)
            ?? throw new ProjectNotFoundException();
        var next = ProjectLabels.Require(name, "projects.article.name-invalid");
        if (article.Name == next)
            return (article, false);

        if (article.Name != expectedName)
            throw new ProjectArticleConflictException();

        EnsureUniqueArticleName(next, articleId);
        article.Rename(next);
        ArticlesRevision++;
        return (article, true);
    }

    internal ProjectTimeReportReviewer Reviewers() =>
        new(TimeReportReviewerPersonId, TimeReportSubstituteReviewerPersonId);

    internal static void ValidateTimeReportReviewers(ProjectTimeReportReviewer reviewers)
    {
        if (reviewers.SubstitutePersonId is not { } substitute)
            return;

        if (reviewers.PersonId is null)
            throw new ProjectValidationException("projects.reviewer.primary-required");

        if (reviewers.PersonId == substitute)
            throw new ProjectValidationException("projects.reviewer.duplicate");
    }

    internal bool ConfigureTimeReportReviewers(
        ProjectTimeReportReviewer next,
        ProjectTimeReportReviewer expected,
        Guid? reviewerReadmissionId,
        Guid? substituteReadmissionId,
        Guid designationId
    )
    {
        ValidateTimeReportReviewers(next);

        var current = Reviewers();
        if (
            current == next
            && TimeReportReviewerReadmissionId == reviewerReadmissionId
            && TimeReportSubstituteReviewerReadmissionId == substituteReadmissionId
        )
            return false;

        if (current != expected)
            throw new ProjectReviewerConflictException();

        TimeReportReviewerReadmissionId = reviewerReadmissionId;
        TimeReportSubstituteReviewerReadmissionId = substituteReadmissionId;
        TimeReportReviewerPersonId = next.PersonId;
        TimeReportSubstituteReviewerPersonId = next.SubstitutePersonId;
        TimeReportReviewerDesignationId = designationId;
        return true;
    }

    internal bool ConfigureManager(Guid? next, Guid? expected)
    {
        if (ManagerPersonId == next)
            return false;
        if (ManagerPersonId != expected)
            throw new ProjectManagerConflictException();

        ManagerPersonId = next;
        return true;
    }

    internal bool ConfigureOvertimeApprover(
        Guid? next,
        Guid? expected,
        Guid? readmissionId,
        Guid designationId
    )
    {
        if (OvertimeApproverPersonId == next && OvertimeApproverReadmissionId == readmissionId)
            return false;

        if (OvertimeApproverPersonId != expected)
            throw new ProjectOvertimeApproverConflictException();

        OvertimeApproverPersonId = next;
        OvertimeApproverReadmissionId = readmissionId;
        OvertimeApproverDesignationId = designationId;
        return true;
    }

    private void EnsureUniqueArticleName(string name, Guid? exceptArticleId = null)
    {
        if (
            articles.Any(article =>
                article.Id != exceptArticleId
                && StringComparer.OrdinalIgnoreCase.Equals(article.Name, name)
            )
        )
            throw new ProjectValidationException("projects.article.duplicate-name");
    }
}
