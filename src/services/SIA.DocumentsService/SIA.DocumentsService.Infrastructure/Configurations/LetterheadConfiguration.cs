using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SIA.DocumentsService.Domain.Entities;

namespace SIA.DocumentsService.Infrastructure.Configurations;

public sealed class LetterheadConfiguration : IEntityTypeConfiguration<Letterhead>
{
    public void Configure(EntityTypeBuilder<Letterhead> builder)
    {
        builder.ToTable("Letterheads");

        builder.HasKey(letterhead => letterhead.Id);

        builder.Property(letterhead => letterhead.Id)
            .HasColumnName("LetterheadId")
            .ValueGeneratedNever();

        builder.Property(letterhead => letterhead.TenantId).IsRequired();
        builder.Property(letterhead => letterhead.ValidFrom).IsRequired();
        builder.Property(letterhead => letterhead.InstitutionName).HasMaxLength(Letterhead.InstitutionNameMaxLength).IsRequired();
        builder.Property(letterhead => letterhead.Place).HasMaxLength(Letterhead.PlaceMaxLength).IsRequired();
        builder.Property(letterhead => letterhead.UploadedByUserId).IsRequired();
        builder.Property(letterhead => letterhead.CreatedAtUtc).IsRequired();

        // Las imágenes viven en la misma fila (máximo 1 MB cada una; pocas por tenant y semestre).
        // Las consultas de listado proyectan sin leer los bytes.
        builder.OwnsOne(letterhead => letterhead.HeaderImage, image =>
        {
            image.Property(value => value.Content).HasColumnName("HeaderImageContent").IsRequired();
            image.Property(value => value.ContentType).HasColumnName("HeaderImageContentType").HasMaxLength(20).IsRequired();
        });
        builder.Navigation(letterhead => letterhead.HeaderImage).IsRequired();

        builder.OwnsOne(letterhead => letterhead.FooterImage, image =>
        {
            image.Property(value => value.Content).HasColumnName("FooterImageContent");
            image.Property(value => value.ContentType).HasColumnName("FooterImageContentType").HasMaxLength(20);
        });

        // Un membrete por fecha de vigencia y tenant; también sirve para buscar el vigente en una fecha.
        builder.HasIndex(letterhead => new { letterhead.TenantId, letterhead.ValidFrom }).IsUnique();
    }
}
