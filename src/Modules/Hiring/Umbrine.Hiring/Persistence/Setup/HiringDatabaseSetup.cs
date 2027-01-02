using Gloaming.Tenancy.EntityFrameworkCore.Postgres;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Umbrine.Hiring.Persistence.Setup;

public static class HiringDatabaseSetup
{
    public static async Task ApplyAsync(
        string setupConnectionString,
        bool provisionRuntime,
        CancellationToken cancellationToken
    )
    {
        await using var db = HiringDesignTimeFactory.Create(setupConnectionString);
        await db.Database.MigrateAsync(cancellationToken);
        await TenantRls.ApplyAsync(db, cancellationToken);
        if (!provisionRuntime)
            return;

        await using var connection = new NpgsqlConnection(setupConnectionString);
        await connection.OpenAsync(cancellationToken);
        await using var grants = new NpgsqlCommand(
            """
            GRANT USAGE ON SCHEMA hiring TO umbrine_customer;
            GRANT SELECT, INSERT ON hiring.workflow_revisions, hiring.workflow_stages, hiring.workflow_interview_activities, hiring.workflow_interview_sections, hiring.workflow_interview_questions, hiring.pipeline_decisions TO umbrine_customer;
            GRANT SELECT, INSERT, UPDATE ON hiring.opening_workflow_selections, hiring.pipeline_cases TO umbrine_customer;
            GRANT SELECT, INSERT, UPDATE, DELETE ON hiring.pipeline_assessments TO umbrine_customer;
            GRANT SELECT, INSERT, UPDATE ON hiring.organization_interview_methods, hiring.personal_interview_methods TO umbrine_customer;
            GRANT SELECT, INSERT, UPDATE ON hiring.interview_report_format_defaults TO umbrine_customer;
            GRANT SELECT, INSERT ON hiring.interview_report_completions, hiring.interview_report_completion_findings, hiring.interview_report_completion_sources TO umbrine_customer;
            GRANT SELECT, INSERT, UPDATE ON hiring.interview_reports, hiring.interview_report_conversations TO umbrine_customer;
            GRANT SELECT, INSERT, UPDATE, DELETE ON hiring.interview_report_findings TO umbrine_customer;
            GRANT SELECT, INSERT, UPDATE ON hiring.interview_sessions, hiring.interview_time_slices, hiring.interview_session_participants, hiring.interview_notes TO umbrine_customer;
            GRANT SELECT, INSERT ON hiring.interview_session_sections, hiring.interview_session_criteria, hiring.interview_session_rubric_levels, hiring.interview_session_materials TO umbrine_customer;
            GRANT SELECT, INSERT, UPDATE, DELETE ON hiring.interview_evidence TO umbrine_customer;
            GRANT SELECT, INSERT, UPDATE ON hiring.interview_preparations, hiring.interview_preparation_conversations TO umbrine_customer;
            GRANT SELECT, INSERT, UPDATE, DELETE ON hiring.interview_preparation_sections, hiring.interview_preparation_materials TO umbrine_customer;
            GRANT SELECT, INSERT, UPDATE ON hiring.candidates, hiring.considerations, hiring.candidate_brief_conversations TO umbrine_customer;
            GRANT SELECT, INSERT, UPDATE, DELETE ON hiring.candidate_brief_findings, hiring.candidate_brief_warnings TO umbrine_customer;
            GRANT SELECT, INSERT, UPDATE, DELETE ON hiring.criterion_rubric_levels, hiring.criterion_default_levels, hiring.opening_requirements, hiring.opening_additional_criteria, hiring.interview_content_criteria, hiring.interview_content_level_guidance, hiring.interviewer_qualifications TO umbrine_customer;
            GRANT SELECT, INSERT, UPDATE ON hiring.criteria, hiring.criterion_revisions, hiring.criterion_conversations, hiring.criterion_defaults TO umbrine_customer;
            GRANT SELECT, INSERT, UPDATE ON hiring.opening_blueprints, hiring.opening_blueprint_conversations TO umbrine_customer;
            GRANT SELECT, INSERT, UPDATE, DELETE ON hiring.opening_blueprint_sections, hiring.opening_blueprint_section_criteria TO umbrine_customer;
            GRANT SELECT, INSERT ON hiring.opening_addresses TO umbrine_customer;
            GRANT SELECT, INSERT, UPDATE ON hiring.openings, hiring.opening_conversations, hiring.opening_preparations TO umbrine_customer;
            GRANT SELECT, INSERT, UPDATE, DELETE ON hiring.interview_content, hiring.interview_content_revisions TO umbrine_customer;
            GRANT SELECT, INSERT, UPDATE ON hiring.interview_content_conversations, hiring.interview_content_batches TO umbrine_customer;
            GRANT SELECT, INSERT, DELETE ON hiring.interview_content_exclusions, hiring.interview_content_exclusion_criteria, hiring.interview_content_exclusion_guidance TO umbrine_customer;
            GRANT SELECT, INSERT, UPDATE ON hiring.interviewers, hiring.opening_interviewer_pools TO umbrine_customer;
            GRANT SELECT, INSERT, UPDATE ON hiring.opening_types, hiring.opening_type_revisions, hiring.opening_type_conversations TO umbrine_customer;
            GRANT SELECT, INSERT, UPDATE, DELETE ON hiring.opening_type_criteria TO umbrine_customer;
            GRANT SELECT, INSERT ON hiring.history, hiring.agent_checkpoints, hiring.agent_history, hiring.conversation_entries TO umbrine_customer;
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
        await using var db = HiringDesignTimeFactory.Create(customerConnection.ConnectionString);
        return await TenantRls.VerifyAsync(db, customerConnection, cancellationToken);
    }
}
