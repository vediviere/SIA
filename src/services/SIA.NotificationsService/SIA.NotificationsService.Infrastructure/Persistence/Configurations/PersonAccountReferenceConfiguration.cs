
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SIA.NotificationsService.Domain.References;

namespace SIA.NotificationsService.Infrastructure.Persistence.Configurations;

public sealed class PersonAccountReferenceConfiguration
    : IEntityTypeConfiguration<PersonAccountReference>
{
    public void Configure(EntityTypeBuilder<PersonAccountReference> builder)
    {
        builder.ToTable("PersonAccountReferences");

        builder.HasKey(reference => new
        {
            reference.TenantId,
            reference.PersonId
        });

        builder.Property(reference => reference.TenantId)
            .IsRequired();

        builder.Property(reference => reference.PersonId)
            .IsRequired();

        builder.Property(reference => reference.UserId)
            .IsRequired();

        builder.Property(reference => reference.IsActive)
            .IsRequired();

        builder.Property(reference => reference.SourceOccurredAtUtc)
            .IsRequired();
    }
}
