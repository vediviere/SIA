using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SIA.NotificationsService.Domain.References;

namespace SIA.NotificationsService.Infrastructure.Persistence.Configurations;

public sealed class DivisionHeadReferenceConfiguration : IEntityTypeConfiguration<DivisionHeadReference>
{
    public void Configure(EntityTypeBuilder<DivisionHeadReference> builder)
    {
        builder.ToTable("DivisionHeadReferences");
        builder.HasKey(reference => new { reference.TenantId, reference.DivisionHeadId });
        builder.Property(reference => reference.TenantId).IsRequired();
        builder.Property(reference => reference.DivisionHeadId).IsRequired();
        builder.Property(reference => reference.PersonId).IsRequired();
        builder.Property(reference => reference.SourceOccurredAtUtc).IsRequired();
    }
}
