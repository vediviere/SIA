using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SIA.DocumentsService.Domain.Entities;

namespace SIA.DocumentsService.Infrastructure.Configurations;

public sealed class DocumentConfiguration : IEntityTypeConfiguration<Document>
{
    public void Configure(EntityTypeBuilder<Document> builder)
    {
        builder.ToTable("Documents");

        builder.HasKey(document => document.Id);

        builder.Property(document => document.Id)
            .HasColumnName("DocumentId")
            .ValueGeneratedNever();

        builder.Property(document => document.TenantId)
            .IsRequired();

        builder.Property(document => document.DocumentType)
            .HasConversion<string>()
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(document => document.SourceType)
            .HasMaxLength(Document.SourceTypeMaxLength)
            .IsRequired();

        builder.Property(document => document.SourceId)
            .IsRequired();

        builder.Property(document => document.Version)
            .IsRequired();

        // Alcance para los permisos de consulta (PLAN-09, sección 7).
        builder.Property(document => document.EducationalProgramId)
            .IsRequired();

        builder.Property(document => document.AcademicPeriodId)
            .IsRequired();

        builder.Property(document => document.TeacherId);

        builder.Ignore(document => document.Scope);

        // Foto de datos en JSON (unos KB por versión; ADR-04, sección 2.1).
        builder.Property(document => document.DataSnapshot)
            .IsRequired();

        builder.Property(document => document.TemplateVersion)
            .IsRequired();

        // El membrete con que se emitió la versión no se puede borrar mientras un documento lo use.
        builder.Property(document => document.LetterheadId)
            .IsRequired();

        builder.HasOne<Letterhead>()
            .WithMany()
            .HasForeignKey(document => document.LetterheadId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Property(document => document.Status)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(document => document.CorrelationId)
            .IsRequired();

        builder.Property(document => document.CreatedAtUtc)
            .IsRequired();

        builder.Property(document => document.SupersededAtUtc);

        // Una versión por documento y recurso de origen; evita duplicados si un evento se procesa dos veces.
        builder.HasIndex(document => new
            {
                document.TenantId,
                document.DocumentType,
                document.SourceType,
                document.SourceId,
                document.Version
            })
            .IsUnique();

        builder.HasIndex(document => new { document.TenantId, document.SourceType, document.SourceId });

        // Consultas del docente (sus oficios) y del Jefe de División (oficios de sus programas).
        builder.HasIndex(document => new { document.TenantId, document.TeacherId });
        builder.HasIndex(document => new { document.TenantId, document.EducationalProgramId, document.AcademicPeriodId });
    }
}
