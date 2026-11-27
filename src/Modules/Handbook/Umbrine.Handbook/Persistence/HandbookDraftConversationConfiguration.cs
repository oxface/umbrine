using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Umbrine.Handbook.Drafting;
using Umbrine.Handbook.Pages;

namespace Umbrine.Handbook.Persistence;

internal sealed class HandbookDraftConversationConfiguration
    : IEntityTypeConfiguration<HandbookDraftConversationRow>
{
    internal const string PrimaryKey = "pk_handbook_draft_conversations";

    public void Configure(EntityTypeBuilder<HandbookDraftConversationRow> builder)
    {
        builder.ToTable("draft_conversations");
        builder
            .HasKey(row => new
            {
                row.OrganizationId,
                row.PageId,
                row.OwnerId,
            })
            .HasName(PrimaryKey);
        builder.Property(row => row.Version).IsConcurrencyToken();
        builder
            .HasOne<HandbookPage>()
            .WithMany()
            .HasForeignKey(row => new { row.OrganizationId, row.PageId })
            .OnDelete(DeleteBehavior.Restrict);

        // Native session metadata retains its serialization order when using PostgreSQL json.
        builder
            .Property(row => row.State)
            .HasConversion(
                state => JsonSerializer.Serialize(state, (JsonSerializerOptions?)null),
                json =>
                    JsonSerializer.Deserialize<HandbookDraftConversationState>(
                        json,
                        (JsonSerializerOptions?)null
                    )!
            )
            .HasColumnType("json");
    }
}
