using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Umbrine.TimeReporting.Persistence;

internal sealed class OrganizationReportingSettingsConfiguration
    : IEntityTypeConfiguration<OrganizationReportingSettings>
{
    public void Configure(EntityTypeBuilder<OrganizationReportingSettings> builder)
    {
        builder.ToTable("settings");
        builder.HasKey(settings => settings.OrganizationId);
        builder.Property(settings => settings.OrganizationId).ValueGeneratedNever();
        builder.Property(settings => settings.Version).IsConcurrencyToken();
        builder
            .Property(settings => settings.Policy)
            .HasConversion(
                policy => JsonSerializer.Serialize(policy, (JsonSerializerOptions?)null),
                json =>
                    JsonSerializer.Deserialize<ReportingPolicy>(json, (JsonSerializerOptions?)null)!
            )
            .HasColumnType("jsonb");
        builder
            .Property(settings => settings.DeadlineRevisions)
            .HasConversion(
                rules => JsonSerializer.Serialize(rules, (JsonSerializerOptions?)null),
                json =>
                    JsonSerializer.Deserialize<ReportingDeadlineRevision[]>(
                        json,
                        (JsonSerializerOptions?)null
                    )
            )
            .HasColumnType("jsonb");
    }
}
