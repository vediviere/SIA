namespace SIA.DocumentsService.Domain.Enums;

public enum DocumentStatus
{
    /// <summary>Versión vigente del documento.</summary>
    Current = 1,

    /// <summary>Reemplazada por una versión posterior; se conserva como histórico (PLAN-09, RF-17).</summary>
    Superseded = 2
}
