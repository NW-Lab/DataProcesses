namespace DataProcesses.Engine;

/// <summary>
/// Owns per-node state across multiple flow execution steps.
/// </summary>
public sealed class FlowExecutionSession : IDisposable
{
    private readonly object gate = new();
    private readonly Dictionary<(string NodeId, Type StateType), object> states = [];
    private Guid? flowId;
    private bool disposed;

    internal void Bind(Guid id)
    {
        lock (gate)
        {
            ObjectDisposedException.ThrowIf(disposed, this);
            if (flowId is Guid existing && existing != id)
            {
                throw new InvalidOperationException("An execution session cannot be shared between different flows.");
            }

            flowId = id;
        }
    }

    internal T GetOrCreateState<T>(string nodeId, Func<T> createState) where T : class
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(nodeId);
        ArgumentNullException.ThrowIfNull(createState);
        lock (gate)
        {
            ObjectDisposedException.ThrowIf(disposed, this);
            var key = (nodeId, typeof(T));
            if (!states.TryGetValue(key, out var state))
            {
                state = createState() ?? throw new InvalidOperationException("The session state factory returned null.");
                states.Add(key, state);
            }

            return (T)state;
        }
    }

    public bool TryGetState<T>(string nodeId, out T? state) where T : class
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(nodeId);
        lock (gate)
        {
            ObjectDisposedException.ThrowIf(disposed, this);
            if (states.TryGetValue((nodeId, typeof(T)), out var stored))
            {
                state = (T)stored;
                return true;
            }

            state = null;
            return false;
        }
    }

    public void Dispose()
    {
        IDisposable[] disposables;
        lock (gate)
        {
            if (disposed)
            {
                return;
            }

            disposed = true;
            disposables = states.Values.OfType<IDisposable>().ToArray();
            states.Clear();
        }

        List<Exception>? exceptions = null;
        foreach (var state in disposables)
        {
            try
            {
                state.Dispose();
            }
            catch (Exception exception)
            {
                (exceptions ??= []).Add(exception);
            }
        }

        if (exceptions is not null)
        {
            throw new AggregateException("One or more flow session states could not be disposed.", exceptions);
        }
    }
}
