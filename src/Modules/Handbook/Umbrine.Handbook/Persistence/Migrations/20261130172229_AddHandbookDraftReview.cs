using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.Handbook.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddHandbookDraftReview : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "ReviewVersion",
                schema: "handbook",
                table: "pages",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<long>(
                name: "Review_DraftVersion",
                schema: "handbook",
                table: "pages",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "Review_Id",
                schema: "handbook",
                table: "pages",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "Review_PublishedVersion",
                schema: "handbook",
                table: "pages",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Review_Reason",
                schema: "handbook",
                table: "pages",
                type: "character varying(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "Review_RequestedAt",
                schema: "handbook",
                table: "pages",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Review_RequestedByName",
                schema: "handbook",
                table: "pages",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "Review_RequestedByUserId",
                schema: "handbook",
                table: "pages",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "Review_ResolvedAt",
                schema: "handbook",
                table: "pages",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Review_ResolvedByName",
                schema: "handbook",
                table: "pages",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "Review_ResolvedByUserId",
                schema: "handbook",
                table: "pages",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Review_ReviewerName",
                schema: "handbook",
                table: "pages",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "Review_ReviewerUserId",
                schema: "handbook",
                table: "pages",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Review_State",
                schema: "handbook",
                table: "pages",
                type: "integer",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ReviewVersion",
                schema: "handbook",
                table: "pages");

            migrationBuilder.DropColumn(
                name: "Review_DraftVersion",
                schema: "handbook",
                table: "pages");

            migrationBuilder.DropColumn(
                name: "Review_Id",
                schema: "handbook",
                table: "pages");

            migrationBuilder.DropColumn(
                name: "Review_PublishedVersion",
                schema: "handbook",
                table: "pages");

            migrationBuilder.DropColumn(
                name: "Review_Reason",
                schema: "handbook",
                table: "pages");

            migrationBuilder.DropColumn(
                name: "Review_RequestedAt",
                schema: "handbook",
                table: "pages");

            migrationBuilder.DropColumn(
                name: "Review_RequestedByName",
                schema: "handbook",
                table: "pages");

            migrationBuilder.DropColumn(
                name: "Review_RequestedByUserId",
                schema: "handbook",
                table: "pages");

            migrationBuilder.DropColumn(
                name: "Review_ResolvedAt",
                schema: "handbook",
                table: "pages");

            migrationBuilder.DropColumn(
                name: "Review_ResolvedByName",
                schema: "handbook",
                table: "pages");

            migrationBuilder.DropColumn(
                name: "Review_ResolvedByUserId",
                schema: "handbook",
                table: "pages");

            migrationBuilder.DropColumn(
                name: "Review_ReviewerName",
                schema: "handbook",
                table: "pages");

            migrationBuilder.DropColumn(
                name: "Review_ReviewerUserId",
                schema: "handbook",
                table: "pages");

            migrationBuilder.DropColumn(
                name: "Review_State",
                schema: "handbook",
                table: "pages");
        }
    }
}
