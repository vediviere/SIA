
namespace SIA.NotificationsService.Domain.References;

public sealed class PersonAccountReference
{
    private PersonAccountReference()
    {
    }

    public PersonAccountReference(
        Guid tenantId,
        Guid personId,
        Guid userId,
        bool isActive,
        DateTime sourceOccurredAtUtc)
    {
        if (tenantId == Guid.Empty)
        {
            throw new ArgumentException(
                "El identificador del tenant es obligatorio.",
                nameof(tenantId));
        }

        if (personId == Guid.Empty)
        {
            throw new ArgumentException(
                "El identificador de la persona es obligatorio.",
                nameof(personId));
        }

        if (userId == Guid.Empty)
        {
            throw new ArgumentException(
                "El identificador del usuario es obligatorio.",
                nameof(userId));
        }

        TenantId = tenantId;
        PersonId = personId;
        UserId = userId;
        IsActive = isActive;
        SourceOccurredAtUtc = sourceOccurredAtUtc;
    }

    public Guid TenantId { get; private set; }
    public Guid PersonId { get; private set; }
    public Guid UserId { get; private set; }
    public bool IsActive { get; private set; }
    public DateTime SourceOccurredAtUtc { get; private set; }

    public bool Apply(
        Guid userId,
        bool isActive,
        DateTime sourceOccurredAtUtc)
    {
        if (sourceOccurredAtUtc < SourceOccurredAtUtc)
        {
            return false;
        }

        if (userId == Guid.Empty)
        {
            throw new ArgumentException(
                "El identificador del usuario es obligatorio.",
                nameof(userId));
        }

        UserId = userId;
        IsActive = isActive;
        SourceOccurredAtUtc = sourceOccurredAtUtc;

        return true;
    }
}
