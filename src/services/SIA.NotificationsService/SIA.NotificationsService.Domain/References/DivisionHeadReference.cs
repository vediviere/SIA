namespace SIA.NotificationsService.Domain.References;

public sealed class DivisionHeadReference
{
    private DivisionHeadReference()
    {
    }

    public DivisionHeadReference(Guid tenantId, Guid divisionHeadId, Guid personId, DateTime sourceOccurredAtUtc)
    {
        if (tenantId == Guid.Empty)
        {
            throw new ArgumentException("El identificador del tenant es obligatorio.", nameof(tenantId));
        }

        if (divisionHeadId == Guid.Empty)
        {
            throw new ArgumentException("El identificador del jefe de división es obligatorio.", nameof(divisionHeadId));
        }

        if (personId == Guid.Empty)
        {
            throw new ArgumentException("El identificador de la persona es obligatorio.", nameof(personId));
        }

        TenantId = tenantId;
        DivisionHeadId = divisionHeadId;
        PersonId = personId;
        SourceOccurredAtUtc = sourceOccurredAtUtc;
    }

    public Guid TenantId { get; private set; }
    public Guid DivisionHeadId { get; private set; }
    public Guid PersonId { get; private set; }
    public DateTime SourceOccurredAtUtc { get; private set; }

    public bool Apply(Guid personId, DateTime sourceOccurredAtUtc)
    {
        if (sourceOccurredAtUtc < SourceOccurredAtUtc)
        {
            return false;
        }

        if (personId == Guid.Empty)
        {
            throw new ArgumentException("El identificador de la persona es obligatorio.", nameof(personId));
        }

        if (personId != PersonId)
        {
            return false;
        }

        SourceOccurredAtUtc = sourceOccurredAtUtc;
        return true;
    }
}
