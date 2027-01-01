using Gloaming.Tenancy.EntityFrameworkCore.Postgres;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Umbrine.Growth.Persistence.Setup;

public static class GrowthDatabaseSetup
{
    public static async Task ApplyAsync(
        string setupConnectionString,
        bool provisionRuntime,
        CancellationToken cancellationToken
    )
    {
        await using var db = GrowthDesignTimeFactory.Create(setupConnectionString);
        await db.Database.MigrateAsync(cancellationToken);
        await TenantRls.ApplyAsync(db, cancellationToken);
        if (!provisionRuntime)
            return;

        await using var connection = new NpgsqlConnection(setupConnectionString);
        await connection.OpenAsync(cancellationToken);
        await using var grants = new NpgsqlCommand(
            """
            GRANT USAGE ON SCHEMA growth TO umbrine_customer;
            GRANT SELECT, INSERT, UPDATE ON growth.assessor_capability_profiles TO umbrine_customer;
            GRANT SELECT, INSERT, UPDATE, DELETE ON growth.assessor_capability_skills,
                growth.assessor_capability_tags, growth.assessor_capability_evidence TO umbrine_customer;
            GRANT SELECT, INSERT, UPDATE ON growth.skills, growth.target_profiles, growth.tags TO umbrine_customer;
            GRANT DELETE ON growth.skills, growth.tags TO umbrine_customer;
            GRANT SELECT, INSERT, UPDATE, DELETE ON growth.skill_revisions, growth.skill_levels, growth.skill_points,
                growth.skill_tags, growth.target_profile_revisions, growth.target_profile_requirements TO umbrine_customer;
            GRANT SELECT, INSERT, UPDATE ON growth.roadmaps, growth.roadmap_objectives TO umbrine_customer;
            GRANT SELECT, INSERT, UPDATE ON growth.objective_reviews, growth.objective_claim_drafts TO umbrine_customer;
            GRANT SELECT, INSERT ON growth.objective_review_records TO umbrine_customer;
            GRANT SELECT, INSERT, UPDATE ON growth.roadmap_assessor_sets TO umbrine_customer;
            GRANT SELECT, INSERT, UPDATE, DELETE ON growth.roadmap_assessors TO umbrine_customer;
            GRANT SELECT, INSERT, UPDATE ON growth.roadmap_participant_sets TO umbrine_customer;
            GRANT SELECT, INSERT, UPDATE, DELETE ON growth.roadmap_participants TO umbrine_customer;
            GRANT SELECT, INSERT, UPDATE ON growth.historical_assessments, growth.historical_baselines TO umbrine_customer;
            GRANT SELECT, INSERT, UPDATE, DELETE ON growth.assessment_participants, growth.assessment_skills,
                growth.assessment_skill_contributions, growth.assessment_experience_claims,
                growth.assessment_conclusions, growth.assessment_reported_summaries TO umbrine_customer;
            GRANT SELECT, INSERT, UPDATE ON growth.objective_assistance_conversations TO umbrine_customer;
            GRANT SELECT, INSERT ON growth.objective_assistance_results, growth.agent_checkpoints, growth.agent_history, growth.conversation_entries TO umbrine_customer;
            GRANT SELECT, INSERT, UPDATE ON growth.review_recurrence_settings, growth.first_review_targets,
                growth.review_cadence_choices, growth.review_meeting_plans TO umbrine_customer;
            GRANT SELECT, INSERT, UPDATE ON growth.performance_review_requests TO umbrine_customer;
            GRANT SELECT, INSERT ON growth.review_notification_receipts TO umbrine_customer;
            GRANT UPDATE ("ReadAt", "EmailedAt", "EmailLeaseId", "EmailLeaseUntil") ON growth.review_notification_receipts TO umbrine_customer;
            GRANT SELECT, INSERT, UPDATE ON growth.performance_reviews, growth.review_participants, growth.review_draft_conversations TO umbrine_customer;
            GRANT SELECT, INSERT, UPDATE, DELETE ON growth.review_stages, growth.review_scope,
                growth.review_draft_findings, growth.review_consolidated_findings TO umbrine_customer;
            GRANT DELETE ON growth.review_participants TO umbrine_customer;
            GRANT SELECT, INSERT ON growth.review_submissions, growth.review_events, growth.review_level_outcomes, growth.review_sources, growth.review_coverage_reports TO umbrine_customer;
            GRANT SELECT, INSERT, UPDATE ON growth.planning_draft_conversations TO umbrine_customer;
            GRANT SELECT, INSERT, UPDATE ON growth.experience_entries TO umbrine_customer;
            GRANT SELECT, INSERT, UPDATE, DELETE ON growth.experience_skills, growth.experience_evidence TO umbrine_customer;
            GRANT SELECT, INSERT ON growth.experience_policies, growth.confirmed_experience TO umbrine_customer;
            GRANT SELECT, INSERT ON growth.history TO umbrine_customer;
            """,
            connection
        );
        await grants.ExecuteNonQueryAsync(cancellationToken);
    }

    /// <summary>Verifies the deployed row security policies for the customer runtime login.</summary>
    /// <param name="customerConnection">An open connection of that login without a transaction.</param>
    /// <param name="cancellationToken">Cancels the verification.</param>
    /// <exception cref="InvalidOperationException">A policy or the login differs from the model's requirements.</exception>
    public static async Task<IReadOnlyList<TenantRlsTable>> VerifyRowSecurityAsync(
        NpgsqlConnection customerConnection,
        CancellationToken cancellationToken
    )
    {
        await using var db = GrowthDesignTimeFactory.Create(customerConnection.ConnectionString);
        return await TenantRls.VerifyAsync(db, customerConnection, cancellationToken);
    }
}
