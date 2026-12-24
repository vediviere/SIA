using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SIA.NotificationsService.Infrastructure.Persistence.Entities;

namespace SIA.NotificationsService.Infrastructure.Persistence.Configurations;

public sealed class NotificationRecordConfiguration : IEntityTypeConfiguration<NotificationRecord>
{
    public void Configure(EntityTypeBuilder<NotificationRecord> builder)
    {
        builder.ToTable("NotificationRecords", tableBuilder =>
        {
            tableBuilder.HasCheckConstraint("CK_NotificationRecords_Version_Positive", "[Version] > 0");
            tableBuilder.HasCheckConstraint(
                "CK_NotificationRecords_GenerationState",
                "([RecipientUserId] IS NULL AND [GeneratedAtUtc] IS NULL) OR ([RecipientUserId] IS NOT NULL AND [GeneratedAtUtc] IS NOT NULL)");
        });

        builder.HasKey(record => record.Id);

        builder.Property(record => record.Id).HasColumnName("NotificationRecordId").ValueGeneratedNever();
        builder.Property(record => record.SourceEventId).IsRequired();
        builder.Property(record => record.SourceEventType).HasMaxLength(200).IsRequired();
        builder.Property(record => record.TenantId).IsRequired();
        builder.Property(record => record.CorrelationId).IsRequired();
        builder.Property(record => record.OccurredAtUtc).IsRequired();
        builder.Property(record => record.ReceivedAtUtc).IsRequired();
        builder.Property(record => record.RecipientUserId);
        builder.Property(record => record.Message).HasMaxLength(1000).IsRequired();
        builder.Property(record => record.GeneratedAtUtc);
        builder.Property(record => record.ProposalId).IsRequired();
        builder.Property(record => record.EducationalProgramId).IsRequired();
        builder.Property(record => record.AcademicPeriodId).IsRequired();
        builder.Property(record => record.DivisionHeadId).IsRequired();
        builder.Property(record => record.Version).IsRequired();

        builder.HasIndex(record => record.SourceEventId).IsUnique();
        builder.HasIndex(record => record.TenantId);
        builder.HasIndex(record => record.CorrelationId);
        builder.HasIndex(record => new
        {
            record.TenantId,
            record.DivisionHeadId,
            record.GeneratedAtUtc
        });
    }
}
