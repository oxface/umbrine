using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Umbrine.Hiring.InterviewMethods;

namespace Umbrine.Hiring.Persistence;

internal sealed class OrganizationInterviewMethodConfiguration
    : IEntityTypeConfiguration<OrganizationInterviewMethod>
{
    public void Configure(EntityTypeBuilder<OrganizationInterviewMethod> builder)
    {
        builder.ToTable("organization_interview_methods");
        builder.HasKey(x => x.OrganizationId);
        builder.Property(x => x.Version).IsConcurrencyToken();
        builder.Property(x => x.Instructions).HasMaxLength(16000);
    }
}

internal sealed class PersonalInterviewMethodConfiguration
    : IEntityTypeConfiguration<PersonalInterviewMethod>
{
    public void Configure(EntityTypeBuilder<PersonalInterviewMethod> builder)
    {
        builder.ToTable("personal_interview_methods");
        builder.HasKey(x => new { x.OrganizationId, x.OwnerId });
        builder.Property(x => x.Version).IsConcurrencyToken();
        builder.Property(x => x.Instructions).HasMaxLength(16000);
    }
}
