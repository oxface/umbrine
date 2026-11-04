using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Umbrine.Hiring.Contracts.InterviewContent;

namespace Umbrine.Hiring.Persistence;

internal static class InterviewContentTextMapping
{
    internal static void Configure(ComplexPropertyBuilder<InterviewContentText> text)
    {
        text.Property(x => x.Name).HasColumnName("Name").HasMaxLength(200);
        text.Property(x => x.Prompt).HasColumnName("Prompt");
        text.Property(x => x.Concepts).HasColumnName("Concepts");
        text.Property(x => x.PositiveSignals).HasColumnName("PositiveSignals");
        text.Property(x => x.RedFlags).HasColumnName("RedFlags");
        text.Property(x => x.FollowUps).HasColumnName("FollowUps");
        text.Property(x => x.EstimatedMinutes).HasColumnName("EstimatedMinutes");
        text.Property(x => x.TechnologyContext).HasColumnName("TechnologyContext");
    }
}
