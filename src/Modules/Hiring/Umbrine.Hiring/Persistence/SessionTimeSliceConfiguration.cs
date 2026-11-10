using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Umbrine.Hiring.Interviews;

namespace Umbrine.Hiring.Persistence;

internal sealed class SessionTimeSliceConfiguration : IEntityTypeConfiguration<SessionTimeSlice>
{
    public void Configure(EntityTypeBuilder<SessionTimeSlice> builder)
    {
        builder.ToTable("interview_time_slices");
        builder.HasKey(x => new { x.OrganizationId, x.Id });
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.SectionKey).HasMaxLength(100);
        builder.Property(x => x.MaterialSlug).HasMaxLength(100);
        builder.HasIndex(x => new { x.OrganizationId, x.SessionId });
    }
}
