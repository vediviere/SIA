
using SIA.SchedulingService.Application.DTOs.AcademicLoad;
using SIA.SchedulingService.Application.Interfaces.Queries;

namespace SIA.SchedulingService.Application.UseCases.AcademicLoads;

public sealed class GetApprovedByTeacherUseCase
{
    private readonly IAcademicLoadQueries _loadqueries;

    public GetApprovedByTeacherUseCase(IAcademicLoadQueries loadqueries)
    {
        _loadqueries = loadqueries;
    }

    public async Task<IReadOnlyCollection<ApprovedByTeacherDto>> ExecuteloadAsync(Guid tenantId, Guid teacherId, Guid academicPeriodId, CancellationToken cancellationToken)
    {
        var academicloads = await _loadqueries.GetAcademicLoadAprovatedByTeacherAsync(tenantId, teacherId, academicPeriodId, cancellationToken);

        return academicloads.Select(academicLoad => new ApprovedByTeacherDto
        {
            AcademicLoadId = academicLoad.Id,
            ProposalId = academicLoad.ProposalId,
            TeacherId = academicLoad.TeacherId,
            DivisionHeadId = academicLoad.DivisionHeadId,
            AcademicPeriodId = academicLoad.AcademicPeriodId,
            ClassHours = academicLoad.ClassHours,
            SupportHours = academicLoad.SupportHours
        }).ToList();

    }
}