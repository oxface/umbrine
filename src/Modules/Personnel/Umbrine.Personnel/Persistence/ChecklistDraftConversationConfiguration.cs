using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Umbrine.Personnel.Checklists;
using Umbrine.Personnel.Checklists.Drafting;

namespace Umbrine.Personnel.Persistence;

internal sealed class ChecklistDraftConversationConfiguration
    : IEntityTypeConfiguration<ChecklistDraftConversationRow>
{
    public void Configure(EntityTypeBuilder<ChecklistDraftConversationRow> builder)
    {
        builder.ToTable("checklist_draft_conversations");
        builder.HasKey(row => new
        {
            row.OrganizationId,
            row.CaseId,
            row.OwnerId,
        });
        builder.Property(row => row.Version).IsConcurrencyToken();
        builder
            .HasOne<ChecklistCaseRecord>()
            .WithMany()
            .HasForeignKey(row => new { row.OrganizationId, row.CaseId })
            .OnDelete(DeleteBehavior.Restrict);
        // Native MAF history reads polymorphic metadata in its original property order.
        builder
            .Property(row => row.State)
            .HasConversion(
                state => JsonSerializer.Serialize(state, (JsonSerializerOptions?)null),
                json =>
                    JsonSerializer.Deserialize<ChecklistDraftConversationState>(
                        json,
                        (JsonSerializerOptions?)null
                    )!
            )
            .HasColumnType("json");
    }
}
