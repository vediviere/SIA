namespace SIA.TeacherBff.Clients.Scheduling;

public sealed record ApprovedAcademicLoadDto(
    Guid AcademicLoadId,
    Guid ProposalId,
    Guid TeacherId,
    Guid DivisionHeadId,
    Guid AcademicPeriodId,
    int ClassHours,
    int SupportHours);
