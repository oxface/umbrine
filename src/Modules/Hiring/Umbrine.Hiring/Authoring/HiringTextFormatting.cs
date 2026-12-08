using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;
using Umbrine.Contracts;
using Umbrine.Hiring.Candidates;
using Umbrine.Hiring.Considerations;
using Umbrine.Hiring.Contracts.Authoring;
using Umbrine.Hiring.Contracts.Candidates;
using Umbrine.Hiring.Contracts.Considerations;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.Openings;
using Umbrine.Hiring.Openings;
using Umbrine.Hiring.Persistence;
using Umbrine.Inference;
using Umbrine.Inference.Allowance;
using Umbrine.Inference.TextFormatting;

namespace Umbrine.Hiring.Authoring;

internal sealed partial class HiringTextFormatting(
    HiringDbContext db,
    CandidateAuthorization candidates,
    OpeningAuthorization openings,
    IInferenceChatClients clients,
    IInferenceAllowance allowance,
    ILogger<HiringTextFormatting> logger
) : IHiringTextFormatting
{
    public async Task<FormattedText> FormatCandidateTextAsync(
        string candidateSlug,
        TextFormattingRequest request,
        CancellationToken cancellationToken
    )
    {
        await EnsureCanFormatCandidateAsync(candidateSlug, cancellationToken);
        var proposal = await GenerateProposalAsync(request, cancellationToken);
        await EnsureCanFormatCandidateAsync(candidateSlug, cancellationToken);
        return proposal;
    }

    private async Task EnsureCanFormatCandidateAsync(
        string candidateSlug,
        CancellationToken cancellationToken
    )
    {
        await candidates.EnsureCanMaintainCandidatesAsync(cancellationToken);
        var archived = await db
            .Candidates.AsNoTracking()
            .Where(x => x.Slug == candidateSlug)
            .Select(x => (bool?)x.IsArchived)
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw new CandidateNotFoundException();
        if (archived)
            throw new HiringConflictException();
    }

    public async Task<FormattedText> FormatConsiderationTextAsync(
        string considerationSlug,
        TextFormattingRequest request,
        CancellationToken cancellationToken
    )
    {
        await EnsureCanFormatConsiderationAsync(considerationSlug, cancellationToken);
        var proposal = await GenerateProposalAsync(request, cancellationToken);
        await EnsureCanFormatConsiderationAsync(considerationSlug, cancellationToken);
        return proposal;
    }

    public async Task<FormattedText> FormatOpeningTextAsync(
        string openingSlug,
        TextFormattingRequest request,
        CancellationToken cancellationToken
    )
    {
        await EnsureCanFormatOpeningAsync(openingSlug, cancellationToken);
        var proposal = await GenerateProposalAsync(request, cancellationToken);
        await EnsureCanFormatOpeningAsync(openingSlug, cancellationToken);
        return proposal;
    }

    private async Task EnsureCanFormatConsiderationAsync(
        string slug,
        CancellationToken cancellationToken
    )
    {
        await candidates.EnsureCanMaintainConsiderationsAsync(cancellationToken);
        await openings.EnsureCanViewOpeningsAsync(cancellationToken);
        var visible = ConsiderationQueries.Visible(
            db,
            candidates.CurrentUserId,
            await candidates.CanViewAllConsiderationsAsync(cancellationToken)
        );
        var archived = await visible
            .Where(x => x.Slug == slug)
            .Select(x => (bool?)x.IsArchived)
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw new ConsiderationNotFoundException();
        if (archived)
            throw new HiringConflictException();
    }

    private async Task EnsureCanFormatOpeningAsync(string slug, CancellationToken cancellationToken)
    {
        await openings.EnsureCanMaintainOpeningsAsync(cancellationToken);
        if (!await OpeningsQueries.ForSlug(db, slug).AnyAsync(cancellationToken))
            throw new OpeningNotFoundException();
    }

    private async Task<FormattedText> GenerateProposalAsync(
        TextFormattingRequest request,
        CancellationToken cancellationToken
    )
    {
        try
        {
            TextFormattingAgent.CreateMessage(request);
        }
        catch (ArgumentException)
        {
            throw new HiringValidationException("text-formatting.input-invalid");
        }

        if (
            !clients.IsAvailable
            || !await allowance.IsConfiguredAsync(db.RequiredOrganization, cancellationToken)
        )
            throw new AuthoringUnavailableException("inference.unavailable");

        using var client = new AllowanceChatClient(
            clients.Create(TextFormattingAgent.DefaultModel),
            allowance,
            db.RequiredOrganization
        );
        var deployment = client.GetService<ChatClientMetadata>()?.DefaultModelId
            ?? TextFormattingAgent.DefaultModel;
        try
        {
            var response = await TextFormattingAgent.RunAsync(
                client,
                deployment,
                request,
                cancellationToken: cancellationToken
            );
            return response.Result;
        }
        catch (InferenceAllowanceException)
        {
            throw;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception error)
        {
            LogFormattingFailure(logger, error.GetType().Name);
            throw new AuthoringUnavailableException("inference.failed");
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Text formatting failed with {ErrorType}")]
    private static partial void LogFormattingFailure(ILogger logger, string errorType);
}
