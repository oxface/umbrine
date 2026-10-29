namespace Umbrine.Hiring.Contracts.Criteria;

public sealed record CriterionScaleDefaults(long Version, IReadOnlyList<RatingScaleLevel> Levels);

public sealed record SaveCriterionScaleDefaults(
    long ExpectedVersion,
    IReadOnlyList<RatingScaleLevel> Levels
);

public interface ICriterionDefaults
{
    Task<CriterionScaleDefaults> GetAsync(CancellationToken token);
    Task<CriterionScaleDefaults> SaveAsync(
        SaveCriterionScaleDefaults request,
        CancellationToken token
    );
}
