namespace SIA.NotificationsService.Infrastructure.Persistence.Entities;

public sealed class InboxMessage
{
    private InboxMessage()
    {
    }

    public InboxMessage(Guid id, string eventType, string sourceService, Guid tenantId, Guid correlationId)
    {
        if (id == Guid.Empty)
        {
            throw new ArgumentException("El identificador del evento es obligatorio.", nameof(id));
        }

        ValidateRequiredString(eventType, nameof(eventType));
        ValidateRequiredString(sourceService, nameof(sourceService));

        if (tenantId == Guid.Empty)
        {
            throw new ArgumentException("El identificador del tenant es obligatorio.", nameof(tenantId));
        }

        if (correlationId == Guid.Empty)
        {
            throw new ArgumentException("El identificador de correlación es obligatorio.", nameof(correlationId));
        }

        Id = id;
        EventType = eventType.Trim();
        SourceService = sourceService.Trim();
        TenantId = tenantId;
        CorrelationId = correlationId;
        ReceivedAtUtc = DateTime.UtcNow;
    }

    public Guid Id { get; private set; }
    public string EventType { get; private set; } = string.Empty;
    public string SourceService { get; private set; } = string.Empty;
    public Guid TenantId { get; private set; }
    public Guid CorrelationId { get; private set; }
    public DateTime ReceivedAtUtc { get; private set; }
    public DateTime? ProcessedAtUtc { get; private set; }
    public int RetryCount { get; private set; }
    public string? Error { get; private set; }

    public void MarkAsProcessed()
    {
        ProcessedAtUtc = DateTime.UtcNow;
        Error = null;
    }

    public void MarkAsFailed(string error)
    {
        if (ProcessedAtUtc.HasValue)
        {
            throw new InvalidOperationException("Un mensaje procesado no puede marcarse como fallido.");
        }

        ValidateRequiredString(error, nameof(error));
        RetryCount++;
        Error = error;
    }

    private static void ValidateRequiredString(string value, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("El texto es obligatorio.", parameterName);
        }
    }
}
