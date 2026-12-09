using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Umbrine.Projects.Catalogue;

namespace Umbrine.Projects.Persistence;

internal sealed class ProjectConfiguration : IEntityTypeConfiguration<ProjectDefinition>
{
    public void Configure(EntityTypeBuilder<ProjectDefinition> builder)
    {
        builder.ToTable("projects", table =>
            table.HasCheckConstraint(
                "CK_projects_time_report_reviewers",
                """
                "TimeReportSubstituteReviewerPersonId" IS NULL
                    OR ("TimeReportReviewerPersonId" IS NOT NULL
                        AND "TimeReportSubstituteReviewerPersonId" <> "TimeReportReviewerPersonId")
                """
            )
        );
        builder.HasKey(project => new { project.OrganizationId, project.Id });
        builder.Property(project => project.ImportSourceKey).HasMaxLength(80).UseCollation("C");
        builder
            .HasIndex(project => new { project.OrganizationId, project.ImportSourceKey })
            .IsUnique()
            .HasDatabaseName("ux_projects_import_source_key");
        builder.Property(project => project.Name).HasMaxLength(200).IsConcurrencyToken();
        builder
            .Property(project => project.Status)
            .HasConversion<int>()
            .HasDefaultValue(Umbrine.Projects.Contracts.ProjectStatus.Active)
            .IsConcurrencyToken();
        builder.Property(project => project.CancellationReason).HasMaxLength(500);
        builder.Property(project => project.ArticlesRevision).IsConcurrencyToken();
        builder.Property(project => project.OwnershipVersion).IsConcurrencyToken();
        builder.HasIndex(project => new { project.OrganizationId, project.OwningDepartmentId });
        builder.Property(project => project.TimeReportReviewerPersonId).IsConcurrencyToken();
        builder.Property(project => project.TimeReportReviewerReadmissionId).IsConcurrencyToken();
        builder
            .Property(project => project.TimeReportSubstituteReviewerReadmissionId)
            .IsConcurrencyToken();
        builder.Property(project => project.OvertimeApproverReadmissionId).IsConcurrencyToken();
        builder.Property(project => project.OvertimeApproverDesignationId).IsConcurrencyToken();
        builder.Property(project => project.TimeReportReviewerDesignationId).IsConcurrencyToken();
        builder.Property(project => project.ManagerPersonId).IsConcurrencyToken();
        builder.Property(project => project.OvertimeApproverPersonId).IsConcurrencyToken();
        builder.HasIndex(project => new
        {
            project.OrganizationId,
            project.OvertimeApproverPersonId,
        });
        builder
            .Property(project => project.TimeReportSubstituteReviewerPersonId)
            .IsConcurrencyToken();
        builder.HasIndex(project => new
        {
            project.OrganizationId,
            project.TimeReportReviewerPersonId,
        });
        builder.HasIndex(project => new
        {
            project.OrganizationId,
            project.TimeReportSubstituteReviewerPersonId,
        });
        builder
            .HasOne<CustomerAccountRecord>()
            .WithMany()
            .HasForeignKey(project => new { project.OrganizationId, project.CustomerAccountId })
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasMany(project => project.Articles)
            .WithOne()
            .HasForeignKey(article => new { article.OrganizationId, article.ProjectId })
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .Navigation(project => project.Articles)
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
