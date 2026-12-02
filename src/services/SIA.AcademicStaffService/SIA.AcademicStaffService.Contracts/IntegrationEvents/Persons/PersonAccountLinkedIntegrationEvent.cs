namespace SIA.AcademicStaffService.Contracts.IntegrationEvents.Persons;

/// <summary>
/// Se creó el vínculo entre una persona y una cuenta institucional (PLAN-11, sección 9).
/// </summary>
public sealed record PersonAccountLinkedIntegrationEvent
{
    public required Guid EventId { get; init; }

    public required Guid CorrelationId { get; init; }

    public required DateTime OccurredAtUtc { get; init; }

    public required Guid TenantId { get; init; }

    public required Guid PersonId { get; init; }

    public required Guid UserId { get; init; }

    /// <summary>
    /// Administrador que hizo el vínculo (`sub` del token).
    /// </summary>
    public required Guid LinkedByUserId { get; init; }

    public int Version { get; init; } = 1;
}
