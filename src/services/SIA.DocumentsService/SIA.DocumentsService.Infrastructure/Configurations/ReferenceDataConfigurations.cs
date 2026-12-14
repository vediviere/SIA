using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SIA.DocumentsService.Domain.References;

namespace SIA.DocumentsService.Infrastructure.Configurations;

// Copias locales de datos de referencia (ADR-04, sección 6). El Id es el mismo del servicio de origen.

internal static class ReferenceDataMapping
{
    public static void ConfigureReference<TReference>(this EntityTypeBuilder<TReference> builder, string table, string idColumn)
        where TReference : ReferenceData
    {
        builder.ToTable(table);

        builder.HasKey(reference => reference.Id);

        builder.Property(reference => reference.Id)
            .HasColumnName(idColumn)
            .ValueGeneratedNever();

        builder.Property(reference => reference.TenantId)
            .IsRequired();

        builder.Property(reference => reference.IsActive)
            .IsRequired();

        builder.Property(reference => reference.SourceOccurredAtUtc)
            .IsRequired();

        builder.HasIndex(reference => reference.TenantId);
    }
}

public sealed class PersonReferenceConfiguration : IEntityTypeConfiguration<PersonReference>
{
    public void Configure(EntityTypeBuilder<PersonReference> builder)
    {
        builder.ConfigureReference("PersonReferences", "PersonId");

        builder.Property(person => person.FirstName).HasMaxLength(PersonReference.NameMaxLength).IsRequired();
        builder.Property(person => person.PaternalLastName).HasMaxLength(PersonReference.NameMaxLength).IsRequired();
        builder.Property(person => person.MaternalLastName).HasMaxLength(PersonReference.NameMaxLength).IsRequired();
        builder.Property(person => person.AcademicDegree).HasMaxLength(PersonReference.AcademicDegreeMaxLength).IsRequired();

        builder.Ignore(person => person.FullName);
    }
}

public sealed class PersonAccountReferenceConfiguration : IEntityTypeConfiguration<PersonAccountReference>
{
    public void Configure(EntityTypeBuilder<PersonAccountReference> builder)
    {
        builder.ConfigureReference("PersonAccountReferences", "PersonId");

        builder.Property(account => account.UserId).IsRequired();

        // Cada consulta de documentos resuelve la persona a partir del usuario del token.
        builder.HasIndex(account => new { account.TenantId, account.UserId });
    }
}

public sealed class TeacherReferenceConfiguration : IEntityTypeConfiguration<TeacherReference>
{
    public void Configure(EntityTypeBuilder<TeacherReference> builder)
    {
        builder.ConfigureReference("TeacherReferences", "TeacherId");

        builder.Property(teacher => teacher.PersonId).IsRequired();
        builder.Property(teacher => teacher.ContractType).HasMaxLength(TeacherReference.ContractTypeMaxLength).IsRequired();
    }
}

public sealed class DivisionHeadReferenceConfiguration : IEntityTypeConfiguration<DivisionHeadReference>
{
    public void Configure(EntityTypeBuilder<DivisionHeadReference> builder)
    {
        builder.ConfigureReference("DivisionHeadReferences", "DivisionHeadId");

        builder.Property(divisionHead => divisionHead.EducationalProgramId).IsRequired();
        builder.Property(divisionHead => divisionHead.PersonId).IsRequired();

        // El oficio busca al Jefe de División vigente de un programa.
        builder.HasIndex(divisionHead => new { divisionHead.TenantId, divisionHead.EducationalProgramId });
    }
}

public sealed class AcademicPeriodReferenceConfiguration : IEntityTypeConfiguration<AcademicPeriodReference>
{
    public void Configure(EntityTypeBuilder<AcademicPeriodReference> builder)
    {
        builder.ConfigureReference("AcademicPeriodReferences", "AcademicPeriodId");

        builder.Property(period => period.Code).HasMaxLength(AcademicPeriodReference.CodeMaxLength).IsRequired();
        builder.Property(period => period.Name).HasMaxLength(AcademicPeriodReference.NameMaxLength).IsRequired();
        builder.Property(period => period.StartDate).IsRequired();
        builder.Property(period => period.EndDate).IsRequired();
        builder.Property(period => period.PlanningSubmissionDate).IsRequired();
        builder.Property(period => period.FirstPartialGradeReportDate).IsRequired();
        builder.Property(period => period.SecondPartialGradeReportDate).IsRequired();
        builder.Property(period => period.ThirdPartialGradeReportDate).IsRequired();
        builder.Property(period => period.FinalMinutesSubmissionDate).IsRequired();
    }
}

public sealed class EducationalProgramReferenceConfiguration : IEntityTypeConfiguration<EducationalProgramReference>
{
    public void Configure(EntityTypeBuilder<EducationalProgramReference> builder)
    {
        builder.ConfigureReference("EducationalProgramReferences", "EducationalProgramId");

        builder.Property(program => program.Code).HasMaxLength(EducationalProgramReference.CodeMaxLength).IsRequired();
        builder.Property(program => program.Name).HasMaxLength(EducationalProgramReference.NameMaxLength).IsRequired();
        builder.Property(program => program.Level).HasMaxLength(EducationalProgramReference.LevelMaxLength).IsRequired();
    }
}

public sealed class SubjectReferenceConfiguration : IEntityTypeConfiguration<SubjectReference>
{
    public void Configure(EntityTypeBuilder<SubjectReference> builder)
    {
        builder.ConfigureReference("SubjectReferences", "SubjectId");

        builder.Property(subject => subject.Code).HasMaxLength(SubjectReference.CodeMaxLength).IsRequired();
        builder.Property(subject => subject.Name).HasMaxLength(SubjectReference.NameMaxLength).IsRequired();
        builder.Property(subject => subject.TheoryHours).IsRequired();
        builder.Property(subject => subject.PracticeHours).IsRequired();
        builder.Property(subject => subject.Credits).IsRequired();
    }
}
