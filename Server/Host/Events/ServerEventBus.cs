using Runepawn.Contracts.Server;

namespace Runepawn.Server.Host.Events;

/// <summary>Calls the handlers one after another, in registration order, in a scope of their own.</summary>
internal sealed class ServerEventBus(IServiceScopeFactory scopes, ILogger<ServerEventBus> logger) : IServerEventBus
{
    public async Task PublishAsync<TEvent>(TEvent serverEvent, CancellationToken cancellationToken = default)
        where TEvent : IServerEvent
    {
        // Handlers are found by TEvent, so publishing through a base type would silently reach nobody.
        if (serverEvent.GetType() != typeof(TEvent))
            throw new ArgumentException($"Publish {serverEvent.GetType().Name} under its own type, not {typeof(TEvent).Name}.");

        await using var scope = scopes.CreateAsyncScope();
        IServerEventHandler<TEvent>[] handlers;
        try
        {
            handlers = [.. scope.ServiceProvider.GetServices<IServerEventHandler<TEvent>>()];
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Cannot create the handlers of {Event}.", typeof(TEvent).Name);
            return;
        }

        foreach (var handler in handlers)
        {
            try
            {
                await handler.HandleAsync(serverEvent, cancellationToken);
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "{Handler} failed to handle {Event}.", handler.GetType().Name, typeof(TEvent).Name);
            }
        }
    }
}
