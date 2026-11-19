using Umbrine.Personnel.Contracts;

namespace Umbrine.Personnel.Probation;

internal static class ProbationRules
{
    internal static string RequireText(string value, int maxLength, string code)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length > maxLength)
            throw new PersonnelValidationException(code);

        return value.Trim();
    }

    internal static void ValidateDate(DateOnly date)
    {
        if (date.Year is < 1900 or > 9990)
            throw new PersonnelValidationException("personnel.probation.date-invalid");
    }

    internal static void ValidatePlan(ProbationPlan plan, int durationDays)
    {
        const string code = "personnel.probation.plan-invalid";
        if (plan is null || plan.CheckIns is null || plan.Review?.Stages is null)
            throw new PersonnelValidationException(code);

        RequireText(plan.Expectations, 8000, code);
        var review = plan.Review;
        if (
            durationDays < 1
            || review.PreparationLeadDays < 0
            || review.PreparationLeadDays >= durationDays
            || review.PreparationLeadDays > 730
            || review.DueOffsetDays is < -730 or > 730
            || review.DueOffsetDays <= -durationDays
            || !Enum.IsDefined(review.Scope)
            || (
                review.Scope == ProbationReviewScope.FullRoleProfile
                    ? string.IsNullOrWhiteSpace(review.ProfileSlug)
                        || review.ProfileRevision is null or < 1
                    : review.ProfileSlug is not null || review.ProfileRevision is not null
            )
            || plan.CheckIns.Count > 24
            || plan.CheckIns.Any(x =>
                x is null
                || string.IsNullOrWhiteSpace(x.Name)
                || x.Name.Length > 160
                || x.Day < 1
                || x.Day > durationDays
            )
            || review.Stages.Count is < 1 or > 24
            || review.Stages.Any(x =>
                x is null
                || string.IsNullOrWhiteSpace(x.Name)
                || x.Name.Length > 160
                || !Enum.IsDefined(x.Role)
            )
            || review.Stages.Count(x => x.Role != ProbationStageRole.Mentor) > 1
        )
            throw new PersonnelValidationException(code);
    }

    internal static bool SameReviewPlan(ProbationReviewPlan first, ProbationReviewPlan second) =>
        first == second with { Stages = first.Stages } && first.Stages.SequenceEqual(second.Stages);

    internal static string? ValidateEvidenceUrl(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        if (
            value.Length > 2048
            || !Uri.TryCreate(value.Trim(), UriKind.Absolute, out var url)
            || url.Scheme is not ("http" or "https")
            || !string.IsNullOrEmpty(url.UserInfo)
        )
            throw new PersonnelValidationException("personnel.probation.evidence-invalid");

        return url.AbsoluteUri;
    }
}
