namespace SIA.TeacherBff.Contracts.AcademicLoad;

public sealed record ApprovedAcademicLoadResponse(
    Guid AcademicLoadId,
    Guid AcademicPeriodId,
    int ClassHours,
    int SupportHours);
