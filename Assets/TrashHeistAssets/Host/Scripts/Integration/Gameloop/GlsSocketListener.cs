using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using Newtonsoft.Json;
using System.Threading;
using System.Threading.Tasks;

namespace In_Game_Ad_Events_Messaging_POC
{
    /// <summary>
    /// Sealed class managing TCP client connections to GameLift Streams servers for real-time messaging.
    /// Connects to the specified IP and port, reads incoming framed messages, raises thread-safe UI events,
    /// and supports sending application-level responses. Includes automatic reconnection with backoff
    /// for reliability in cloud environments. Designed as a POC to demonstrate ad event handling workflows.
    /// </summary>
    public sealed class GlsSocketListener : IDisposable
    {
        /// <summary> Captures the UI thread's synchronization context to ensure all events are raised on the correct thread, preventing cross-thread exceptions in Windows Forms applications. </summary>
        private readonly SynchronizationContext _ui;

        /// <summary> The IP address of the GameLift Streams server to connect to. </summary>
        private readonly IPAddress _serverIp;

        /// <summary> The port number for the server connection. </summary>
        private readonly int _port;

        /// <summary> The underlying TCP client for network communication. </summary>
        private TcpClient _client;

        /// <summary> The network stream derived from the TCP client, used for reading and writing framed data. </summary>
        private NetworkStream _stream;

        /// <summary> Cancellation token source for managing the lifecycle of async operations. </summary>
        private CancellationTokenSource _cts;

        /// <summary> The background task handling the connection loop and frame processing. </summary>
        private Task _connectionTask;

        /// <summary> Flag indicating whether the client is currently connected to the server. </summary>
        private bool _isConnected;

        /// <summary> Tracks the most recent client ID from incoming messages, used for targeting responses when no specific ID is provided. </summary>
        private byte _lastClientId; // Track the most recent client ID for unsolicited messages

        /// <summary> Public accessor for the last client ID, used for logging and validation. </summary>
        public byte LastClientId => _lastClientId;

        // Events raised on the UI thread for safe consumption by Windows Forms controls
        /// <summary> Raised when a connection to the server is successfully established. </summary>
        public event Action OnConnectionAccepted;                        // Connected

        /// <summary> Raised when the connection to the server is closed or lost. </summary>
        public event Action OnConnectionClosed;                          // Disconnected

        /// <summary> Raised for each incoming frame, providing the client ID, event type, and payload data. </summary>
        public event Action<byte, byte, byte[]> OnFrame;                 // clientId, eventType, data

        /// <summary> Raised when an error occurs during connection or communication. </summary>
        public event Action<Exception> OnError;

        /// <summary>
        /// Initializes a new instance of the GlsSocketListener with the specified UI context, server IP, and port.
        /// Validates parameters to ensure proper setup and prevent null reference exceptions.
        /// </summary>
        /// <param name="uiContext">The synchronization context of the UI thread for thread-safe event raising.</param>
        /// <param name="serverIp">The IP address of the GameLift Streams server.</param>
        /// <param name="port">The port number to connect to on the server.</param>
        public GlsSocketListener(SynchronizationContext uiContext, IPAddress serverIp, int port)
        {
            _ui = uiContext ?? throw new ArgumentNullException(nameof(uiContext));
            _serverIp = serverIp ?? throw new ArgumentNullException(nameof(serverIp));
            _port = port;
        }

        /// <summary>
        /// Starts the connection process and begins listening for incoming frames.
        /// Idempotent operation; if already started, does nothing to prevent duplicate tasks.
        /// Creates a new cancellation token source and launches the connection handling task.
        /// </summary>
        public void Start()
        {
            if (_cts != null) return;
            _cts = new CancellationTokenSource();
            _connectionTask = ConnectAndHandleAsync(_cts.Token);
        }

        /// <summary>
        /// Stops the connection and cancels any ongoing operations.
        /// Safely disposes of network resources and resets the connection state.
        /// Can be called multiple times without issues.
        /// </summary>
        public void Stop()
        {
            try { _cts?.Cancel(); } catch { }
            try { _stream?.Dispose(); } catch { }
            try { _client?.Close(); } catch { }
            _isConnected = false;
            _cts = null;
        }

        /// <summary>
        /// Main connection loop that continuously attempts to connect to the server, handle incoming frames, and reconnect on failures.
        /// Configures the TCP client for optimal performance (no delay, no timeouts), establishes the connection,
        /// and delegates frame processing. Includes a 5-second delay between reconnection attempts for reliability.
        /// Runs until cancellation is requested, ensuring persistent operation in cloud environments.
        /// </summary>
        /// <param name="ct">Cancellation token to stop the loop.</param>
        private async Task ConnectAndHandleAsync(CancellationToken ct)
        {
            while (!ct.IsCancellationRequested)
            {
                try
                {
                    _client = new TcpClient();
                    _client.NoDelay = true;
                    _client.ReceiveTimeout = 0;
                    _client.SendTimeout = 0;

                    // netstandard2.1 has no ConnectAsync(..., CancellationToken)
                    using (ct.Register(() => { try { _client?.Close(); } catch { } }))
                    {
                        await _client.ConnectAsync(_serverIp, _port).ConfigureAwait(false);
                    }
                    _stream = _client.GetStream();
                    _isConnected = true;

                    PostUI(() => OnConnectionAccepted?.Invoke());

                    await HandleConnectionAsync(ct).ConfigureAwait(false);
                }
                catch (OperationCanceledException) { /* normal */ }
                catch (Exception ex)
                {
                    PostUI(() => OnError?.Invoke(ex));
                    // Reconnection delay
                    await Task.Delay(5000, ct).ConfigureAwait(false); // 5 seconds
                }
                finally
                {
                    _isConnected = false;
                    try { _stream?.Dispose(); } catch { }
                    try { _client?.Close(); } catch { }
                    PostUI(() => OnConnectionClosed?.Invoke());
                }
            }
        }

        /// <summary>
        /// Processes incoming frames while the connection is active.
        /// Reads frames asynchronously, updates the last client ID for eventType 0 (connection events),
        /// and raises the OnFrame event for each received message. Handles exceptions gracefully.
        /// </summary>
        /// <param name="ct">Cancellation token to stop processing.</param>
        private async Task HandleConnectionAsync(CancellationToken ct)
        {
            try
            {
                while (!ct.IsCancellationRequested && _isConnected)
                {
                    var frame = await GlsProtocol.ReadFrameAsync(_stream, ct).ConfigureAwait(false);
                    if (frame.EventType == 0) // Client connected
                    {
                        _lastClientId = frame.ClientId;
                    }
                    PostUI(() => OnFrame?.Invoke(frame.ClientId, frame.EventType, frame.Payload));
                }
            }
            catch (OperationCanceledException) { /* normal */ }
            catch (Exception ex)
            {
                PostUI(() => OnError?.Invoke(ex));
            }
        }

        public async Task SendRawJsonAsync(string json, CancellationToken ct = default)
        {
            if (!_isConnected) throw new InvalidOperationException("Not connected to server.");
            var bytes = Encoding.UTF8.GetBytes(json);
            await _stream.WriteAsync(bytes, 0, bytes.Length, ct).ConfigureAwait(false);
            await _stream.FlushAsync(ct).ConfigureAwait(false);
        }

        /// <summary>
        /// Sends a JSON-serializable object as an application message (eventType=2) to the server.
        /// Uses the provided clientId for targeting, or falls back to the last known clientId.
        /// Serializes the object to JSON and delegates to the protocol layer for framing and transmission.
        /// </summary>
        /// <param name="clientId">Optional client ID to target; uses last known if null.</param>
        /// <param name="jsonObject">The object to serialize and send as JSON.</param>
        /// <param name="ct">Cancellation token for the operation.</param>
        public async Task SendJsonAsync(byte? clientId, object jsonObject, CancellationToken ct = default)
        {
            if (!_isConnected)
                throw new InvalidOperationException("Not connected to server.");

            byte id = clientId ?? _lastClientId;
            string json = JsonConvert.SerializeObject(jsonObject);
            var bytes = Encoding.UTF8.GetBytes(json);
            await GlsProtocol.WriteFrameAsync(_stream, id, GlsProtocol.EventType_Application, bytes, ct).ConfigureAwait(false);
        }

        /// <summary>
        /// Sends raw byte data as an application message (eventType=2) to the server.
        /// Uses the provided clientId for targeting, or falls back to the last known clientId.
        /// Bypasses JSON serialization for cases where raw data is needed.
        /// </summary>
        /// <param name="clientId">Optional client ID to target; uses last known if null.</param>
        /// <param name="bytes">The raw byte data to send.</param>
        /// <param name="ct">Cancellation token for the operation.</param>
        public async Task SendBytesAsync(byte? clientId, byte[] bytes, CancellationToken ct = default)
        {
            if (!_isConnected)
                throw new InvalidOperationException("Not connected to server.");
            byte id = clientId ?? _lastClientId;
            await GlsProtocol.WriteFrameAsync(_stream, id, GlsProtocol.EventType_Application, bytes, ct).ConfigureAwait(false);
        }

        /// <summary>
        /// Posts an action to the UI thread using the captured synchronization context.
        /// Ensures thread safety by executing UI-related code on the correct thread, swallowing exceptions to prevent crashes.
        /// </summary>
        /// <param name="a">The action to execute on the UI thread.</param>
        private void PostUI(Action a)
        {
            try { _ui.Post(_ => a(), null); } catch { /* swallow */ }
        }

        /// <summary>
        /// Disposes the listener by stopping all operations, implementing IDisposable for proper resource management.
        /// </summary>
        public void Dispose() => Stop();
    }
}
