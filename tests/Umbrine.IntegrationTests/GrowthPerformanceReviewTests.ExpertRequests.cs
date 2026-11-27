using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;
using Umbrine.Growth.Contracts;
using Umbrine.Personnel.Contracts;
using Umbrine.Projects.Contracts;

namespace Umbrine.IntegrationTests;

public sealed partial class GrowthPerformanceReviewTests
{
    [Fact]
    public async Task ExpertRequest_ReturnedTechnologyArray_DoesNotMutateSavedCriteria()
    {
        var s = await SetupAsync();
        await using var scope = fixture.Services(s.Hr, s.Organization);
        await scope
            .GetRequiredService<IBusinessPermissions>()
            .ChangeAsync(s.Hr, new(ProjectPermissions.ManageExpertRequests, true, 0), Token);
        var opportunities = scope.GetRequiredService<IExpertOpportunities>();
        var day = new DateOnly(2030, 6, 7);
        var created = await opportunities.PublishAsync(
            new(
                "Cluster discovery",
                "Prepare a discovery conversation",
                day,
                day,
                day,
                ExpertOpportunityAudience.Organization,
                [],
                new(["Kubernetes"], null, null)
            ),
            Token
        );
        created.Criteria.Technologies[0] = "Unvalidated replacement";
        var requests = scope.GetRequiredService<IExpertRequests>();
        await requests.CancelAsync(created.Id, Token);

        await using var reopened = fixture.Services(s.Hr, s.Organization);
        var saved = await reopened
            .GetRequiredService<IExpertRequests>()
            .GetRequestAsync(created.Id, Token);
        Assert.Equal("Kubernetes", Assert.Single(saved.Criteria.Technologies));
    }

    [Fact]
    public async Task ExpertRequest_ApprovedMatchAndAcceptedInvitation_EnablesOneDatedProjectAssignment()
    {
        var s = await SetupAsync();
        await using var coordinator = fixture.Services(s.Hr, s.Organization);
        var grants = coordinator.GetRequiredService<IBusinessPermissions>();
        var availability = coordinator.GetRequiredService<IExpertRequests>();
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            availability.FindCandidatesAsync("Ability", Token)
        );

        await grants.ChangeAsync(
            s.Hr,
            new(ProjectPermissions.ManageExpertRequests, true, 0),
            Token
        );
        await grants.ChangeAsync(s.Hr, new(ProjectPermissions.ManageCatalogue, true, 0), Token);
        await coordinator
            .GetRequiredService<IExperiencePolicies>()
            .ApplyAsync(new(0, 6, "Approved experience"), Token);
        await ExperienceAsync(s);
        var review = await StartAsync(s);
        review = await IncludeExperienceAsync(s, review.Id);
        await AssessAsync(s, review.Id, Content(s, "Private assessment narrative"));
        Assert.Empty(await availability.FindCandidatesAsync("ability", Token));
        var accepted = Content(s, "Private approved findings", ReviewLevelDecision.Confirm);
        await CloseAsync(
            s,
            review.Id,
            accepted with
            {
                Skills =
                [
                    accepted.Skills[0] with
                    {
                        ExperienceConfirmation = new(
                            review
                                .Sources.Where(source => source.Experience != null)
                                .Select(source => source.Id)
                                .ToArray()
                        ),
                    },
                ],
            }
        );

        var expert = Assert.Single(await availability.FindCandidatesAsync("ability", Token));
        Assert.Equal(s.Person.Id, expert.PersonId);
        Assert.Equal(
            new ExpertSkillMatch("Ability", "Demonstrated", 6),
            Assert.Single(expert.Matches)
        );
        Assert.Empty(await availability.FindCandidatesAsync("%%", Token));
        Assert.Empty(
            Assert
                .Single(await availability.FindCandidatesAsync("Reviewed employee", Token))
                .Matches
        );

        var day = new DateOnly(2030, 6, 7);
        var effort = new ExpectedExpertEffort(2.5m, ExpertEffortCadence.Total);
        var draft = new SendExpertRequest(
            "Bare-metal Kubernetes discovery",
            "Assess the customer's current installation.",
            day,
            day,
            [expert.PersonId],
            ExpectedEffort: effort
        );
        var invalid = await Assert.ThrowsAsync<ProjectValidationException>(() =>
            availability.SendAsync(draft with { ExpectedEffort = effort with { Hours = 0 } }, Token)
        );
        Assert.Equal("projects.experts.effort-invalid", invalid.Code);
        Assert.Empty(await availability.ListAsync(Token));

        var request = await availability.SendAsync(draft, Token);
        Assert.Equal(effort, request.ExpectedEffort);
        var invite = Assert.Single(request.Invitations);
        Assert.Equal(ExpertInvitationStatus.Pending, invite.Status);
        Assert.Empty(
            (
                await coordinator.GetRequiredService<IProjectCatalogue>().GetCatalogueAsync(Token)
            ).Projects
        );

        await using (var other = fixture.Services(s.First, s.Organization))
        {
            var otherInvitations = other.GetRequiredService<IExpertInvitations>();
            Assert.Empty(await otherInvitations.ListPendingAsync(Token));
            await Assert.ThrowsAsync<ProjectNotFoundException>(() =>
                otherInvitations.AnswerAsync(invite.Id, new(ExpertInvitationDecision.Accept), Token)
            );
        }

        await using (var employee = fixture.Services(s.Employee, s.Organization))
        {
            var invitations = employee.GetRequiredService<IExpertInvitations>();
            Assert.Equal(invite.Id, Assert.Single(await invitations.ListPendingAsync(Token)).Id);
            Assert.Equal(
                effort,
                (await invitations.GetInvitationAsync(invite.Id, Token)).ExpectedEffort
            );
            Assert.Equal(
                ExpertInvitationStatus.Accepted,
                (
                    await invitations.AnswerAsync(
                        invite.Id,
                        new(ExpertInvitationDecision.Accept),
                        Token
                    )
                ).Status
            );
            Assert.Empty(await invitations.ListPendingAsync(Token));
            await Assert.ThrowsAsync<ExpertRequestConflictException>(() =>
                invitations.AnswerAsync(invite.Id, new(ExpertInvitationDecision.Decline), Token)
            );
        }

        var project = await coordinator
            .GetRequiredService<IProjectCatalogue>()
            .CreateProjectAsync(new("Pre-sales", null), Token);
        await using (var validation = fixture.Services(s.Hr, s.Organization))
        {
            var requests = validation.GetRequiredService<IExpertRequests>();
            Assert.Equal(
                ExpertInvitationStatus.Accepted,
                Assert
                    .Single((await requests.GetRequestAsync(request.Id, Token)).Invitations)
                    .Status
            );
            await Assert.ThrowsAsync<AccessDeniedException>(() =>
                requests.AssignAsync(request.Id, invite.Id, new(project.Id), Token)
            );
        }

        await grants.ChangeAsync(s.Hr, new(ProjectPermissions.ManageAssignments, true, 0), Token);
        await using (var final = fixture.Services(s.Hr, s.Organization))
        {
            var requests = final.GetRequiredService<IExpertRequests>();
            var saved = await requests.AssignAsync(request.Id, invite.Id, new(project.Id), Token);
            Assert.Equal(
                (project.Id, expert.PersonId, day, (DateOnly?)day),
                (saved.ProjectId, saved.PersonId, saved.StartsOn, saved.EndsOn)
            );
            Assert.Equal(
                saved.Id,
                Assert
                    .Single((await requests.GetRequestAsync(request.Id, Token)).Invitations)
                    .ProjectAssignmentId
            );
            await Assert.ThrowsAsync<ExpertRequestConflictException>(() =>
                requests.AssignAsync(request.Id, invite.Id, new(project.Id), Token)
            );
            Assert.True((await requests.CancelAsync(request.Id, Token)).IsCancelled);
            var assignments = final.GetRequiredService<IProjectAssignments>();
            Assert.Equal(
                saved.Id,
                Assert.Single(await assignments.ListAssignmentsAsync(project.Id, Token)).Id
            );
        }
    }

    [Fact]
    public async Task ExpertRequest_IndependentResponsesAndCancellation_CloseOnlyTheRelevantInboxActions()
    {
        var s = await SetupAsync();
        await using var coordinator = fixture.Services(s.Hr, s.Organization);
        var grants = coordinator.GetRequiredService<IBusinessPermissions>();
        await grants.ChangeAsync(
            s.Hr,
            new(ProjectPermissions.ManageExpertRequests, true, 0),
            Token
        );
        await grants.ChangeAsync(
            s.Second,
            new(ProjectPermissions.ManageExpertRequests, true, 0),
            Token
        );
        var directory = coordinator.GetRequiredService<IPeople>();
        var other = await directory.CreateAsync(new("Alternate expert", null), Token);
        other = await directory.ApplyAsync(other.Slug, other.Version, Token);
        other = await directory.LinkAccountAsync(other.Slug, new(s.First, other.Version), Token);

        var date = new DateOnly(2030, 6, 8);
        var requests = coordinator.GetRequiredService<IExpertRequests>();
        var request = await requests.SendAsync(
            new(
                "Platform discovery",
                "Discuss customer infrastructure.",
                date,
                date,
                [s.Person.Id, other.Id, other.Id]
            ),
            Token
        );
        Assert.Equal(2, request.Invitations.Count);
        Assert.Empty(
            await WorkflowNoticeAssertions.ListWorkflowNoticesAsync(coordinator, "expert.", Token)
        );

        await using (var anotherCoordinator = fixture.Services(s.Second, s.Organization))
        {
            var otherRequests = anotherCoordinator.GetRequiredService<IExpertRequests>();
            Assert.Empty(await otherRequests.ListAsync(Token));
            Assert.Empty(
                await WorkflowNoticeAssertions.ListWorkflowNoticesAsync(
                    anotherCoordinator,
                    "expert.",
                    Token
                )
            );
            await Assert.ThrowsAsync<ProjectNotFoundException>(() =>
                otherRequests.GetRequestAsync(request.Id, Token)
            );
        }

        await using (var alternate = fixture.Services(s.First, s.Organization))
        {
            var invitations = alternate.GetRequiredService<IExpertInvitations>();
            var pending = Assert.Single(await invitations.ListPendingAsync(Token));
            var notice = Assert.Single(
                await WorkflowNoticeAssertions.ListWorkflowNoticesAsync(alternate, "expert.", Token)
            );
            Assert.Equal(new WorkflowNoticeKey("expert.invited", pending.Id), notice.Key);
            Assert.Equal($"/inbox?expert={pending.Id:D}", notice.Path);

            var receipts = alternate.GetRequiredService<IWorkflowNoticeReceipts>();
            await receipts.MarkReadAsync(notice.Key, Token);
            var lease = await receipts.ClaimEmailAsync(notice.Key, Token);
            Assert.NotNull(lease);
            Assert.Null(await receipts.ClaimEmailAsync(notice.Key, Token));
            await receipts.CompleteEmailAsync(notice.Key, lease.Value, Token);
            Assert.Equal(
                new WorkflowNoticeReceipt(notice.Key, true, true),
                Assert.Single(await receipts.ListCurrentAsync([pending.Id], Token))
            );

            var declined = await invitations.AnswerAsync(
                pending.Id,
                new(ExpertInvitationDecision.Decline),
                Token
            );
            Assert.Equal(ExpertInvitationStatus.Declined, declined.Status);
            Assert.Empty(await invitations.ListPendingAsync(Token));
            Assert.Empty(
                await WorkflowNoticeAssertions.ListWorkflowNoticesAsync(alternate, "expert.", Token)
            );
        }

        await using var employee = fixture.Services(s.Employee, s.Organization);
        var ownInvitations = employee.GetRequiredService<IExpertInvitations>();
        var own = Assert.Single(await ownInvitations.ListPendingAsync(Token));

        await using (var ownerAfterDecline = fixture.Services(s.Hr, s.Organization))
        {
            var ownerRequests = ownerAfterDecline.GetRequiredService<IExpertRequests>();
            var response = Assert.Single(
                await WorkflowNoticeAssertions.ListWorkflowNoticesAsync(
                    ownerAfterDecline,
                    "expert.",
                    Token
                )
            );
            Assert.Equal("expert.declined", response.Key.Kind);
            Assert.Equal($"/expert-requests/{request.Id:D}", response.Path);
            Assert.Empty(
                await ownerAfterDecline
                    .GetRequiredService<IWorkflowNoticeReceipts>()
                    .ListCurrentAsync([response.Key.SubjectId], Token)
            );
            var cancelled = await ownerRequests.CancelAsync(request.Id, Token);
            Assert.True(cancelled.IsCancelled);
            Assert.Contains(
                cancelled.Invitations,
                invitation => invitation.Status == ExpertInvitationStatus.Declined
            );
        }

        Assert.Empty(await ownInvitations.ListPendingAsync(Token));
        Assert.Empty(
            await WorkflowNoticeAssertions.ListWorkflowNoticesAsync(employee, "expert.", Token)
        );
        Assert.True((await ownInvitations.GetInvitationAsync(own.Id, Token)).IsCancelled);
        await Assert.ThrowsAsync<ExpertRequestConflictException>(() =>
            ownInvitations.AnswerAsync(own.Id, new(ExpertInvitationDecision.Accept), Token)
        );
    }
}
