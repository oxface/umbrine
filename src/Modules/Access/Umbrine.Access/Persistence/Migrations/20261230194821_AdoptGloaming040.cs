using System;
using System.Text.Json;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.Access.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261230194821_AdoptGloaming040 : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "outbox_messages",
            schema: "access");

        // Gloaming.Messaging.Postgres 0.4.0: PostgresMessagingSchema.CreateOutboxTableSql(AccessDbContext.Outbox).
        migrationBuilder.Sql(
            """
            CREATE TABLE "access"."outbox_messages" (
                message_id uuid NOT NULL,
                route_key character varying(256) COLLATE "C" NOT NULL,
                message_name text NOT NULL,
                schema_version integer NOT NULL,
                payload jsonb NOT NULL,
                tenant_key text,
                correlation_id text,
                causation_id text,
                trace_parent text,
                trace_state text,
                queued_at timestamp with time zone NOT NULL DEFAULT clock_timestamp(),
                available_at timestamp with time zone NOT NULL DEFAULT clock_timestamp(),
                dispatched_at timestamp with time zone,
                lease_token uuid,
                lease_until timestamp with time zone,
                attempts bigint NOT NULL,
                revision bigint NOT NULL DEFAULT 0,
                failure_count bigint NOT NULL DEFAULT 0,
                failures_since_redrive bigint NOT NULL DEFAULT 0,
                last_failed_at timestamp with time zone,
                last_failure_code character varying(128),
                dead_lettered_at timestamp with time zone,
                redrive_count bigint NOT NULL DEFAULT 0,
                last_redriven_at timestamp with time zone,
                PRIMARY KEY (message_id),
                CONSTRAINT ck_outbox_attempts CHECK (attempts >= 0),
                CONSTRAINT ck_outbox_failure_metadata CHECK ((failure_count = 0 AND last_failed_at IS NULL AND last_failure_code IS NULL AND dead_lettered_at IS NULL) OR (failure_count > 0 AND last_failed_at IS NOT NULL AND last_failure_code IS NOT NULL AND length(btrim(last_failure_code)) > 0)),
                CONSTRAINT ck_outbox_lease CHECK ((lease_token IS NULL) = (lease_until IS NULL)),
                CONSTRAINT ck_outbox_recovery_counts CHECK (revision >= 0 AND failure_count >= 0 AND failures_since_redrive >= 0 AND failures_since_redrive <= failure_count AND failure_count <= attempts AND redrive_count >= 0),
                CONSTRAINT ck_outbox_recovery_state CHECK ((dispatched_at IS NULL OR dead_lettered_at IS NULL) AND ((dispatched_at IS NULL AND dead_lettered_at IS NULL) OR lease_token IS NULL)),
                CONSTRAINT ck_outbox_redrive_metadata CHECK ((redrive_count = 0 AND last_redriven_at IS NULL) OR (redrive_count > 0 AND last_redriven_at IS NOT NULL)),
                CONSTRAINT ck_outbox_schema CHECK (schema_version > 0)
            );
            CREATE INDEX ON "access"."outbox_messages" (available_at, queued_at, message_id) WHERE dispatched_at IS NULL AND dead_lettered_at IS NULL;
            CREATE INDEX ON "access"."outbox_messages" (route_key, dead_lettered_at, message_id) WHERE dispatched_at IS NULL AND dead_lettered_at IS NOT NULL;
            CREATE INDEX ON "access"."outbox_messages" (route_key, dispatched_at, message_id) WHERE dispatched_at IS NOT NULL;
            """);

        migrationBuilder.DropPrimaryKey(
            name: "PK_history",
            schema: "access",
            table: "history");

        migrationBuilder.RenameIndex(
            name: "ix_audit_subject_timeline",
            schema: "access",
            table: "history",
            newName: "ix_history_subject_timeline");

        migrationBuilder.AddPrimaryKey(
            name: "pk_history",
            schema: "access",
            table: "history",
            column: "id");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropPrimaryKey(
            name: "pk_history",
            schema: "access",
            table: "history");

        migrationBuilder.RenameIndex(
            name: "ix_history_subject_timeline",
            schema: "access",
            table: "history",
            newName: "ix_audit_subject_timeline");

        migrationBuilder.AddPrimaryKey(
            name: "PK_history",
            schema: "access",
            table: "history",
            column: "id");

        migrationBuilder.DropTable(
            name: "outbox_messages",
            schema: "access");

        migrationBuilder.CreateTable(
            name: "outbox_messages",
            schema: "access",
            columns: table => new
            {
                message_id = table.Column<Guid>(type: "uuid", nullable: false),
                attempts = table.Column<long>(type: "bigint", nullable: false),
                available_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "clock_timestamp()"),
                causation_id = table.Column<string>(type: "text", nullable: true),
                correlation_id = table.Column<string>(type: "text", nullable: true),
                dead_lettered_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                dispatched_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                failure_count = table.Column<long>(type: "bigint", nullable: false, defaultValue: 0L),
                failures_since_redrive = table.Column<long>(type: "bigint", nullable: false, defaultValue: 0L),
                last_failed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                last_failure_code = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                last_redriven_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                lease_token = table.Column<Guid>(type: "uuid", nullable: true),
                lease_until = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                message_name = table.Column<string>(type: "text", nullable: false),
                payload = table.Column<JsonElement>(type: "jsonb", nullable: false),
                queued_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "clock_timestamp()"),
                redrive_count = table.Column<long>(type: "bigint", nullable: false, defaultValue: 0L),
                revision = table.Column<long>(type: "bigint", nullable: false, defaultValue: 0L),
                destination = table.Column<string>(type: "text", nullable: false),
                schema_version = table.Column<int>(type: "integer", nullable: false),
                owner_key = table.Column<string>(type: "text", nullable: true),
                trace_parent = table.Column<string>(type: "text", nullable: true),
                trace_state = table.Column<string>(type: "text", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_outbox_messages", x => x.message_id);
                table.CheckConstraint("ck_outbox_attempts", "attempts >= 0");
                table.CheckConstraint("ck_outbox_failure_metadata", "(failure_count = 0 AND last_failed_at IS NULL AND last_failure_code IS NULL AND dead_lettered_at IS NULL) OR (failure_count > 0 AND last_failed_at IS NOT NULL AND last_failure_code IS NOT NULL AND length(btrim(last_failure_code)) > 0)");
                table.CheckConstraint("ck_outbox_lease", "(lease_token IS NULL) = (lease_until IS NULL)");
                table.CheckConstraint("ck_outbox_recovery_counts", "revision >= 0 AND failure_count >= 0 AND failures_since_redrive >= 0 AND failures_since_redrive <= failure_count AND failure_count <= attempts AND redrive_count >= 0");
                table.CheckConstraint("ck_outbox_recovery_state", "(dispatched_at IS NULL OR dead_lettered_at IS NULL) AND ((dispatched_at IS NULL AND dead_lettered_at IS NULL) OR lease_token IS NULL)");
                table.CheckConstraint("ck_outbox_redrive_metadata", "(redrive_count = 0 AND last_redriven_at IS NULL) OR (redrive_count > 0 AND last_redriven_at IS NOT NULL)");
                table.CheckConstraint("ck_outbox_schema", "schema_version > 0");
            });

        migrationBuilder.CreateIndex(
            name: "IX_outbox_messages_available_at_lease_until_message_id",
            schema: "access",
            table: "outbox_messages",
            columns: new[] { "available_at", "lease_until", "message_id" },
            filter: "dispatched_at IS NULL AND dead_lettered_at IS NULL");

        migrationBuilder.CreateIndex(
            name: "IX_outbox_messages_destination_dead_lettered_at_message_id",
            schema: "access",
            table: "outbox_messages",
            columns: new[] { "destination", "dead_lettered_at", "message_id" },
            filter: "dispatched_at IS NULL AND dead_lettered_at IS NOT NULL");
    }
}
