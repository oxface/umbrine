using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.InterviewContent;
using Umbrine.Hiring.Contracts.Interviewers;
using Umbrine.Hiring.Contracts.Openings;
using Umbrine.Hiring.Contracts.Openings.Blueprints;
using Umbrine.Hiring.Contracts.OpeningTypes;
using Umbrine.Hiring.Criteria;
using Umbrine.Hiring.Criteria.Authoring;
using Umbrine.Hiring.InterviewContent;
using Umbrine.Hiring.InterviewContent.Authoring;
using Umbrine.Hiring.InterviewContent.BatchAuthoring;
using Umbrine.Hiring.Interviewers;
using Umbrine.Hiring.Openings;
using Umbrine.Hiring.Openings.Authoring;
using Umbrine.Hiring.Openings.Blueprints;
using Umbrine.Hiring.Openings.Blueprints.Authoring;
using Umbrine.Hiring.Openings.Preparation;
using Umbrine.Hiring.OpeningTypes;
using Umbrine.Hiring.OpeningTypes.Authoring;
using Umbrine.Hiring.Persistence;

namespace Umbrine.Hiring;

public static class HiringRegistration
{
    public static IServiceCollection AddHiringModule(
        this IServiceCollection services,
        string connectionString
    )
    {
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
        services.AddDbContext<HiringDbContext>(options =>
            options.UseNpgsql(
                connectionString,
                postgres => postgres.MigrationsHistoryTable("__migrations", "hiring")
            )
        );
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
