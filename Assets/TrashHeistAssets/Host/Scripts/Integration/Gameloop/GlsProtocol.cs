using System;
using System.Buffers.Binary;
using System.IO;
using System.Net.Sockets;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace In_Game_Ad_Events_Messaging_POC
{
    /// <summary>
    /// Static utility class providing low-level protocol handling for Amazon GameLift Streams messaging.
    /// Implements the "abcc" framing format: 4-byte header (clientId(1) | eventType(1) | length(2, big-endian))
    /// followed by payload bytes. Application messages use eventType == 2.
    /// Designed for high-performance async operations with minimal memory allocations, suitable for real-time gaming scenarios.
    /// As a POC, this focuses on core framing without advanced features like compression or encryption.
    /// </summary>
    public static class GlsProtocol
    {
        /// <summary> Event type identifier for application-level messages, such as ad opportunities and acknowledgments. </summary>
        public const byte EventType_Application = 2;

        /// <summary> Maximum allowed payload size in bytes, constrained by the 2-byte length field in the protocol header. </summary>
        public const int MaxPayloadLength = 65535; // 2-byte length

        /// <summary>
        /// Immutable structure representing a parsed frame from the GameLift Streams protocol.
        /// Contains the client identifier for response routing, event type for message classification,
        /// and the raw payload bytes. The payload buffer is owned by this struct.
        /// </summary>
        public struct Frame
        {
            /// <summary> The client ID associated with this frame, used for directing responses and tracking connections. </summary>
            public byte ClientId;

            /// <summary> The event type indicating the message category (e.g., 2 for application messages). </summary>
            public byte EventType;

            /// <summary> The raw payload data as a byte array. Owned by this frame instance. </summary>
            public byte[] Payload; // owned buffer
        }

        /// <summary>
        /// Asynchronously reads and parses a complete frame from the network stream according to the GameLift Streams protocol.
        /// Reads the 4-byte header, extracts clientId, eventType, and payload length, then retrieves the exact payload bytes.
        /// Validates the payload length against protocol limits and supports cancellation for responsive operation.
        /// Throws IOException for invalid lengths or premature connection closure.
        /// </summary>
        /// <param name="stream">The network stream to read from.</param>
        /// <param name="ct">Cancellation token for aborting the operation.</param>
        /// <returns>A parsed Frame structure containing the message data.</returns>
        public static async Task<Frame> ReadFrameAsync(NetworkStream stream, CancellationToken ct)
        {
            // Read 4-byte header
            var hdr = new byte[4];
            await ReadExactAsync(stream, hdr, 0, 4, ct).ConfigureAwait(false);

            byte clientId = hdr[0];
            byte eventType = hdr[1];
            ushort len = BinaryPrimitives.ReadUInt16BigEndian(hdr.AsSpan(2, 2));

            if (len > MaxPayloadLength)
                throw new IOException($"Invalid payload length: {len}");

            byte[] payload = len == 0 ? Array.Empty<byte>() : new byte[len];
            if (len > 0)
                await ReadExactAsync(stream, payload, 0, len, ct).ConfigureAwait(false);

            return new Frame { ClientId = clientId, EventType = eventType, Payload = payload };
        }

        /// <summary>
        /// Asynchronously writes a frame to the network stream with the specified parameters.
        /// Constructs the 4-byte header with clientId, eventType, and big-endian payload length, then writes the payload.
        /// Validates payload size, handles null payloads gracefully, and flushes the stream for immediate transmission.
        /// Compatible with C# 12+ by using byte[] instead of ReadOnlySpan for broader compatibility.
        /// </summary>
        /// <param name="stream">The network stream to write to.</param>
        /// <param name="clientId">The client identifier for this frame.</param>
        /// <param name="eventType">The event type (e.g., 2 for application messages).</param>
        /// <param name="payload">The payload bytes to send; null is treated as empty.</param>
        /// <param name="ct">Cancellation token for aborting the operation.</param>
        public static async Task WriteFrameAsync(NetworkStream stream, byte clientId, byte eventType, byte[] payload, CancellationToken ct)
        {
            if (payload is null) payload = Array.Empty<byte>();
            if (payload.Length > MaxPayloadLength)
                throw new IOException($"Payload too large: {payload.Length} > {MaxPayloadLength}");

            var hdr = new byte[4];
            hdr[0] = clientId;
            hdr[1] = eventType;
            BinaryPrimitives.WriteUInt16BigEndian(hdr.AsSpan(2, 2), (ushort)payload.Length);

            await stream.WriteAsync(hdr, 0, 4, ct).ConfigureAwait(false);
            if (payload.Length > 0)
            {
                await stream.WriteAsync(payload, 0, payload.Length, ct).ConfigureAwait(false);
            }
            await stream.FlushAsync(ct).ConfigureAwait(false);
        }

        /// <summary>
        /// Attempts to parse a byte array as UTF-8 encoded JSON and produce a formatted, indented version.
        /// On success, returns both the raw text and pretty-printed JSON; on failure (non-JSON data), returns false.
        /// Gracefully handles encoding errors and malformed JSON, making it safe for logging arbitrary payloads.
        /// </summary>
        /// <param name="bytes">The byte data to attempt parsing as JSON.</param>
        /// <param name="pretty">The formatted JSON string if successful; null otherwise.</param>
        /// <param name="rawText">The raw UTF-8 decoded text if successful; null otherwise.</param>
        /// <returns>True if the data was valid JSON; otherwise, false.</returns>
        public static bool TryPrettyJson(ReadOnlySpan<byte> bytes, out string pretty, out string rawText)
        {
            rawText = null;
            pretty = null;
            try
            {
                string text = Encoding.UTF8.GetString(bytes);
                rawText = text;

                var token = JToken.Parse(text); // throws if not JSON
                pretty = token.ToString(Formatting.Indented);
                return true;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Converts a byte span to its hexadecimal string representation for debugging purposes.
        /// Truncates the output to the specified maximum length to prevent overwhelming logs with large payloads.
        /// Appends an ellipsis and byte count if truncated, following common logging practices.
        /// </summary>
        /// <param name="bytes">The byte data to convert.</param>
        /// <param name="max">Maximum number of bytes to include in the hex string (default 256).</param>
        /// <returns>The hexadecimal representation of the bytes, possibly truncated.</returns>
        public static string ToHex(ReadOnlySpan<byte> bytes, int max = 256)
        {
            var len = Math.Min(bytes.Length, max);
            char[] c = new char[len * 2];
            var hex = "0123456789ABCDEF".AsSpan();
            for (int i = 0; i < len; i++)
            {
                byte b = bytes[i];
                c[i * 2] = hex[b >> 4];
                c[i * 2 + 1] = hex[b & 0xF];
            }
            string head = new string(c);
            return bytes.Length > max ? $"{head}… (+{bytes.Length - max} bytes)" : head;
        }

        /// <summary>
        /// Reads exactly the specified number of bytes from the network stream into the buffer.
        /// Handles partial reads that are common in TCP networking by accumulating data until complete.
        /// Throws IOException if the connection closes before all requested bytes are received, ensuring protocol integrity.
        /// </summary>
        /// <param name="s">The network stream to read from.</param>
        /// <param name="buf">The buffer to store the read data.</param>
        /// <param name="off">The offset in the buffer to start writing.</param>
        /// <param name="len">The exact number of bytes to read.</param>
        /// <param name="ct">Cancellation token for aborting the operation.</param>
        private static async Task ReadExactAsync(NetworkStream s, byte[] buf, int off, int len, CancellationToken ct)
        {
            int total = 0;
            while (total < len)
            {
                int n = await s.ReadAsync(buf, off + total, len - total, ct).ConfigureAwait(false);
                if (n == 0) throw new IOException("Socket closed while reading");
                total += n;
            }
        }
    }
}
