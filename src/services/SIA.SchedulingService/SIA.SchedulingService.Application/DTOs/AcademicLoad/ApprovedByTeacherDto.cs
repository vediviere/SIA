
namespace SIA.SchedulingService.Application.DTOs.AcademicLoad;

public sealed class ApprovedByTeacherDto
{
    public Guid AcademicLoadId { get; init; }
    public Guid ProposalId { get; init; }
    public Guid TeacherId { get; init; }
    public Guid DivisionHeadId { get; init; }
    public Guid AcademicPeriodId { get; init; }
    public int ClassHours { get; init; }
    public int SupportHours { get; init; }
}