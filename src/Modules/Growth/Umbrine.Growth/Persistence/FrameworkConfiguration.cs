using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Umbrine.Growth.Framework;

namespace Umbrine.Growth.Persistence;

internal sealed class SkillConfiguration : IEntityTypeConfiguration<Skill>
{
    public void Configure(EntityTypeBuilder<Skill> builder)
    {
        builder.ToTable("skills");
        builder.HasKey(x => new { x.OrganizationId, x.Id });
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.Slug).HasMaxLength(100).UseCollation("C");
        builder.HasIndex(x => new { x.OrganizationId, x.Slug }).IsUnique();
        builder.Property(x => x.Version).IsConcurrencyToken();
    }
}

internal sealed class SkillRevisionConfiguration : IEntityTypeConfiguration<SkillRevisionRow>
{
    public void Configure(EntityTypeBuilder<SkillRevisionRow> builder)
    {
        builder.ToTable("skill_revisions");
        builder.HasKey(x => new
        {
            x.OrganizationId,
            x.SkillId,
            x.Number,
        });
        builder.Property(x => x.Name).HasMaxLength(200).UseCollation("C");
        builder.Property(x => x.Description).HasMaxLength(16000);
        builder.Property(x => x.SourceText).HasMaxLength(1000000);
        builder
            .HasOne<Skill>()
            .WithMany()
            .HasForeignKey(x => new { x.OrganizationId, x.SkillId })
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasMany(x => x.Levels)
            .WithOne()
            .HasForeignKey(x => new
            {
                x.OrganizationId,
                x.SkillId,
                x.Revision,
            })
            .OnDelete(DeleteBehavior.Cascade);
        builder
            .Navigation(x => x.Levels)
            .HasField("levels")
            .UsePropertyAccessMode(PropertyAccessMode.Field)
            .AutoInclude();
    }
}

internal sealed class SkillLevelConfiguration : IEntityTypeConfiguration<SkillLevel>
{
    public void Configure(EntityTypeBuilder<SkillLevel> builder)
    {
        builder.ToTable("skill_levels");
        builder.HasKey(x => new
        {
            x.OrganizationId,
            x.SkillId,
            x.Revision,
            x.Key,
        });
        builder.Property(x => x.Key).HasMaxLength(100);
        builder.Property(x => x.Label).HasMaxLength(100);
        builder.Property(x => x.Description).HasMaxLength(16000);
        builder.Property(x => x.LowerLevelExceptions).HasMaxLength(8000);
        builder
            .HasMany(x => x.Points)
            .WithOne()
            .HasForeignKey(x => new
            {
                x.OrganizationId,
                x.SkillId,
                x.Revision,
                x.LevelKey,
            })
            .OnDelete(DeleteBehavior.Cascade);
        builder
            .Navigation(x => x.Points)
            .HasField("points")
            .UsePropertyAccessMode(PropertyAccessMode.Field)
            .AutoInclude();
    }
}

internal sealed class SkillPointConfiguration : IEntityTypeConfiguration<SkillPoint>
{
    public void Configure(EntityTypeBuilder<SkillPoint> builder)
    {
        builder.ToTable("skill_points");
        builder.HasKey(x => new
        {
            x.OrganizationId,
            x.SkillId,
            x.Revision,
            x.LevelKey,
            x.Key,
        });
        builder.Property(x => x.Key).HasMaxLength(100);
        builder.Property(x => x.LevelKey).HasMaxLength(100);
        builder.Property(x => x.Description).HasMaxLength(16000);
        builder.Property(x => x.RequiredXp).HasPrecision(12, 4);
    }
}

internal sealed class SkillTagConfiguration : IEntityTypeConfiguration<SkillTagRow>
{
    public void Configure(EntityTypeBuilder<SkillTagRow> builder)
    {
        builder.ToTable("tags");
        builder.HasKey(x => new { x.OrganizationId, x.Id });
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.Name).HasMaxLength(100);
        builder.Property(x => x.Group).HasMaxLength(100);
        builder.Property(x => x.NormalizedName).HasMaxLength(100);
        builder.Property(x => x.NormalizedGroup).HasMaxLength(100);
        builder.Property(x => x.Version).IsConcurrencyToken();
        builder
            .HasIndex(x => new
            {
                x.OrganizationId,
                x.NormalizedGroup,
                x.NormalizedName,
            })
            .IsUnique();
    }
}

internal sealed class SkillTagAssignmentConfiguration : IEntityTypeConfiguration<SkillTagAssignment>
{
    public void Configure(EntityTypeBuilder<SkillTagAssignment> builder)
    {
        builder.ToTable("skill_tags");
        builder.HasKey(x => new
        {
            x.OrganizationId,
            x.SkillId,
            x.TagId,
        });
        builder
            .HasOne<Skill>()
            .WithMany()
            .HasForeignKey(x => new { x.OrganizationId, x.SkillId })
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<SkillTagRow>()
            .WithMany()
            .HasForeignKey(x => new { x.OrganizationId, x.TagId })
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class TargetProfileConfiguration : IEntityTypeConfiguration<TargetProfile>
{
    public void Configure(EntityTypeBuilder<TargetProfile> builder)
    {
        builder.ToTable("target_profiles");
        builder.HasKey(x => new { x.OrganizationId, x.Id });
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.Slug).HasMaxLength(100).UseCollation("C");
        builder.HasIndex(x => new { x.OrganizationId, x.Slug }).IsUnique();
        builder.Property(x => x.Version).IsConcurrencyToken();
    }
}

internal sealed class TargetProfileRevisionConfiguration
    : IEntityTypeConfiguration<TargetProfileRevisionRow>
{
    public void Configure(EntityTypeBuilder<TargetProfileRevisionRow> builder)
    {
        builder.ToTable("target_profile_revisions");
        builder.HasKey(x => new
        {
            x.OrganizationId,
            x.ProfileId,
            x.Number,
        });
        builder.Property(x => x.Name).HasMaxLength(200).UseCollation("C");
        builder.Property(x => x.Description).HasMaxLength(16000);
        builder.Property(x => x.SourceText).HasMaxLength(1000000);
        builder
            .HasOne<TargetProfile>()
            .WithMany()
            .HasForeignKey(x => new { x.OrganizationId, x.ProfileId })
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasMany(x => x.Requirements)
            .WithOne()
            .HasForeignKey(x => new
            {
                x.OrganizationId,
                x.ProfileId,
                x.Revision,
            })
            .OnDelete(DeleteBehavior.Cascade);
        builder
            .Navigation(x => x.Requirements)
            .HasField("requirements")
            .UsePropertyAccessMode(PropertyAccessMode.Field)
            .AutoInclude();
    }
}

internal sealed class TargetProfileRequirementConfiguration
    : IEntityTypeConfiguration<TargetProfileRequirement>
{
    public void Configure(EntityTypeBuilder<TargetProfileRequirement> builder)
    {
        builder.ToTable("target_profile_requirements");
        builder.HasKey(x => new
        {
            x.OrganizationId,
            x.ProfileId,
            x.Revision,
            x.SkillId,
        });
        builder.Property(x => x.SkillSlug).HasMaxLength(100);
        builder.Property(x => x.LevelKey).HasMaxLength(100);
        builder
            .HasOne<SkillLevel>()
            .WithMany()
            .HasForeignKey(x => new
            {
                x.OrganizationId,
                x.SkillId,
                x.SkillRevision,
                x.LevelKey,
            })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
