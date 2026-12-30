using System.IO.Ports;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Channels;

namespace DataProcesses.Nodes.BuiltIn.SerialConnections;

internal sealed class SerialConnectionPool
{
    private readonly SemaphoreSlim gate = new(1, 1);
    private readonly Dictionary<string, Connection> connections = new(
        OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal);
    private readonly Func<string, int, ISerialTransport> open;

    internal SerialConnectionPool(Func<string, int, ISerialTransport>? open = null) =>
        this.open = open ?? ((port, baud) => new SerialPortTransport(port, baud));

    internal async ValueTask<Lease> AcquireAsync(string port, int baud, bool receive, CancellationToken token)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(port);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(baud);
        port = port.Trim();
        await gate.WaitAsync(token).ConfigureAwait(false);
        try
        {
            if (!connections.TryGetValue(port, out var connection))
            {
                connection = new Connection(open(port, baud), baud);
                connections.Add(port, connection);
            }
            else if (connection.BaudRate != baud)
            {
                throw new InvalidOperationException($"Serial port '{port}' is already in use at {connection.BaudRate} baud, not {baud}.");
            }

            var subscription = receive ? connection.Subscribe() : null;
            connection.ReferenceCount++;
            return new Lease(this, port, connection, subscription);
        }
        finally
        {
            gate.Release();
        }
    }

    private async ValueTask ReleaseAsync(string port, Connection connection, Channel<string>? subscription)
    {
        await gate.WaitAsync().ConfigureAwait(false);
        try
        {
            if (subscription is not null)
            {
                connection.Unsubscribe(subscription);
            }

            if (--connection.ReferenceCount == 0)
            {
                connections.Remove(port);
                await connection.DisposeAsync().ConfigureAwait(false);
            }
        }
        finally
        {
            gate.Release();
        }
    }

    internal sealed class Lease(SerialConnectionPool pool, string port, Connection connection, Channel<string>? subscription) : IAsyncDisposable
    {
        private int disposed;

        internal void StartReading() => connection.StartReading();

        internal IAsyncEnumerable<string> ReadLinesAsync(CancellationToken token) =>
            (subscription ?? throw new InvalidOperationException("This serial connection has no receiver."))
                .Reader.ReadAllAsync(token);

        internal ValueTask WriteAsync(string text, CancellationToken token) => connection.WriteAsync(text, token);

        public ValueTask DisposeAsync() => Interlocked.Exchange(ref disposed, 1) == 0
            ? pool.ReleaseAsync(port, connection, subscription)
            : ValueTask.CompletedTask;
    }

    internal sealed class Connection(ISerialTransport transport, int baudRate) : IAsyncDisposable
    {
        private readonly object sync = new();
        private readonly List<Channel<string>> subscribers = [];
        private readonly CancellationTokenSource cancellation = new();
        private readonly SemaphoreSlim writeGate = new(1, 1);
        private Task? reader;
        private Exception? readerFailure;

        internal int BaudRate { get; } = baudRate;
        internal int ReferenceCount { get; set; }

        internal Channel<string> Subscribe()
        {
            var channel = Channel.CreateBounded<string>(new BoundedChannelOptions(256)
            {
                FullMode = BoundedChannelFullMode.Wait,
                SingleReader = true,
                SingleWriter = true,
            });
            lock (sync)
            {
                if (readerFailure is not null)
                {
                    channel.Writer.TryComplete(readerFailure);
                }
                else
                {
                    subscribers.Add(channel);
                }
            }

            return channel;
        }

        internal void Unsubscribe(Channel<string> channel)
        {
            lock (sync)
            {
                subscribers.Remove(channel);
                channel.Writer.TryComplete();
            }
        }

        internal void StartReading()
        {
            lock (sync)
            {
                reader ??= Task.Run(ReadLoopAsync);
            }
        }

        internal async ValueTask WriteAsync(string text, CancellationToken token)
        {
            await writeGate.WaitAsync(token).ConfigureAwait(false);
            try
            {
                token.ThrowIfCancellationRequested();
                transport.Write(text);
            }
            finally
            {
                writeGate.Release();
            }
        }

        private async Task ReadLoopAsync()
        {
            try
            {
                while (!cancellation.IsCancellationRequested)
                {
                    var line = transport.ReadLine();
                    if (line is null)
                    {
                        continue;
                    }

                    Channel<string>[] targets;
                    lock (sync)
                    {
                        targets = [.. subscribers];
                    }

                    foreach (var target in targets)
                    {
                        try
                        {
                            await target.Writer.WriteAsync(line, cancellation.Token).ConfigureAwait(false);
                        }
                        catch (ChannelClosedException)
                        {
                            // A subscriber may stop while this line is being delivered.
                        }
                    }
                }
            }
            catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
            {
            }
            catch (Exception exception)
            {
                lock (sync)
                {
                    readerFailure = exception;
                    foreach (var subscriber in subscribers)
                    {
                        subscriber.Writer.TryComplete(exception);
                    }
                }
            }
        }

        public async ValueTask DisposeAsync()
        {
            await cancellation.CancelAsync().ConfigureAwait(false);
            if (reader is not null)
            {
                await reader.ConfigureAwait(false);
            }

            transport.Dispose();
            cancellation.Dispose();
            writeGate.Dispose();
        }
    }
}

internal interface ISerialTransport : IDisposable
{
    string? ReadLine();
    void Write(string text);
}

internal sealed class SerialPortTransport : ISerialTransport
{
    private readonly SerialPort port;

    internal SerialPortTransport(string name, int baud)
    {
        port = new SerialPort(name, baud)
        {
            Encoding = new UTF8Encoding(false, true),
            NewLine = "\n",
            ReadTimeout = 250,
            WriteTimeout = 5000,
        };
        try
        {
            port.Open();
        }
        catch
        {
            port.Dispose();
            throw;
        }
    }

    public string? ReadLine()
    {
        try
        {
            return port.ReadLine();
        }
        catch (TimeoutException)
        {
            return null;
        }
    }

    public void Write(string text) => port.Write(text);
    public void Dispose() => port.Dispose();
}
