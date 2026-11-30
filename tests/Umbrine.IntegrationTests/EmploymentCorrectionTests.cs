using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;
using Umbrine.Contracts;
using Umbrine.Personnel.Contracts;

namespace Umbrine.IntegrationTests;

[Collection("Foundation")]
public sealed class EmploymentCorrectionTests(FoundationFixture fixture)
{
    private const string ImportedEmployment =
        "person_source_key_v1,starts_on,verification_source\nriley,2024-01-15,PreviousHrSystem\n";
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task EmploymentCorrection_ImportedMismatch_RequiresIndependentApprovalAndPreservesReplay()
    {
        var setup = await PrepareAsync();
        await using var owner = fixture.Services(setup.Owner, setup.Organization);
        await using var hr = fixture.Services(setup.Hr, setup.Organization);
        await using var approver = fixture.Services(setup.Approver, setup.Organization);
        await using var observer = fixture.Services(setup.Observer, setup.Organization);
        var employment = hr.GetRequiredService<IPersonEmployment>();
        var review = approver.GetRequiredService<IPersonEmployment>();
        var readOnly = observer.GetRequiredService<IPersonEmployment>();
        var original = setup.Period;
        var request = Propose(
            original,
            new(2024, 1, 12),
            ExistingEmploymentSource.EmploymentAgreement
        );

        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            owner
                .GetRequiredService<IPersonEmployment>()
                .ProposeCorrectionAsync(setup.Slug, original.Id, request, Token)
        );
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            review.ProposeCorrectionAsync(setup.Slug, original.Id, request, Token)
        );
        var missingEvidence = await Assert.ThrowsAsync<PersonnelValidationException>(() =>
            employment.ProposeCorrectionAsync(
                setup.Slug,
                original.Id,
                request with
                {
                    EvidenceReference = " ",
                },
                Token
            )
        );
        Assert.Equal("personnel.employment.correction-evidence-required", missingEvidence.Code);

        var submitted = await employment.ProposeCorrectionAsync(
            setup.Slug,
            original.Id,
            request,
            Token
        );
        Assert.Equal(original, Assert.Single(submitted.Periods));
        var pending = Assert.Single(submitted.PendingCorrections);
        Assert.Equal(setup.Hr, pending.ProposedBy);
        Assert.False(pending.CanConfirm);
        Assert.True(pending.CanWithdraw);
        var duplicate = await employment.ProposeCorrectionAsync(
            setup.Slug,
            original.Id,
            request,
            Token
        );
        Assert.Equal(pending, Assert.Single(duplicate.PendingCorrections));
        await Assert.ThrowsAsync<PersonnelConflictException>(() =>
            employment.ProposeCorrectionAsync(
                setup.Slug,
                original.Id,
                request with
                {
                    CorrectionId = Guid.NewGuid(),
                },
                Token
            )
        );
        Assert.Empty((await readOnly.GetAsync(setup.Slug, Token)).PendingCorrections);
        Assert.True(
            Assert.Single((await review.GetAsync(setup.Slug, Token)).PendingCorrections).CanConfirm
        );
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            employment.ConfirmCorrectionAsync(setup.Slug, original.Id, request.CorrectionId, Token)
        );
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            readOnly.ConfirmCorrectionAsync(setup.Slug, original.Id, request.CorrectionId, Token)
        );

        await using var retry = fixture.Services(setup.Approver, setup.Organization);
        var confirmations = await Task.WhenAll(
            review.ConfirmCorrectionAsync(setup.Slug, original.Id, request.CorrectionId, Token),
            retry
                .GetRequiredService<IPersonEmployment>()
                .ConfirmCorrectionAsync(setup.Slug, original.Id, request.CorrectionId, Token)
        );
        var corrected = original with
        {
            StartOn = request.Proposed.StartOn,
            ExistingSource = request.Proposed.Source,
        };
        Assert.All(
            confirmations,
            result =>
            {
                Assert.Equal(corrected, Assert.Single(result.Periods));
                Assert.Empty(result.PendingCorrections);
            }
        );
        var replay = await employment.ProposeCorrectionAsync(
            setup.Slug,
            original.Id,
            request,
            Token
        );
        Assert.Empty(replay.PendingCorrections);
        Assert.Equal(corrected, Assert.Single(replay.Periods));
        await Assert.ThrowsAsync<PersonnelConflictException>(() =>
            employment.ProposeCorrectionAsync(
                setup.Slug,
                original.Id,
                request with
                {
                    Reason = "Different claim",
                },
                Token
            )
        );

        var importer = owner.GetRequiredService<IPersonnelEmploymentImport>();
        var originalFile = await importer.PreviewAsync(new(ImportedEmployment), Token);
        Assert.NotNull(originalFile.Revision);
        var originalRow = Assert.Single(originalFile.Rows);
        Assert.Equal(BaselineImportAction.Unchanged, originalRow.Action);
        Assert.StartsWith("2024-01-12", originalRow.Detail);
        await importer.ApplyAsync(new(ImportedEmployment, originalFile.Revision), Token);
        var initialRequest = new RecordExistingEmployment(
            original.Id,
            original.StartOn,
            original.ExistingSource!.Value
        );
        var originalRecord = await owner
            .GetRequiredService<IPersonEmployment>()
            .RecordExistingAsync(setup.Slug, initialRequest, Token);
        Assert.Equal(corrected, Assert.Single(originalRecord.Periods));

        var history = await approver.GetRequiredService<IPeople>().HistoryAsync(setup.Slug, Token);
        var recorded = Assert.Single(
            history,
            entry => entry.Details is ExistingEmploymentRecordedV1
        );
        Assert.Equal(setup.Owner.ToString("D"), recorded.ActorId);
        Assert.Equal(
            new ExistingEmploymentRecordedV1(
                original.Id,
                initialRequest.StartOn,
                initialRequest.Source
            ),
            recorded.Details
        );
        var proposed = Assert.Single(
            history,
            entry => entry.Details is EmploymentCorrectionProposedV1
        );
        Assert.Equal(setup.Hr.ToString("D"), proposed.ActorId);
        Assert.Equal(
            new EmploymentCorrectionProposedV1(
                original.Id,
                request.CorrectionId,
                request.Expected,
                request.Proposed,
                request.EvidenceReference,
                request.Reason
            ),
            proposed.Details
        );
        var applied = Assert.Single(
            history,
            entry => entry.Details is EmploymentCorrectionAppliedV1
        );
        Assert.Equal(setup.Approver.ToString("D"), applied.ActorId);
        Assert.Equal(
            new EmploymentCorrectionAppliedV1(
                original.Id,
                request.CorrectionId,
                request.Expected,
                request.Proposed
            ),
            applied.Details
        );

        var visible = await observer.GetRequiredService<IPeople>().HistoryAsync(setup.Slug, Token);
        var publicProposal = Assert.IsType<EmploymentCorrectionProposedV1>(
            Assert.Single(visible, entry => entry.Details is EmploymentCorrectionProposedV1).Details
        );
        Assert.Null(publicProposal.EvidenceReference);
        Assert.Null(publicProposal.Reason);
    }

    [Fact]
    public async Task EmploymentCorrection_OverlapAndDeparture_BlockDateChangesAndAllowSourceCorrection()
    {
        var setup = await PrepareAsync();
        await using var hr = fixture.Services(setup.Hr, setup.Organization);
        await using var approver = fixture.Services(setup.Approver, setup.Organization);
        var employment = hr.GetRequiredService<IPersonEmployment>();
        var review = approver.GetRequiredService<IPersonEmployment>();
        var priorEnd = new DateOnly(2024, 5, 31);
        await employment.RecordEndAsync(
            setup.Slug,
            setup.Period.Id,
            new(priorEnd, DepartureReason.Resignation, null),
            Token
        );
        var second = new RecordExistingEmployment(
            Guid.NewGuid(),
            new(2024, 6, 1),
            ExistingEmploymentSource.PreviousHrSystem
        );
        var current = await employment.RecordExistingAsync(setup.Slug, second, Token);
        var period = current.Periods[0];
        var overlapping = Propose(period, priorEnd, ExistingEmploymentSource.EmploymentAgreement);
        var overlap = await Assert.ThrowsAsync<PersonnelValidationException>(() =>
            employment.ProposeCorrectionAsync(setup.Slug, period.Id, overlapping, Token)
        );
        Assert.Equal("personnel.employment.date-overlap", overlap.Code);

        var proposal = Propose(
            period,
            new(2024, 6, 2),
            ExistingEmploymentSource.EmploymentAgreement
        );
        await employment.ProposeCorrectionAsync(setup.Slug, period.Id, proposal, Token);
        var departure = new RecordEmploymentEnd(
            new(2025, 1, 15),
            DepartureReason.Retirement,
            "Private departure note"
        );
        var ended = await employment.RecordEndAsync(setup.Slug, period.Id, departure, Token);
        await Assert.ThrowsAsync<PersonnelConflictException>(() =>
            review.ConfirmCorrectionAsync(setup.Slug, period.Id, proposal.CorrectionId, Token)
        );
        await review.WithdrawCorrectionAsync(setup.Slug, period.Id, proposal.CorrectionId, Token);
        await review.WithdrawCorrectionAsync(setup.Slug, period.Id, proposal.CorrectionId, Token);
        var closedPeriod = ended.Periods[0];
        var closedDate = Propose(closedPeriod, proposal.Proposed.StartOn, proposal.Proposed.Source);
        var closed = await Assert.ThrowsAsync<PersonnelValidationException>(() =>
            employment.ProposeCorrectionAsync(setup.Slug, period.Id, closedDate, Token)
        );
        Assert.Equal("personnel.employment.correction-departure", closed.Code);

        var hires = hr.GetRequiredService<IConfirmedHireEmployment>();
        var sourceId = Guid.NewGuid();
        var hire = await hires.RecordAsync(
            new(sourceId, new("Riley Vale", null), new(2025, 2, 1)),
            setup.Slug,
            Token
        );
        var verifiedOnly = await Assert.ThrowsAsync<PersonnelValidationException>(() =>
            employment.ProposeCorrectionAsync(
                setup.Slug,
                hire.Id,
                proposal with
                {
                    CorrectionId = Guid.NewGuid(),
                },
                Token
            )
        );
        Assert.Equal("personnel.employment.correction-verified-only", verifiedOnly.Code);

        var sourceOnly = Propose(
            closedPeriod,
            closedPeriod.StartOn,
            ExistingEmploymentSource.EmploymentAgreement
        );
        await employment.ProposeCorrectionAsync(setup.Slug, period.Id, sourceOnly, Token);
        await review.ConfirmCorrectionAsync(setup.Slug, period.Id, sourceOnly.CorrectionId, Token);
        var after = await employment.GetAsync(setup.Slug, Token);
        Assert.Equal(
            closedPeriod with
            {
                ExistingSource = sourceOnly.Proposed.Source,
            },
            Assert.Single(after.Periods, item => item.Id == period.Id)
        );
        Assert.Equal(hire, await hires.FindAsync(sourceId, Token));
        var history = await hr.GetRequiredService<IPeople>().HistoryAsync(setup.Slug, Token);
        Assert.Single(history, entry => entry.Details is EmploymentCorrectionWithdrawnV1);
        Assert.Single(history, entry => entry.Details is EmploymentCorrectionAppliedV1);
    }

    [Fact]
    public async Task EmploymentCorrection_ProbationStartsAfterProposal_PreservesActiveAndCancelledCaseDates()
    {
        var setup = await PrepareAsync();
        await using var hr = fixture.Services(setup.Hr, setup.Organization);
        await using var approver = fixture.Services(setup.Approver, setup.Organization);
        var employment = hr.GetRequiredService<IPersonEmployment>();
        var review = approver.GetRequiredService<IPersonEmployment>();
        var probation = hr.GetRequiredService<IProbations>();
        var period = setup.Period;
        var proposal = Propose(
            period,
            period.StartOn.AddDays(-2),
            ExistingEmploymentSource.EmploymentAgreement
        );
        await employment.ProposeCorrectionAsync(setup.Slug, period.Id, proposal, Token);

        var preset = await probation.CreatePresetAsync(
            new(
                "Joining check",
                30,
                new(
                    "Shadow live customer work",
                    [new("First check-in", 10)],
                    new(
                        7,
                        0,
                        ProbationReviewScope.ManualFull,
                        null,
                        null,
                        [new("Self-assessment", ProbationStageRole.Employee)]
                    )
                )
            ),
            Token
        );
        var started = await probation.ApplyPresetAsync(
            new(setup.Slug, preset.Id, preset.Version, period.StartOn, null, period.Id),
            Token
        );
        var downstream = await Assert.ThrowsAsync<PersonnelValidationException>(() =>
            review.ConfirmCorrectionAsync(setup.Slug, period.Id, proposal.CorrectionId, Token)
        );
        Assert.Equal("personnel.employment.correction-case-exists", downstream.Code);
        Assert.Equal(period, Assert.Single((await employment.GetAsync(setup.Slug, Token)).Periods));
        await employment.WithdrawCorrectionAsync(
            setup.Slug,
            period.Id,
            proposal.CorrectionId,
            Token
        );

        var cancelled = await probation.CancelAsync(
            started.Case.Id,
            new("Accepted cancellation", started.Version),
            Token
        );
        var historical = await Assert.ThrowsAsync<PersonnelValidationException>(() =>
            employment.ProposeCorrectionAsync(
                setup.Slug,
                period.Id,
                proposal with
                {
                    CorrectionId = Guid.NewGuid(),
                },
                Token
            )
        );
        Assert.Equal("personnel.employment.correction-case-exists", historical.Code);
        var sourceOnly = Propose(
            period,
            period.StartOn,
            ExistingEmploymentSource.EmploymentAgreement
        );
        await employment.ProposeCorrectionAsync(setup.Slug, period.Id, sourceOnly, Token);
        await review.ConfirmCorrectionAsync(setup.Slug, period.Id, sourceOnly.CorrectionId, Token);
        var retained = await probation.GetAsync(started.Case.Id, Token);
        Assert.Equal(ProbationState.Cancelled, retained.Case.State);
        Assert.Equal(cancelled.Case.StartOn, retained.Case.StartOn);
        Assert.Equal(cancelled.Case.EndOn, retained.Case.EndOn);
    }

    private static ProposeEmploymentCorrection Propose(
        PersonEmploymentPeriod period,
        DateOnly start,
        ExistingEmploymentSource source
    ) =>
        new(
            Guid.NewGuid(),
            new(period.StartOn, period.ExistingSource!.Value),
            period.EndOn,
            new(start, source),
            "Agreement register OV-Riley-2024-01",
            "The signed agreement differs from the previous HR-system export."
        );

    private async Task<Setup> PrepareAsync()
    {
        var owner = (await fixture.Account(Guid.NewGuid().ToString())).Id;
        await using var global = fixture.Services(owner, null);
        var organization = await global
            .GetRequiredService<IOrganizationAccess>()
            .CreateAsync($"Employment correction {Guid.NewGuid():N}", Token);
        await using var scope = fixture.Services(owner, organization.Id);
        var hr = await AddMemberAsync(scope);
        var approver = await AddMemberAsync(scope);
        var observer = await AddMemberAsync(scope);
        var grants = scope.GetRequiredService<IBusinessPermissions>();
        await grants.ChangeAsync(owner, new(PersonnelPermissions.Manage, true, 0), Token);
        await grants.ChangeAsync(owner, new(PersonnelPermissions.AssignHr, true, 0), Token);
        foreach (
            var permission in new[]
            {
                PersonnelPermissions.Manage,
                EmploymentCorrectionPermissions.Approve,
                OffboardingPermissions.Manage,
                ProbationPermissions.Prepare,
                ProbationPermissions.MaintainPresets,
                ProbationPermissions.Cancel,
            }
        )
            await grants.ChangeAsync(hr, new(permission, true, 0), Token);

        await grants.ChangeAsync(approver, new(PersonnelPermissions.View, true, 0), Token);
        await grants.ChangeAsync(
            approver,
            new(EmploymentCorrectionPermissions.Approve, true, 0),
            Token
        );
        await grants.ChangeAsync(observer, new(PersonnelPermissions.View, true, 0), Token);

        var profiles = scope.GetRequiredService<IPersonnelBaselineImport>();
        const string csv = "person_source_key_v1,display_name,contact_email\nriley,Riley Vale,\n";
        var profile = await profiles.PreviewAsync(new(csv), Token);
        await profiles.ApplyAsync(new(csv, profile.Revision!), Token);
        var people = scope.GetRequiredService<IPeople>();
        var person = Assert.Single(await people.ListAsync(Token));
        var detail = await people.GetAsync(person.Slug, Token);
        await people.ChangeResponsibleHrAsync(person.Slug, new(hr, true, detail.Version), Token);

        var importer = scope.GetRequiredService<IPersonnelEmploymentImport>();
        var employment = await importer.PreviewAsync(new(ImportedEmployment), Token);
        await importer.ApplyAsync(new(ImportedEmployment, employment.Revision!), Token);
        var periods = await scope
            .GetRequiredService<IPersonEmployment>()
            .GetAsync(person.Slug, Token);
        return new(
            owner,
            hr,
            approver,
            observer,
            organization.Id,
            person.Slug,
            Assert.Single(periods.Periods)
        );
    }

    private async Task<Guid> AddMemberAsync(IServiceProvider owner)
    {
        var user = (await fixture.Account(Guid.NewGuid().ToString())).Id;
        var email = $"{Guid.NewGuid():N}@example.test";
        var invite = await owner
            .GetRequiredService<IOrganizationInvitations>()
            .CreateAsync(email, Token);
        await using var recipient = fixture.Services(user, null, email);
        await recipient
            .GetRequiredService<IOrganizationInvitations>()
            .AcceptAsync(invite.Token, Token);
        return user;
    }

    private sealed record Setup(
        Guid Owner,
        Guid Hr,
        Guid Approver,
        Guid Observer,
        Guid Organization,
        string Slug,
        PersonEmploymentPeriod Period
    );
}
