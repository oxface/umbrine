using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.Hiring.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261230161512_AdoptGloaming040 : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropPrimaryKey(
            name: "PK_history",
            schema: "hiring",
            table: "history");

        migrationBuilder.DropPrimaryKey(
            name: "PK_conversation_entries",
            schema: "hiring",
            table: "conversation_entries");

        migrationBuilder.DropPrimaryKey(
            name: "PK_agent_history",
            schema: "hiring",
            table: "agent_history");

        migrationBuilder.DropPrimaryKey(
            name: "PK_agent_checkpoints",
            schema: "hiring",
            table: "agent_checkpoints");

        migrationBuilder.RenameIndex(
            name: "ix_audit_subject_timeline",
            schema: "hiring",
            table: "history",
            newName: "ix_history_subject_timeline");

        migrationBuilder.RenameColumn(
            name: "Type",
            schema: "hiring",
            table: "conversation_entries",
            newName: "type");

        migrationBuilder.RenameColumn(
            name: "Sequence",
            schema: "hiring",
            table: "conversation_entries",
            newName: "sequence");

        migrationBuilder.RenameColumn(
            name: "Payload",
            schema: "hiring",
            table: "conversation_entries",
            newName: "payload");

        migrationBuilder.RenameColumn(
            name: "Id",
            schema: "hiring",
            table: "conversation_entries",
            newName: "id");

        migrationBuilder.RenameColumn(
            name: "SchemaVersion",
            schema: "hiring",
            table: "conversation_entries",
            newName: "schema_version");

        migrationBuilder.RenameColumn(
            name: "OccurredAt",
            schema: "hiring",
            table: "conversation_entries",
            newName: "occurred_at");

        migrationBuilder.RenameColumn(
            name: "ConversationKey",
            schema: "hiring",
            table: "conversation_entries",
            newName: "conversation_key");

        migrationBuilder.RenameColumn(
            name: "PartitionKey",
            schema: "hiring",
            table: "conversation_entries",
            newName: "partition_key");

        migrationBuilder.RenameIndex(
            name: "IX_conversation_entries_PartitionKey_ConversationKey_Sequence",
            schema: "hiring",
            table: "conversation_entries",
            newName: "ix_conversation_entries_sequence");

        migrationBuilder.RenameColumn(
            name: "Messages",
            schema: "hiring",
            table: "agent_history",
            newName: "messages");

        migrationBuilder.RenameColumn(
            name: "Id",
            schema: "hiring",
            table: "agent_history",
            newName: "id");

        migrationBuilder.RenameColumn(
            name: "SessionKey",
            schema: "hiring",
            table: "agent_history",
            newName: "session_key");

        migrationBuilder.RenameColumn(
            name: "ParentId",
            schema: "hiring",
            table: "agent_history",
            newName: "parent_id");

        migrationBuilder.RenameColumn(
            name: "AgentKey",
            schema: "hiring",
            table: "agent_history",
            newName: "agent_key");

        migrationBuilder.RenameColumn(
            name: "ConversationKey",
            schema: "hiring",
            table: "agent_history",
            newName: "conversation_key");

        migrationBuilder.RenameColumn(
            name: "PartitionKey",
            schema: "hiring",
            table: "agent_history",
            newName: "partition_key");

        migrationBuilder.RenameColumn(
            name: "Sequence",
            schema: "hiring",
            table: "agent_checkpoints",
            newName: "sequence");

        migrationBuilder.RenameColumn(
            name: "Payload",
            schema: "hiring",
            table: "agent_checkpoints",
            newName: "payload");

        migrationBuilder.RenameColumn(
            name: "SessionId",
            schema: "hiring",
            table: "agent_checkpoints",
            newName: "session_id");

        migrationBuilder.RenameColumn(
            name: "ParentId",
            schema: "hiring",
            table: "agent_checkpoints",
            newName: "parent_id");

        migrationBuilder.RenameColumn(
            name: "CheckpointId",
            schema: "hiring",
            table: "agent_checkpoints",
            newName: "checkpoint_id");

        migrationBuilder.RenameColumn(
            name: "ConversationKey",
            schema: "hiring",
            table: "agent_checkpoints",
            newName: "conversation_key");

        migrationBuilder.RenameColumn(
            name: "PartitionKey",
            schema: "hiring",
            table: "agent_checkpoints",
            newName: "partition_key");

        migrationBuilder.RenameIndex(
            name: "IX_agent_checkpoints_PartitionKey_ConversationKey_SessionId_Se~",
            schema: "hiring",
            table: "agent_checkpoints",
            newName: "ix_agent_checkpoints_sequence");

        migrationBuilder.AlterColumn<string>(
            name: "id",
            schema: "hiring",
            table: "agent_history",
            type: "character varying(200)",
            maxLength: 200,
            nullable: false,
            oldClrType: typeof(string),
            oldType: "text");

        migrationBuilder.AlterColumn<string>(
            name: "parent_id",
            schema: "hiring",
            table: "agent_history",
            type: "character varying(200)",
            maxLength: 200,
            nullable: true,
            oldClrType: typeof(string),
            oldType: "text",
            oldNullable: true);

        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "recorded_at",
            schema: "hiring",
            table: "agent_history",
            type: "timestamp with time zone",
            nullable: false,
            defaultValue: new DateTimeOffset(new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)));

        migrationBuilder.AlterColumn<string>(
            name: "session_id",
            schema: "hiring",
            table: "agent_checkpoints",
            type: "character varying(200)",
            maxLength: 200,
            nullable: false,
            oldClrType: typeof(string),
            oldType: "text");

        migrationBuilder.AlterColumn<string>(
            name: "parent_id",
            schema: "hiring",
            table: "agent_checkpoints",
            type: "character varying(200)",
            maxLength: 200,
            nullable: true,
            oldClrType: typeof(string),
            oldType: "text",
            oldNullable: true);

        migrationBuilder.AlterColumn<string>(
            name: "checkpoint_id",
            schema: "hiring",
            table: "agent_checkpoints",
            type: "character varying(200)",
            maxLength: 200,
            nullable: false,
            oldClrType: typeof(string),
            oldType: "text");

        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "recorded_at",
            schema: "hiring",
            table: "agent_checkpoints",
            type: "timestamp with time zone",
            nullable: false,
            defaultValue: new DateTimeOffset(new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)));

        migrationBuilder.AddPrimaryKey(
            name: "pk_history",
            schema: "hiring",
            table: "history",
            column: "id");

        migrationBuilder.AddPrimaryKey(
            name: "pk_conversation_entries",
            schema: "hiring",
            table: "conversation_entries",
            columns: new[] { "partition_key", "conversation_key", "id" });

        migrationBuilder.AddPrimaryKey(
            name: "pk_agent_history",
            schema: "hiring",
            table: "agent_history",
            columns: new[] { "partition_key", "conversation_key", "id" });

        migrationBuilder.AddPrimaryKey(
            name: "pk_agent_checkpoints",
            schema: "hiring",
            table: "agent_checkpoints",
            columns: new[] { "partition_key", "conversation_key", "checkpoint_id" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropPrimaryKey(
            name: "pk_history",
            schema: "hiring",
            table: "history");

        migrationBuilder.DropPrimaryKey(
            name: "pk_conversation_entries",
            schema: "hiring",
            table: "conversation_entries");

        migrationBuilder.DropPrimaryKey(
            name: "pk_agent_history",
            schema: "hiring",
            table: "agent_history");

        migrationBuilder.DropPrimaryKey(
            name: "pk_agent_checkpoints",
            schema: "hiring",
            table: "agent_checkpoints");

        migrationBuilder.DropColumn(
            name: "recorded_at",
            schema: "hiring",
            table: "agent_history");

        migrationBuilder.DropColumn(
            name: "recorded_at",
            schema: "hiring",
            table: "agent_checkpoints");

        migrationBuilder.RenameIndex(
            name: "ix_history_subject_timeline",
            schema: "hiring",
            table: "history",
            newName: "ix_audit_subject_timeline");

        migrationBuilder.RenameColumn(
            name: "type",
            schema: "hiring",
            table: "conversation_entries",
            newName: "Type");

        migrationBuilder.RenameColumn(
            name: "sequence",
            schema: "hiring",
            table: "conversation_entries",
            newName: "Sequence");

        migrationBuilder.RenameColumn(
            name: "payload",
            schema: "hiring",
            table: "conversation_entries",
            newName: "Payload");

        migrationBuilder.RenameColumn(
            name: "id",
            schema: "hiring",
            table: "conversation_entries",
            newName: "Id");

        migrationBuilder.RenameColumn(
            name: "schema_version",
            schema: "hiring",
            table: "conversation_entries",
            newName: "SchemaVersion");

        migrationBuilder.RenameColumn(
            name: "occurred_at",
            schema: "hiring",
            table: "conversation_entries",
            newName: "OccurredAt");

        migrationBuilder.RenameColumn(
            name: "conversation_key",
            schema: "hiring",
            table: "conversation_entries",
            newName: "ConversationKey");

        migrationBuilder.RenameColumn(
            name: "partition_key",
            schema: "hiring",
            table: "conversation_entries",
            newName: "PartitionKey");

        migrationBuilder.RenameIndex(
            name: "ix_conversation_entries_sequence",
            schema: "hiring",
            table: "conversation_entries",
            newName: "IX_conversation_entries_PartitionKey_ConversationKey_Sequence");

        migrationBuilder.RenameColumn(
            name: "messages",
            schema: "hiring",
            table: "agent_history",
            newName: "Messages");

        migrationBuilder.RenameColumn(
            name: "id",
            schema: "hiring",
            table: "agent_history",
            newName: "Id");

        migrationBuilder.RenameColumn(
            name: "session_key",
            schema: "hiring",
            table: "agent_history",
            newName: "SessionKey");

        migrationBuilder.RenameColumn(
            name: "parent_id",
            schema: "hiring",
            table: "agent_history",
            newName: "ParentId");

        migrationBuilder.RenameColumn(
            name: "agent_key",
            schema: "hiring",
            table: "agent_history",
            newName: "AgentKey");

        migrationBuilder.RenameColumn(
            name: "conversation_key",
            schema: "hiring",
            table: "agent_history",
            newName: "ConversationKey");

        migrationBuilder.RenameColumn(
            name: "partition_key",
            schema: "hiring",
            table: "agent_history",
            newName: "PartitionKey");

        migrationBuilder.RenameColumn(
            name: "sequence",
            schema: "hiring",
            table: "agent_checkpoints",
            newName: "Sequence");

        migrationBuilder.RenameColumn(
            name: "payload",
            schema: "hiring",
            table: "agent_checkpoints",
            newName: "Payload");

        migrationBuilder.RenameColumn(
            name: "session_id",
            schema: "hiring",
            table: "agent_checkpoints",
            newName: "SessionId");

        migrationBuilder.RenameColumn(
            name: "parent_id",
            schema: "hiring",
            table: "agent_checkpoints",
            newName: "ParentId");

        migrationBuilder.RenameColumn(
            name: "checkpoint_id",
            schema: "hiring",
            table: "agent_checkpoints",
            newName: "CheckpointId");

        migrationBuilder.RenameColumn(
            name: "conversation_key",
            schema: "hiring",
            table: "agent_checkpoints",
            newName: "ConversationKey");

        migrationBuilder.RenameColumn(
            name: "partition_key",
            schema: "hiring",
            table: "agent_checkpoints",
            newName: "PartitionKey");

        migrationBuilder.RenameIndex(
            name: "ix_agent_checkpoints_sequence",
            schema: "hiring",
            table: "agent_checkpoints",
            newName: "IX_agent_checkpoints_PartitionKey_ConversationKey_SessionId_Se~");

        migrationBuilder.AlterColumn<string>(
            name: "Id",
            schema: "hiring",
            table: "agent_history",
            type: "text",
            nullable: false,
            oldClrType: typeof(string),
            oldType: "character varying(200)",
            oldMaxLength: 200);

        migrationBuilder.AlterColumn<string>(
            name: "ParentId",
            schema: "hiring",
            table: "agent_history",
            type: "text",
            nullable: true,
            oldClrType: typeof(string),
            oldType: "character varying(200)",
            oldMaxLength: 200,
            oldNullable: true);

        migrationBuilder.AlterColumn<string>(
            name: "SessionId",
            schema: "hiring",
            table: "agent_checkpoints",
            type: "text",
            nullable: false,
            oldClrType: typeof(string),
            oldType: "character varying(200)",
            oldMaxLength: 200);

        migrationBuilder.AlterColumn<string>(
            name: "ParentId",
            schema: "hiring",
            table: "agent_checkpoints",
            type: "text",
            nullable: true,
            oldClrType: typeof(string),
            oldType: "character varying(200)",
            oldMaxLength: 200,
            oldNullable: true);

        migrationBuilder.AlterColumn<string>(
            name: "CheckpointId",
            schema: "hiring",
            table: "agent_checkpoints",
            type: "text",
            nullable: false,
            oldClrType: typeof(string),
            oldType: "character varying(200)",
            oldMaxLength: 200);

        migrationBuilder.AddPrimaryKey(
            name: "PK_history",
            schema: "hiring",
            table: "history",
            column: "id");

        migrationBuilder.AddPrimaryKey(
            name: "PK_conversation_entries",
            schema: "hiring",
            table: "conversation_entries",
            columns: new[] { "PartitionKey", "ConversationKey", "Id" });

        migrationBuilder.AddPrimaryKey(
            name: "PK_agent_history",
            schema: "hiring",
            table: "agent_history",
            columns: new[] { "PartitionKey", "ConversationKey", "Id" });

        migrationBuilder.AddPrimaryKey(
            name: "PK_agent_checkpoints",
            schema: "hiring",
            table: "agent_checkpoints",
            columns: new[] { "PartitionKey", "ConversationKey", "CheckpointId" });
    }
}
