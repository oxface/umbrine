using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Umbrine.Access.Persistence;

internal sealed class WorkflowEmailPreferenceConfiguration
    : IEntityTypeConfiguration<WorkflowEmailPreferenceRow>
{
    public void Configure(EntityTypeBuilder<WorkflowEmailPreferenceRow> builder)
    {
        builder.ToTable("workflow_email_preferences");
        builder.HasKey(row => new { row.OrganizationId, row.UserId });
    }
}
