using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Umbrine.Hiring.Considerations;
using Umbrine.Hiring.Considerations.Preparation;

namespace Umbrine.Hiring.Persistence;

internal sealed class InterviewPreparationConfiguration
    : IEntityTypeConfiguration<InterviewPreparation>
{
    public void Configure(EntityTypeBuilder<InterviewPreparation> builder)
    {
        builder.ToTable("interview_preparations");
        builder.HasKey(x => new
        {
            x.OrganizationId,
            x.ConsiderationId,
            x.ActivityKey,
        });
        builder.Property(x => x.Version).IsConcurrencyToken();
        builder.Property(x => x.SourceVersion).HasMaxLength(64);
        builder.Property(x => x.Name).HasMaxLength(200);
        builder
            .HasOne<Consideration>()
            .WithMany()
            .HasForeignKey(x => new { x.OrganizationId, x.ConsiderationId })
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasMany(x => x.Sections)
            .WithOne()
            .HasForeignKey(x => new
            {
                x.OrganizationId,
                x.ConsiderationId,
                x.ActivityKey,
            })
            .OnDelete(DeleteBehavior.Cascade);
        builder
            .Navigation(x => x.Sections)
            .HasField("sections")
            .UsePropertyAccessMode(PropertyAccessMode.Field)
            .AutoInclude();
    }
}

internal sealed class PreparedSectionConfiguration : IEntityTypeConfiguration<PreparedSection>
{
    public void Configure(EntityTypeBuilder<PreparedSection> builder)
    {
        builder.ToTable("interview_preparation_sections");
        builder.HasKey(x => new
        {
            x.OrganizationId,
            x.ConsiderationId,
            x.ActivityKey,
            x.Key,
        });
        builder.Property(x => x.Key).HasMaxLength(100);
        builder.Property(x => x.Title).HasMaxLength(200);
        builder.Property(x => x.Objective).HasMaxLength(8000);
        builder.Property(x => x.Responsibility).HasMaxLength(200);
        builder.Property(x => x.DeliveryNotes).HasMaxLength(8000);
        builder.Ignore(x => x.CriterionSlugs);
        builder.PrimitiveCollection<string[]>("criterionSlugs").HasColumnName("CriterionSlugs");
        builder.Ignore(x => x.ParticipantIds);
        builder.PrimitiveCollection<Guid[]>("participantIds").HasColumnName("ParticipantIds");
        builder
            .HasMany(x => x.Materials)
            .WithOne()
            .HasForeignKey(x => new
            {
                x.OrganizationId,
                x.ConsiderationId,
                x.ActivityKey,
                x.SectionKey,
            })
            .OnDelete(DeleteBehavior.Cascade);
        builder
            .Navigation(x => x.Materials)
            .HasField("materials")
            .UsePropertyAccessMode(PropertyAccessMode.Field)
            .AutoInclude();
    }
}

internal sealed class PreparedMaterialConfiguration : IEntityTypeConfiguration<PreparedMaterialRow>
{
    public void Configure(EntityTypeBuilder<PreparedMaterialRow> builder)
    {
        builder.ToTable("interview_preparation_materials");
        builder.HasKey(x => new
        {
            x.OrganizationId,
            x.ConsiderationId,
            x.ActivityKey,
            x.SectionKey,
            x.Slug,
        });
        builder.Property(x => x.SectionKey).HasMaxLength(100);
        builder.Property(x => x.Slug).HasMaxLength(100);
        builder.Property(x => x.Rationale).HasMaxLength(4000);
        builder.Property(x => x.DiscussionGuide).HasMaxLength(8000);
    }
}
