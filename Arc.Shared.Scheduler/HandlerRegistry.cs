namespace Arc.Shared.Scheduler;

/// <summary>
/// Maps schedule type strings to IScheduleHandler implementations.
/// Populated during DI registration via AddScheduleHandler&lt;T&gt;().
/// </summary>
public class HandlerRegistry
{
    private readonly Dictionary<string, Type> _handlers = new(StringComparer.OrdinalIgnoreCase);

    public void Register<THandler>(string type) where THandler : class, IScheduleHandler
    {
        _handlers[type] = typeof(THandler);
    }

    public void Register(string type, Type handlerType)
    {
        _handlers[type] = handlerType;
    }

    public IScheduleHandler? Resolve(IServiceProvider serviceProvider, string type)
    {
        if (!_handlers.TryGetValue(type, out var handlerType))
            return null;

        return serviceProvider.GetService(handlerType) as IScheduleHandler;
    }

    public bool HasHandler(string type) => _handlers.ContainsKey(type);

    public IReadOnlyDictionary<string, Type> GetRegistrations() => _handlers;
}
