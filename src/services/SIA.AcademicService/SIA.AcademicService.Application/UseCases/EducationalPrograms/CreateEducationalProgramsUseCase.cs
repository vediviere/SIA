using SIA.AcademicService.Application.Common.Exceptions;
using SIA.AcademicService.Application.Interfaces.DataStores;
using SIA.AcademicService.Contracts.IntegrationEvents.EducationalPrograms;
using SIA.AcademicService.Contracts.Requests.EducationalProgramsRequest;
using SIA.AcademicService.Contracts.Responses.EducationalProgramsResponse;
using SIA.AcademicService.Domain.Entities;

namespace SIA.AcademicService.Application.UseCases.EducationalProgramsUseCase;

public sealed class CreateEducationalProgramsUseCase
{
    private readonly IEducationalProgramDataStore _dataStore;
    private readonly TimeProvider _timeProvider;

    public CreateEducationalProgramsUseCase(IEducationalProgramDataStore dataStore, TimeProvider timeProvider)
    {
        _dataStore = dataStore;
        _timeProvider = timeProvider;
    }

    public async Task<CreateEducationalProgramsResponse> ExecuteAsync(
        Guid tenantId,
        CreateEducationalProgramsRequest request,
        Guid correlationId,
        CancellationToken cancellationToken)
    {
        var normalizedCode = request.Code.Trim().ToUpperInvariant();

        var codeExists = await _dataStore.EducationalProgramCodeExistsAsync(tenantId, normalizedCode, cancellationToken);

        if (codeExists)
        {
            throw new DuplicateEducationalProgramCodeException(normalizedCode);
        }

        var now = _timeProvider.GetUtcNow().UtcDateTime;

        var educationalPrograms = new EducationalProgram(
            tenantId,
            normalizedCode,
            request.Name,
            request.Level,
            now);

        var integrationEvent = new EducationalProgramCreatedIntegrationEvent
        {
            EventId = Guid.NewGuid(),
            CorrelationId = correlationId,
            OccurredAtUtc = now,
            TenantId = educationalPrograms.TenantId,
            EducationalProgramId = educationalPrograms.Id,
            Code = educationalPrograms.Code,
            Name = educationalPrograms.Name,
            Level = educationalPrograms.Level,
            Status = educationalPrograms.Status,
            Version = 1
        };

        await _dataStore.AddEducationalProgramWithOutboxAsync(educationalPrograms, integrationEvent, cancellationToken);

        return new CreateEducationalProgramsResponse
        {
            Id = educationalPrograms.Id,
            TenantId = educationalPrograms.TenantId,
            Code = educationalPrograms.Code,
            Name = educationalPrograms.Name,
            Level = educationalPrograms.Level,
            Status = educationalPrograms.Status,
            CreatedAtUtc = educationalPrograms.CreatedAtUtc
        };
    }
}
