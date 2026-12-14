namespace SIA.DocumentsService.Domain.References;

/// <summary>
/// Vínculo entre una persona de AcademicStaffService y la cuenta institucional con la que inicia sesión (PLAN-11).
/// Permite saber qué persona es el usuario del token (`sub`) sin llamar a otros servicios, para aplicar los
/// permisos de consulta del PLAN-09 (sección 7). El Id es el de la persona; <see cref="ReferenceData.IsActive"/>
/// indica si el vínculo está vigente.
/// </summary>
public sealed class PersonAccountReference : ReferenceData
{
    private PersonAccountReference()
    {
    }

    private PersonAccountReference(Guid personId, Guid tenantId, bool isActive, DateTime occurredAtUtc)
        : base(personId, tenantId, isActive, occurredAtUtc)
    {
    }

    public Guid UserId { get; private set; }

    public static PersonAccountReference Create(Guid personId, Guid tenantId, Guid userId, bool isLinked, DateTime occurredAtUtc)
    {
        var account = new PersonAccountReference(personId, tenantId, isLinked, occurredAtUtc);
        account.UserId = RequiredId(userId, nameof(userId), "La cuenta de la persona");

        return account;
    }

    /// <returns><c>false</c> si el evento es más antiguo que el último aplicado.</returns>
    public bool Apply(Guid userId, bool isLinked, DateTime occurredAtUtc)
    {
        if (occurredAtUtc < SourceOccurredAtUtc)
        {
            return false;
        }

        UserId = RequiredId(userId, nameof(userId), "La cuenta de la persona");

        return TryApply(isLinked, occurredAtUtc);
    }
}
