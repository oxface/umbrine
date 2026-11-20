using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.Hiring.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class OpeningActivityBlueprints : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_opening_workflow_selections_workflow_revisions_Organization~",
                schema: "hiring",
                table: "opening_workflow_selections");

            migrationBuilder.AddColumn<bool>(
                name: "IsOpeningPlan",
                schema: "hiring",
                table: "workflow_revisions",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<Guid>(
                name: "PlanTemplateId",
                schema: "hiring",
                table: "opening_workflow_selections",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_opening_workflow_selections_OrganizationId_PlanTemplateId_R~",
                schema: "hiring",
                table: "opening_workflow_selections",
                columns: new[] { "OrganizationId", "PlanTemplateId", "Revision" });

            migrationBuilder.AddForeignKey(
                name: "FK_opening_workflow_selections_workflow_revisions_Organization~",
                schema: "hiring",
                table: "opening_workflow_selections",
                columns: new[] { "OrganizationId", "PlanTemplateId", "Revision" },
                principalSchema: "hiring",
                principalTable: "workflow_revisions",
                principalColumns: new[] { "OrganizationId", "TemplateId", "Revision" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_opening_workflow_selections_workflow_revisions_Organizatio~1",
                schema: "hiring",
                table: "opening_workflow_selections",
                columns: new[] { "OrganizationId", "TemplateId", "Revision" },
                principalSchema: "hiring",
                principalTable: "workflow_revisions",
                principalColumns: new[] { "OrganizationId", "TemplateId", "Revision" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_opening_workflow_selections_workflow_revisions_Organization~",
                schema: "hiring",
                table: "opening_workflow_selections");

            migrationBuilder.DropForeignKey(
                name: "FK_opening_workflow_selections_workflow_revisions_Organizatio~1",
                schema: "hiring",
                table: "opening_workflow_selections");

            migrationBuilder.DropIndex(
                name: "IX_opening_workflow_selections_OrganizationId_PlanTemplateId_R~",
                schema: "hiring",
                table: "opening_workflow_selections");

            migrationBuilder.DropColumn(
                name: "IsOpeningPlan",
                schema: "hiring",
                table: "workflow_revisions");

            migrationBuilder.DropColumn(
                name: "PlanTemplateId",
                schema: "hiring",
                table: "opening_workflow_selections");

            migrationBuilder.AddForeignKey(
                name: "FK_opening_workflow_selections_workflow_revisions_Organization~",
                schema: "hiring",
                table: "opening_workflow_selections",
                columns: new[] { "OrganizationId", "TemplateId", "Revision" },
                principalSchema: "hiring",
                principalTable: "workflow_revisions",
                principalColumns: new[] { "OrganizationId", "TemplateId", "Revision" },
                onDelete: ReferentialAction.Restrict);
        }
    }
}
