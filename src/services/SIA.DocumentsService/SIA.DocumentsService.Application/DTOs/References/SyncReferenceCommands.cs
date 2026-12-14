using SIA.DocumentsService.Domain.References;

namespace SIA.DocumentsService.Application.DTOs.References;

// Datos que llegan en los eventos de creación y actualización de cada servicio de origen (ADR-04, sección 6).

public sealed record SyncPersonReferenceCommand(
    Guid TenantId,
    Guid PersonId,
    string FirstName,
    string PaternalLastName,
    string MaternalLastName,
    string AcademicDegree,
    bool IsActive,
    DateTime OccurredAtUtc);

public sealed record SyncPersonAccountReferenceCommand(
    Guid TenantId,
    Guid PersonId,
    Guid UserId,
    bool IsLinked,
    DateTime OccurredAtUtc);

public sealed record SyncTeacherReferenceCommand(
    Guid TenantId,
    Guid TeacherId,
    Guid PersonId,
    string ContractType,
    bool IsActive,
    DateTime OccurredAtUtc);

public sealed record SyncDivisionHeadReferenceCommand(
    Guid TenantId,
    Guid DivisionHeadId,
    Guid EducationalProgramId,
    Guid PersonId,
    bool IsActive,
    DateTime OccurredAtUtc);

public sealed record SyncAcademicPeriodReferenceCommand(
    Guid TenantId,
    Guid AcademicPeriodId,
    AcademicPeriodData Data,
    bool IsActive,
    DateTime OccurredAtUtc);

public sealed record SyncEducationalProgramReferenceCommand(
    Guid TenantId,
    Guid EducationalProgramId,
    string Code,
    string Name,
    string Level,
    bool IsActive,
    DateTime OccurredAtUtc);

public sealed record SyncSubjectReferenceCommand(
    Guid TenantId,
    Guid SubjectId,
    string Code,
    string Name,
    int TheoryHours,
    int PracticeHours,
    int Credits,
    bool IsActive,
    DateTime OccurredAtUtc);
