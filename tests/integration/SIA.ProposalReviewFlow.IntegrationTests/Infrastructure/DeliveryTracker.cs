using System.Collections.Concurrent;
using MassTransit;

namespace SIA.ProposalReviewFlow.IntegrationTests.Infrastructure;

/// <summary>
/// Observa el bus de un servicio y avisa cuando termina el consumo de un mensaje concreto (por MessageId), con éxito o
/// con la excepción del consumidor. Evita depender de esperas por inactividad.
/// </summary>
public sealed class DeliveryTracker : IConsumeObserver
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);

    private readonly ConcurrentDictionary<Guid, TaskCompletionSource> _pending = new();

    public async Task WaitAsync(Guid messageId, Func<Task> publish, string description)
    {
        var completion = _pending.GetOrAdd(messageId, _ => new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously));

        await publish();

        try
        {
            await completion.Task.WaitAsync(Timeout);
        }
        catch (TimeoutException)
        {
            throw new TimeoutException($"No terminó el consumo de {description} en {Timeout.TotalSeconds} s.");
        }
        finally
        {
            _pending.TryRemove(messageId, out _);
        }
    }

    public Task PreConsume<T>(ConsumeContext<T> context)
        where T : class
    {
        return Task.CompletedTask;
    }

    public Task PostConsume<T>(ConsumeContext<T> context)
        where T : class
    {
        if (context.MessageId is { } messageId && _pending.TryGetValue(messageId, out var completion))
        {
            completion.TrySetResult();
        }

        return Task.CompletedTask;
    }

    public Task ConsumeFault<T>(ConsumeContext<T> context, Exception exception)
        where T : class
    {
        if (context.MessageId is { } messageId && _pending.TryGetValue(messageId, out var completion))
        {
            completion.TrySetException(new InvalidOperationException($"Falló el consumidor de {typeof(T).Name}.", exception));
        }

        return Task.CompletedTask;
    }
}
