using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SIA.SchedulingService.Infrastructure.Persistence.Entities;

namespace SIA.SchedulingService.Infrastructure.Persistence.Configurations;

public sealed class SubjectProjectionConfiguration : IEntityTypeConfiguration<SubjectProjection>
{
    public void Configure(EntityTypeBuilder<SubjectProjection> builder)
    {
        builder.ToTable("SubjectProjections");

        builder.HasKey(subject => new { subject.TenantId, subject.SubjectId });

        builder.Property(subject => subject.TheoryHours).IsRequired();
        builder.Property(subject => subject.PracticeHours).IsRequired();
        builder.Property(subject => subject.Credits).IsRequired();
        builder.Property(subject => subject.Status).IsRequired();
        builder.Property(subject => subject.LastOccurredAtUtc).IsRequired();
    }
}
