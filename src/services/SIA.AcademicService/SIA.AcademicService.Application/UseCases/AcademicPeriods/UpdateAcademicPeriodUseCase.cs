using SIA.AcademicService.Application.Common.Exceptions;
using SIA.AcademicService.Application.Interfaces.DataStores;
using SIA.AcademicService.Contracts.IntegrationEvents.AcademicPeriods;
using SIA.AcademicService.Contracts.Requests.AcademicPeriods;
using SIA.AcademicService.Contracts.Responses.AcademicPeriods;

namespace SIA.AcademicService.Application.UseCases.AcademicPeriods;

public sealed class UpdateAcademicPeriodUseCase
{
    private readonly IAcademicPeriodsDataStore _dataStore;
    private readonly TimeProvider _timeProvider;

    public UpdateAcademicPeriodUseCase(IAcademicPeriodsDataStore dataStore, TimeProvider timeProvider)
    {
        _dataStore = dataStore;
        _timeProvider = timeProvider;
    }

    public async Task<UpdateAcademicPeriodResponse> ExecuteAsync(Guid tenantId, Guid id, UpdateAcademicPeriodRequest request, Guid correlationId, CancellationToken cancellationToken)
    {
        var academicPeriod = await _dataStore.GetByIdAsync(id, cancellationToken);

        if (academicPeriod is null || academicPeriod.TenantId != tenantId)
        {
            throw new AcademicPeriodNotFoundException(id);
        }

        var normalizedCode = request.Code.Trim().ToUpperInvariant();

        if (normalizedCode != academicPeriod.Code)
        {
            var codeExists = await _dataStore.AcademicPeriodCodeExistsAsync(academicPeriod.TenantId, normalizedCode, cancellationToken);

            if (codeExists)
            {
                throw new DuplicateAcademicPeriodCodeException(normalizedCode);
            }
        }

        var now = _timeProvider.GetUtcNow().UtcDateTime;

        academicPeriod.Update(
            normalizedCode,
            request.Name,
            request.StartDate,
            request.EndDate,
            request.AcademicLoadProcessStartDate,
            request.AcademicLoadProcessEndDate,
            request.EnrollmentProcessStartDate,
            request.EnrollmentProcessEndDate,
            request.PlanningSubmissionDate,
            request.FirstPartialGradeReportDate,
            request.SecondPartialGradeReportDate,
            request.ThirdPartialGradeReportDate,
            request.FinalMinutesSubmissionDate,
            now);

        var integrationEvent =
            new AcademicPeriodUpdatedIntegrationEvent
            {
                EventId = Guid.NewGuid(),
                CorrelationId = correlationId,
                OccurredAtUtc = now,
                TenantId = academicPeriod.TenantId,
                AcademicPeriodId = academicPeriod.Id,
                Code = academicPeriod.Code,
                Name = academicPeriod.Name,
                StartDate = academicPeriod.StartDate,
                EndDate = academicPeriod.EndDate,
                AcademicLoadProcessStartDate = academicPeriod.AcademicLoadProcessStartDate,
                AcademicLoadProcessEndDate = academicPeriod.AcademicLoadProcessEndDate,
                EnrollmentProcessStartDate = academicPeriod.EnrollmentProcessStartDate,
                EnrollmentProcessEndDate = academicPeriod.EnrollmentProcessEndDate,
                PlanningSubmissionDate = academicPeriod.PlanningSubmissionDate,
                FirstPartialGradeReportDate = academicPeriod.FirstPartialGradeReportDate,
                SecondPartialGradeReportDate = academicPeriod.SecondPartialGradeReportDate,
                ThirdPartialGradeReportDate = academicPeriod.ThirdPartialGradeReportDate,
                FinalMinutesSubmissionDate = academicPeriod.FinalMinutesSubmissionDate,
                Status = academicPeriod.Status,
                Version = 1
            };

        await _dataStore.UpdateAcademicPeriodWithOutboxAsync(academicPeriod, integrationEvent, cancellationToken);

        return new UpdateAcademicPeriodResponse
        {
            Id = academicPeriod.Id,
            TenantId = academicPeriod.TenantId,
            Code = academicPeriod.Code,
            Name = academicPeriod.Name,
            StartDate = academicPeriod.StartDate,
            EndDate = academicPeriod.EndDate,
            AcademicLoadProcessStartDate = academicPeriod.AcademicLoadProcessStartDate,
            AcademicLoadProcessEndDate = academicPeriod.AcademicLoadProcessEndDate,
            EnrollmentProcessStartDate = academicPeriod.EnrollmentProcessStartDate,
            EnrollmentProcessEndDate = academicPeriod.EnrollmentProcessEndDate,
            PlanningSubmissionDate = academicPeriod.PlanningSubmissionDate,
            FirstPartialGradeReportDate = academicPeriod.FirstPartialGradeReportDate,
            SecondPartialGradeReportDate = academicPeriod.SecondPartialGradeReportDate,
            ThirdPartialGradeReportDate = academicPeriod.ThirdPartialGradeReportDate,
            FinalMinutesSubmissionDate = academicPeriod.FinalMinutesSubmissionDate,
            Status = academicPeriod.Status,
            CreatedAtUtc = academicPeriod.CreatedAtUtc,
            UpdatedAtUtc = academicPeriod.UpdatedAtUtc,
            CorrelationId = correlationId
        };
    }
}
