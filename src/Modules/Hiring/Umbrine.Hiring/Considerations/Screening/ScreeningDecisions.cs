using System.Data;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Umbrine.Hiring.Candidates;
using Umbrine.Hiring.Considerations.Briefs;
using Umbrine.Hiring.Contracts.Considerations.Briefs;
using Umbrine.Hiring.Contracts.Considerations.Screening;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Persistence;

namespace Umbrine.Hiring.Considerations.Screening;

internal sealed class ScreeningDecisions(
    HiringDbContext db,
    CandidateAuthorization authorization,
    CandidateBriefService briefs,
    CandidateAudit audit,
    TimeProvider clock
) : IScreeningDecisions, IPipelineScreeningRead
{
    public async Task<ScreeningReview> GetAsync(
        string considerationSlug,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanViewConsiderationsAsync(cancellationToken);
        var row = await GetVisibleAsync(considerationSlug, cancellationToken);
        return ToReview(row, await briefs.GetAsync(considerationSlug, cancellationToken));
    }

    public async Task<ScreeningReview> GetForCoordinatorAsync(
        string considerationSlug,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanViewConsiderationsAsync(cancellationToken);
        var row = await ConsiderationQueries.GetRequiredAsync(
            db,
            ConsiderationQueries.VisibleToCoordinator,
            considerationSlug,
            authorization.CurrentUserId,
            await authorization.CanViewAllConsiderationsAsync(cancellationToken),
            cancellationToken
        );
        return ToReview(
            row,
            await briefs.GetForCoordinatorAsync(considerationSlug, cancellationToken)
        );
    }

    public async Task<ScreeningReview> RecordAsync(
        string considerationSlug,
        RecordScreeningDecision request,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanDecideConsiderationsAsync(cancellationToken);
        // Prove case/source visibility before acquiring source locks.
        await GetAsync(considerationSlug, cancellationToken);
        db.ChangeTracker.Clear();

        try
        {
            await using var transaction = await db.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken
            );
            await ConsiderationQueries.LockContextAsync(db, considerationSlug, cancellationToken);
            var row = await GetVisibleAsync(considerationSlug, cancellationToken);
            var brief = await briefs.GetAsync(considerationSlug, cancellationToken);
            if (BasisVersion(brief) != request.ExpectedBasisVersion)
                throw new HiringConflictException();

            row.RecordScreeningDecision(
                request,
                authorization.CurrentUserId,
                clock.GetUtcNow(),
                brief.IsSourceChanged
            );

            var result = ToReview(row, brief);
            audit.Stage(
                "consideration",
                row.Id,
                "consideration.screening-decided",
                new
                {
                    ScreeningDecision = result.Decision,
                    Brief = brief.Content,
                    Sources = brief.Context,
                    Opening = brief.Opening,
                    CandidateVersion = brief.Candidate.Version,
                    SourceVersion = brief.SourceVersion,
                }
            );

            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return result;
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new HiringConflictException();
        }
        catch (Exception error)
            when (error.GetBaseException()
                    is PostgresException { SqlState: PostgresErrorCodes.SerializationFailure }
            )
        {
            throw new HiringConflictException();
        }
        finally
        {
            db.ChangeTracker.Clear();
        }
    }

    private async Task<Consideration> GetVisibleAsync(
        string slug,
        CancellationToken cancellationToken
    ) =>
        await ConsiderationQueries.GetRequiredAsync(
            db,
            slug,
            authorization.CurrentUserId,
            await authorization.CanViewAllConsiderationsAsync(cancellationToken),
            cancellationToken
        );

    private static string BasisVersion(CandidateBriefDetail brief) =>
        Convert.ToHexStringLower(
            SHA256.HashData(
                JsonSerializer.SerializeToUtf8Bytes(
                    new
                    {
                        brief.SourceVersion,
                        brief.Content,
                        brief.IsSourceChanged,
                    }
                )
            )
        );

    private static ScreeningReview ToReview(Consideration row, CandidateBriefDetail brief) =>
        new(
            row.Slug,
            row.Version,
            BasisVersion(brief),
            brief.SourceVersion,
            row.ScreeningDecision is not { } decision
                ? null
                : new(
                    decision.Outcome,
                    decision.Reason,
                    decision.DecidedBy,
                    decision.DecidedAt,
                    decision.ConsiderationVersion,
                    decision.BasisVersion,
                    decision.BriefSourceVersion,
                    decision.WasBriefStale
                ),
            row.ScreeningDecision is { } previous && previous.BasisVersion != BasisVersion(brief),
            brief.IsSourceChanged,
            row.BriefSourceVersion.Length > 0,
            row.IsArchived
        );
}
