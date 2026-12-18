using SIA.AcademicService.Application.Common.Exceptions;
using SIA.AcademicService.Application.Interfaces.DataStores;
using SIA.AcademicService.Contracts.IntegrationEvents.EducationalPrograms;
using SIA.AcademicService.Contracts.Requests.EducationalProgramsRequest;
using SIA.AcademicService.Contracts.Responses.EducationalProgramsResponse;

namespace SIA.AcademicService.Application.UseCases.EducationalProgramsUseCase;

public sealed class UpdateEducationalProgramsUseCase
{
    private readonly IEducationalProgramDataStore _dataStore;
    private readonly TimeProvider _timeProvider;

    public UpdateEducationalProgramsUseCase(IEducationalProgramDataStore dataStore, TimeProvider timeProvider)
    {
        _dataStore = dataStore;
        _timeProvider = timeProvider;
    }

    public async Task<UpdateEducationalProgramsResponse> ExecuteAsync(
        Guid tenantId,
        Guid id,
        UpdateEducationalProgramsRequest request,
        Guid correlationId,
        CancellationToken cancellationToken)
    {
        var entity = await _dataStore.GetByIdAsync(tenantId, id, cancellationToken);

        if (entity is null)
        {
            throw new EducationalProgramNotFoundException(id);
        }

        var now = _timeProvider.GetUtcNow().UtcDateTime;
        entity.UpdateDetails(request.Code, request.Name, request.Level, now);

        var integrationEvent = new EducationalProgramUpdatedIntegrationEvent
        {
            EventId = Guid.NewGuid(),
            CorrelationId = correlationId,
            OccurredAtUtc = now,
            TenantId = entity.TenantId,
            EducationalProgramId = entity.Id,
            Code = entity.Code,
            Name = entity.Name,
            Level = entity.Level,
            Status = entity.Status,
            Version = 1
        };

        await _dataStore.UpdateEducationalProgramWithOutboxAsync(entity, integrationEvent, cancellationToken);

        return new UpdateEducationalProgramsResponse
        {
            Id = entity.Id,
            TenantId = entity.TenantId,
            Code = entity.Code,
            Name = entity.Name,
            Level = entity.Level,
            Status = entity.Status,
            UpdatedAtUtc = entity.UpdatedAtUtc ?? now
        };
    }
}
