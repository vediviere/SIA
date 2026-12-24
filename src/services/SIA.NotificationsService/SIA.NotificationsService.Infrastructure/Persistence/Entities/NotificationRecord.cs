namespace SIA.NotificationsService.Infrastructure.Persistence.Entities;

public sealed class NotificationRecord
{
    private NotificationRecord()
    {
    }

    public NotificationRecord(
        Guid sourceEventId,
        string sourceEventType,
        Guid tenantId,
        Guid correlationId,
        DateTime occurredAtUtc,
        Guid proposalId,
        Guid educationalProgramId,
        Guid academicPeriodId,
        Guid divisionHeadId,
        int version,
        string message)
    {
        ValidateIdentifier(sourceEventId, nameof(sourceEventId));
        ValidateRequiredString(sourceEventType, nameof(sourceEventType));
        ValidateIdentifier(tenantId, nameof(tenantId));
        ValidateIdentifier(correlationId, nameof(correlationId));
        ValidateIdentifier(proposalId, nameof(proposalId));
        ValidateIdentifier(educationalProgramId, nameof(educationalProgramId));
        ValidateIdentifier(academicPeriodId, nameof(academicPeriodId));
        ValidateIdentifier(divisionHeadId, nameof(divisionHeadId));
        ValidateRequiredString(message, nameof(message));

        if (version <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(version), "La versión debe ser mayor que cero.");
        }

        Id = Guid.NewGuid();
        SourceEventId = sourceEventId;
        SourceEventType = sourceEventType.Trim();
        TenantId = tenantId;
        CorrelationId = correlationId;
        OccurredAtUtc = occurredAtUtc;
        ReceivedAtUtc = DateTime.UtcNow;
        ProposalId = proposalId;
        EducationalProgramId = educationalProgramId;
        AcademicPeriodId = academicPeriodId;
        DivisionHeadId = divisionHeadId;
        Version = version;
        Message = message.Trim();
    }

    public Guid Id { get; private set; }
    public Guid SourceEventId { get; private set; }
    public string SourceEventType { get; private set; } = string.Empty;
    public Guid TenantId { get; private set; }
    public Guid CorrelationId { get; private set; }
    public DateTime OccurredAtUtc { get; private set; }
    public DateTime ReceivedAtUtc { get; private set; }
    public Guid? RecipientUserId { get; private set; }
    public string Message { get; private set; } = string.Empty;
    public DateTime? GeneratedAtUtc { get; private set; }
    public Guid ProposalId { get; private set; }
    public Guid EducationalProgramId { get; private set; }
    public Guid AcademicPeriodId { get; private set; }
    public Guid DivisionHeadId { get; private set; }
    public int Version { get; private set; }

    public bool IsPending => RecipientUserId is null && GeneratedAtUtc is null;

    public bool MarkAsGenerated(Guid recipientUserId, DateTime generatedAtUtc)
    {
        ValidateIdentifier(recipientUserId, nameof(recipientUserId));

        if (generatedAtUtc == default)
        {
            throw new ArgumentException("La fecha de generación es obligatoria.", nameof(generatedAtUtc));
        }

        if (!IsPending)
        {
            return false;
        }

        RecipientUserId = recipientUserId;
        GeneratedAtUtc = generatedAtUtc;
        return true;
    }

    private static void ValidateIdentifier(Guid value, string parameterName)
    {
        if (value == Guid.Empty)
        {
            throw new ArgumentException("El identificador es obligatorio.", parameterName);
        }
    }

    private static void ValidateRequiredString(string value, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("El texto es obligatorio.", parameterName);
        }
    }
}
