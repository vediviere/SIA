namespace SIA.BuildingBlocks.Application.Tenancy;

/// <summary>
/// Fija el tenant cuando no hay una solicitud HTTP: consumidores de eventos y procesos en segundo plano.
/// <code>
/// using (tenantScope.Begin(message.TenantId))
/// {
///     // consultas y escrituras de ese tenant
/// }
/// </code>
/// El valor fluye con el contexto asíncrono y se restaura al salir del bloque.
/// </summary>
public sealed class TenantScope
{
    private static readonly AsyncLocal<Guid?> CurrentValue = new();

    public Guid? Current => CurrentValue.Value;

    public IDisposable Begin(Guid tenantId)
    {
        if (tenantId == Guid.Empty)
        {
            throw new ArgumentException("El tenant es obligatorio.", nameof(tenantId));
        }

        var previous = CurrentValue.Value;
        CurrentValue.Value = tenantId;

        return new Restore(previous);
    }

    private sealed class Restore(Guid? previous) : IDisposable
    {
        private bool _disposed;

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            CurrentValue.Value = previous;
            _disposed = true;
        }
    }
}
