using Gloaming.Auditing.EntityFrameworkCore;
using Gloaming.EntityFrameworkCore;
using Gloaming.Tenancy.EntityFrameworkCore;
using Gloaming.Tenancy.EntityFrameworkCore.Postgres;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;
using Umbrine.Hiring.Authoring;
using Umbrine.Hiring.Candidates;
using Umbrine.Hiring.Considerations;
using Umbrine.Hiring.Considerations.Briefs;
using Umbrine.Hiring.Considerations.Briefs.Authoring;
using Umbrine.Hiring.Considerations.Preparation;
using Umbrine.Hiring.Considerations.Preparation.Authoring;
using Umbrine.Hiring.Considerations.Screening;
using Umbrine.Hiring.Contracts.Authoring;
using Umbrine.Hiring.Contracts.Candidates;
using Umbrine.Hiring.Contracts.Considerations;
using Umbrine.Hiring.Contracts.Considerations.Briefs;
using Umbrine.Hiring.Contracts.Considerations.Preparation;
using Umbrine.Hiring.Contracts.Considerations.Screening;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.InterviewContent;
using Umbrine.Hiring.Contracts.Interviewers;
using Umbrine.Hiring.Contracts.InterviewMethods;
using Umbrine.Hiring.Contracts.Interviews;
using Umbrine.Hiring.Contracts.Interviews.Reports;
using Umbrine.Hiring.Contracts.Openings;
using Umbrine.Hiring.Contracts.Openings.Blueprints;
using Umbrine.Hiring.Contracts.OpeningTypes;
using Umbrine.Hiring.Contracts.Workflows;
using Umbrine.Hiring.Criteria;
using Umbrine.Hiring.Criteria.Authoring;
using Umbrine.Hiring.InterviewContent;
using Umbrine.Hiring.InterviewContent.Authoring;
using Umbrine.Hiring.InterviewContent.BatchAuthoring;
using Umbrine.Hiring.Interviewers;
using Umbrine.Hiring.InterviewMethods;
using Umbrine.Hiring.Interviews;
using Umbrine.Hiring.Interviews.Reports;
using Umbrine.Hiring.Interviews.Reports.Authoring;
using Umbrine.Hiring.Openings;
using Umbrine.Hiring.Openings.Authoring;
using Umbrine.Hiring.Openings.Blueprints;
using Umbrine.Hiring.Openings.Blueprints.Authoring;
using Umbrine.Hiring.Openings.Preparation;
using Umbrine.Hiring.OpeningTypes;
using Umbrine.Hiring.OpeningTypes.Authoring;
using Umbrine.Hiring.Persistence;
using Umbrine.Hiring.Workflows;

namespace Umbrine.Hiring;

public static class HiringRegistration
{
    public static IServiceCollection AddHiringModule(
        this IServiceCollection services,
        string connectionString
    )
    {
        services.AddScoped<InterviewReports>();
        services.AddScoped<IHiringWorkflowPlans, HiringWorkflowPlans>();
        services.AddScoped<IHiringPipeline, HiringPipeline>();
        services.AddScoped<IWorkflowNoticeSource, HiringNotices>();
        services.AddScoped<WorkflowInterviewActivity>();
        services.AddScoped<WorkflowReportVisibility>();
        services.AddScoped<WorkflowCorrections>();
        services.AddScoped<IHiringEmploymentHandoffs, HiringEmploymentHandoffs>();
        services.AddScoped<IInterviewReportCompletions, InterviewReportCompletions>();
        services.AddScoped<IInterviewPublishedReports, InterviewPublishedReports>();
        services.AddScoped<IInterviewReports>(sp => sp.GetRequiredService<InterviewReports>());
        services.AddScoped<IInterviewReportAuthoring>(sp =>
            sp.GetRequiredService<InterviewReports>()
        );
        services.AddScoped<IInterviewReportConversations, InterviewReportConversations>();
        services.AddScoped<InterviewReportFormatDefaultsService>();
        services.AddScoped<IInterviewReportFormatDefaults>(sp =>
            sp.GetRequiredService<InterviewReportFormatDefaultsService>()
        );
        services.AddSingleton(
            new BusinessPermissionDefinition(InterviewReportFormatPermissions.Configure)
        );
        services.AddScoped<InterviewReportWorkflowRunner>();
        services.AddScoped<InterviewSessionAccess>();
        services.AddScoped<IInterviewMethods, InterviewMethodsService>();
        services.AddScoped<InterviewSessions>();
        services.AddScoped<IInterviewSessions>(sp => sp.GetRequiredService<InterviewSessions>());
        services.AddScoped<IInterviewSessionConduct>(sp =>
            sp.GetRequiredService<InterviewSessions>()
        );
        services.AddScoped<IHiringTextFormatting, HiringTextFormatting>();
        services.AddSingleton(new BusinessPermissionDefinition(CandidatePermissions.View));
        services.AddSingleton(new BusinessPermissionDefinition(CandidatePermissions.Maintain));
        services.AddSingleton(new BusinessPermissionDefinition(ConsiderationPermissions.View));
        services.AddSingleton(new BusinessPermissionDefinition(ConsiderationPermissions.Maintain));
        services.AddSingleton(new BusinessPermissionDefinition(ConsiderationPermissions.Decide));
        services.AddSingleton(new BusinessPermissionDefinition(ConsiderationPermissions.ViewAll));
        services.AddScoped<CandidateAuthorization>();
        services.AddScoped<CandidateAudit>();
        services.AddScoped<ICandidatesService, CandidatesService>();
        services.AddScoped<IConsiderationsService, ConsiderationsService>();
        services.AddScoped<ScreeningDecisions>();
        services.AddScoped<IScreeningDecisions>(sp => sp.GetRequiredService<ScreeningDecisions>());
        services.AddScoped<IPipelineScreeningRead>(sp =>
            sp.GetRequiredService<ScreeningDecisions>()
        );
        services.AddScoped<InterviewPreparationService>();
        services.AddScoped<IInterviewPreparationService>(sp =>
            sp.GetRequiredService<InterviewPreparationService>()
        );
        services.AddScoped<IInterviewPreparationAuthoring>(sp =>
            sp.GetRequiredService<InterviewPreparationService>()
        );
        services.AddScoped<InterviewPreparationWorkflowRunner>();
        services.AddScoped<IInterviewPreparationConversations, InterviewPreparationConversations>();
        services.AddScoped<CandidateBriefService>();
        services.AddScoped<ICandidateBriefService>(sp =>
            sp.GetRequiredService<CandidateBriefService>()
        );
        services.AddScoped<ICandidateBriefAuthoring>(sp =>
            sp.GetRequiredService<CandidateBriefService>()
        );
        services.AddScoped<CandidateBriefAuthorization>();
        services.AddScoped<CandidateBriefWorkflowRunner>();
        services.AddScoped<ICandidateBriefConversations, CandidateBriefConversations>();
        services.AddSingleton(new BusinessPermissionDefinition(HiringPermissions.View));
        services.AddSingleton(new BusinessPermissionDefinition(HiringPermissions.Maintain));
        services.AddSingleton(new BusinessPermissionDefinition(OpeningTypePermissions.View));
        services.AddSingleton(new BusinessPermissionDefinition(OpeningTypePermissions.Maintain));
        services.AddSingleton(new BusinessPermissionDefinition(OpeningPermissions.View));
        services.AddSingleton(new BusinessPermissionDefinition(OpeningPermissions.Maintain));
        services.AddSingleton(new BusinessPermissionDefinition(InterviewerPermissions.View));
        services.AddSingleton(new BusinessPermissionDefinition(InterviewerPermissions.Maintain));
        services.AddScoped<InterviewerAuthorization>();
        services.AddScoped<OpeningAuthorization>();
        services.AddScoped<OpeningBlueprintService>();
        services.AddScoped<IOpeningBlueprintService>(sp =>
            sp.GetRequiredService<OpeningBlueprintService>()
        );
        services.AddScoped<IOpeningBlueprintAuthoring>(sp =>
            sp.GetRequiredService<OpeningBlueprintService>()
        );
        services.AddScoped<OpeningBlueprintAuthorization>();
        services.AddScoped<OpeningBlueprintWorkflowRunner>();
        services.AddScoped<IOpeningBlueprintConversations, OpeningBlueprintConversations>();

        services.AddScoped<IOpeningPreparationService, OpeningPreparationService>();
        services.AddSingleton(new BusinessPermissionDefinition(OpeningPermissions.Review));
        services.AddScoped<IInterviewersService, InterviewersService>();
        services.AddScoped<OpeningSources>();
        services.AddScoped<HiringDefinitionLocks>();
        services.AddScoped<OpeningsService>();
        services.AddScoped<IOpeningsService>(sp => sp.GetRequiredService<OpeningsService>());
        services.AddScoped<IOpeningAuthoring>(sp => sp.GetRequiredService<OpeningsService>());
        services.AddScoped<IOpeningConversations, OpeningConversations>();
        services.AddScoped<OpeningWorkflowRunner>();
        services.AddScoped<OpeningProposalApplication>();
        services.AddScoped<OpeningTypesService>();
        services.AddScoped<IOpeningTypesService>(sp =>
            sp.GetRequiredService<OpeningTypesService>()
        );
        services.AddScoped<IOpeningTypeAuthoring>(sp =>
            sp.GetRequiredService<OpeningTypesService>()
        );
        services.AddScoped<OpeningTypeWorkflowRunner>();
        services.AddScoped<OpeningTypeProposalApplication>();
        services.AddScoped<CriterionSuggestionApplication>();
        services.AddScoped<IOpeningTypeConversations, OpeningTypeConversations>();
        services.AddDbContextFactory<HiringDbContext>(
            options =>
                options.UseNpgsql(connectionString, postgres =>
                    postgres.MigrationsHistoryTable("__migrations", "hiring")
                ),
            ServiceLifetime.Scoped
        );
        services.AddTenantOwnershipSaveGuard<HiringDbContext>();
        services.AddAuditSaveGuard<HiringDbContext>();
        services.AddPartitionedRecordsSaveGuard<HiringDbContext>(db => db.RequiredOrganizationKey);
        services.AddPostgresTenantRls<HiringDbContext>(RlsScope.TransactionOrConnection);
        services.AddSingleton(new BusinessPermissionDefinition(InterviewContentPermissions.View));
        services.AddSingleton(
            new BusinessPermissionDefinition(InterviewContentPermissions.Maintain)
        );
        services.AddScoped<InterviewContentAuthorization>();
        services.AddScoped<InterviewContentSources>();
        services.AddScoped<InterviewContentLibraryLocks>();
        services.AddScoped<InterviewContentBatchWorkflowRunner>();
        services.AddScoped<IInterviewContentBatches, InterviewContentBatches>();
        services.AddScoped<InterviewContentLibraryContext>();
        services.AddScoped<IInterviewContentExclusions, InterviewContentExclusions>();
        services.AddScoped<InterviewContentService>();
        services.AddScoped<IInterviewContentService>(sp =>
            sp.GetRequiredService<InterviewContentService>()
        );
        services.AddScoped<IInterviewContentAuthoring>(sp =>
            sp.GetRequiredService<InterviewContentService>()
        );
        services.AddScoped<IInterviewContentConversations, InterviewContentConversations>();
        services.AddScoped<InterviewContentWorkflowRunner>();
        services.AddScoped<CriterionAuthorization>();
        services.AddScoped<OpeningTypeAuthorization>();
        services.AddScoped<CriterionAudit>();
        services.AddScoped<CriterionWorkflowRunner>();
        services.AddScoped<CriterionDefaults>();
        services.AddScoped<ICriterionDefaults>(sp => sp.GetRequiredService<CriterionDefaults>());
        services.AddScoped<CriteriaService>();
        services.AddScoped<ICriteriaService>(sp => sp.GetRequiredService<CriteriaService>());
        services.AddScoped<ICriterionAuthoring>(sp => sp.GetRequiredService<CriteriaService>());
        services.AddScoped<ICriterionConversations, CriterionConversations>();
        return services;
    }
}
