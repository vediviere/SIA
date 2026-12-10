using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SIA.ReportingService.Domain.Entities;

namespace SIA.ReportingService.Infrastructure.Configurations;

public sealed class ApprovedAcademicLoadConfiguration : IEntityTypeConfiguration<ApprovedAcademicLoad>
{
    public void Configure(EntityTypeBuilder<ApprovedAcademicLoad> builder)
    {
        builder.ToTable("ApprovedAcademicLoads");

        builder.HasKey(load => load.Id);

        builder.Property(load => load.TenantId)
          .IsRequired();

        builder.Property(load => load.AcademicLoadId)
          .IsRequired();

        builder.Property(load => load.ProposalId)
          .IsRequired();

        builder.Property(load => load.EducationalProgramId)
          .IsRequired();

        builder.Property(load => load.AcademicPeriodId)
          .IsRequired();

        builder.Property(load => load.TeacherId)
          .IsRequired();

        builder.Property(load => load.DivisionHeadId);

        builder.Property(load => load.ClassHours)
          .IsRequired();

        builder.Property(load => load.SupportHours)
          .IsRequired();

        builder.Ignore(load => load.TotalHours);

        builder.Property(load => load.IsOfficialized)
          .IsRequired();

        builder.Property(load => load.Version)
          .IsRequired();

        builder.Property(load => load.ApprovedAtUtc)
          .IsRequired();

        builder.Property(load => load.CreatedAtUtc)
          .IsRequired();

        builder.Property(load => load.UpdatedAtUtc);

        builder.HasIndex(load => new { load.TenantId, load.AcademicLoadId })
          .IsUnique();

        builder.HasIndex(load => new { load.TenantId, load.AcademicPeriodId, load.EducationalProgramId });

        builder.HasIndex(load => new { load.TenantId, load.TeacherId });
    }
}