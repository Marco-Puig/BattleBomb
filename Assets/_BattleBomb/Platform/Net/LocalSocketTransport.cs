using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using BattleBomb.Core.Net;

namespace BattleBomb.Platform.Net
{
    /// <summary>
    /// TCP for development: two editors on one machine, or two machines by a code.
    /// TCP because a development transport gets its reliable channel for
    /// free; the unreliable channel rides the same stream, and a <see cref="LagSimulator"/> supplies
    /// the loss a real one would have. Each message is framed as a 4-byte length, a channel byte,
    /// and the payload. One peer at a time: a host accepts the next one only once the last has gone.
    /// </summary>
    public sealed class LocalSocketTransport : INetTransport
    {
        private const int HeaderBytes = 5;

        /// <summary>A peer that stops reading (a paused editor) fills the socket's buffer, and a
        /// blocking write would then freeze this thread; past this it counts as a lost connection.</summary>
        private const int SendTimeoutMs = 1000;

        /// <summary>How long whoever connects has to show the code.</summary>
        private const double CodeSeconds = 2.0;

        /// <summary>No two of them look alike.</summary>
        private const string CodeLetters = "34679ACDEFGHJKMNPQRTVWXY";

        private static readonly NetPeer TheHost = new NetPeer(1);
        private static readonly NetPeer TheGuest = new NetPeer(2);

        private readonly int _port;
        private readonly IPAddress _hears;
        private readonly Queue<NetEvent> _inbox = new Queue<NetEvent>();
        private readonly byte[] _header = new byte[HeaderBytes];
        private TcpListener _listener;
        private TcpClient _client;
        private double _codeBy;
        private NetworkStream _stream;
        private Task _connecting;
        private byte[] _received = new byte[64 * 1024];
        private int _receivedLength;

        /// <summary>A host hears this machine alone and asks nothing. Told what to hear, it asks whoever connects for a new
        /// <see cref="Code"/>.</summary>
        public LocalSocketTransport(int port, IPAddress hears = null)
        {
            _port = port;
            _hears = hears ?? IPAddress.Loopback;
            Code = hears == null ? string.Empty : string.Concat(
                Enumerable.Range(0, 6).Select(_ => CodeLetters[RandomNumberGenerator.GetInt32(CodeLetters.Length)]));
        }

        /// <summary>What whoever connects must send before anything else, or empty.</summary>
        public string Code { get; }

        /// <summary>The port actually listened on — the OS's choice when constructed with 0.</summary>
        public int BoundPort => _listener != null ? ((IPEndPoint)_listener.LocalEndpoint).Port : _port;

        /// <summary>Who is on the other end right now, or <see cref="NetPeer.None"/>.</summary>
        public NetPeer Peer { get; private set; }

        public string Listen()
        {
            // Kept only once started: a listener that never started must not be left behind for every Update to call
            // Pending on.
            var listener = new TcpListener(_hears, _port);
            try
            {
                listener.Start(1);
            }
            catch (SocketException)
            {
                // Another copy is already hosting on this port.
                listener.Stop();
                return $"Port {_port} is busy.";
            }

            _listener = listener;
            return null;
        }

        /// <summary>To <c>host:port</c>, or <c>host:port#code</c>. Anything else is an address nobody answers at.</summary>
        public void Connect(string address)
        {
            string[] parts = address.Split('#');
            int colon = parts[0].LastIndexOf(':');
            if (colon <= 0 || !ushort.TryParse(parts[0].Substring(colon + 1), out ushort port))
            {
                _inbox.Enqueue(NetEvent.Disconnected(TheHost));
                return;
            }

            _client = new TcpClient { NoDelay = true, SendTimeout = SendTimeoutMs };
            _connecting = Reach(_client, parts[0].Substring(0, colon), port, parts.Length > 1 ? parts[1].ToUpperInvariant() : string.Empty);
        }

        private static async Task Reach(TcpClient client, string host, int port, string code)
        {
            await client.ConnectAsync(host, port).ConfigureAwait(false);
            await client.GetStream().WriteAsync(Encoding.ASCII.GetBytes(code), 0, code.Length).ConfigureAwait(false);
        }

        public void Update(double nowSeconds)
        {
            // First, so a friend who is back does not find their own dead connection in the seat.
            if (_stream != null)
            {
                Pump();
            }

            if (_listener != null && _listener.Pending())
            {
                if (_stream != null)
                {
                    // One peer at a time: anyone else is turned away now, not left in the backlog to
                    // surface as a phantom join once the first peer leaves.
                    _listener.AcceptTcpClient().Close();
                }
                else
                {
                    _client = _listener.AcceptTcpClient();
                    _client.NoDelay = true;
                    _client.SendTimeout = SendTimeoutMs;
                    _stream = _client.GetStream();
                    _codeBy = nowSeconds + CodeSeconds;
                    SplitFrames();
                }
            }

            if (_connecting != null && _connecting.IsCompleted)
            {
                bool ok = !_connecting.IsFaulted && !_connecting.IsCanceled && _client != null && _client.Connected;
                _connecting = null;
                if (ok)
                {
                    _stream = _client.GetStream();
                    Peer = TheHost;
                    _inbox.Enqueue(NetEvent.Connected(Peer));
                }
                else
                {
                    Close();
                    _inbox.Enqueue(NetEvent.Disconnected(TheHost));
                }
            }

            if (_stream != null && Peer.IsNone && nowSeconds > _codeBy)
            {
                Close();
            }
        }

        public bool TryReceive(out NetEvent netEvent) => _inbox.TryDequeue(out netEvent);

        public void Send(NetPeer peer, NetChannel channel, byte[] payload, int length)
        {
            if (_stream == null || peer != Peer)
            {
                return;
            }

            _header[0] = (byte)length;
            _header[1] = (byte)(length >> 8);
            _header[2] = (byte)(length >> 16);
            _header[3] = (byte)(length >> 24);
            _header[4] = (byte)channel;
            try
            {
                _stream.Write(_header, 0, HeaderBytes);
                _stream.Write(payload, 0, length);
            }
            catch (Exception e) when (IsSocketFailure(e))
            {
                Lost();
            }
        }

        public void Disconnect(NetPeer peer)
        {
            if (_stream == null || peer != Peer)
            {
                return;
            }

            Lost();
        }

        public void Dispose()
        {
            Close();
            _listener?.Stop();
            _listener = null;
        }

        private void Pump()
        {
            try
            {
                while (_stream != null && _stream.DataAvailable)
                {
                    if (_receivedLength == _received.Length)
                    {
                        Array.Resize(ref _received, _received.Length * 2);
                    }

                    int read = _stream.Read(_received, _receivedLength, _received.Length - _receivedLength);
                    if (read <= 0)
                    {
                        Lost();
                        return;
                    }

                    _receivedLength += read;
                    SplitFrames();
                }

                if (_client != null && _client.Client.Poll(0, SelectMode.SelectRead) && _client.Client.Available == 0)
                {
                    Lost();
                }
            }
            catch (Exception e) when (IsSocketFailure(e))
            {
                Lost();
            }
        }

        private void SplitFrames()
        {
            int offset = 0;
            if (Peer.IsNone && _receivedLength >= Code.Length)
            {
                if (Encoding.ASCII.GetString(_received, 0, Code.Length) != Code)
                {
                    Close();
                    return;
                }

                offset = Code.Length;
                Peer = TheGuest;
                _inbox.Enqueue(NetEvent.Connected(Peer));
            }

            while (!Peer.IsNone && _receivedLength - offset >= HeaderBytes)
            {
                int length = _received[offset] | (_received[offset + 1] << 8)
                    | (_received[offset + 2] << 16) | (_received[offset + 3] << 24);
                if (length < 0 || length > NetProtocol.MaxMessageBytes)
                {
                    Lost();
                    return;
                }

                if (_receivedLength - offset - HeaderBytes < length)
                {
                    break;
                }

                var channel = (NetChannel)_received[offset + 4];
                var payload = new byte[length];
                Array.Copy(_received, offset + HeaderBytes, payload, 0, length);
                _inbox.Enqueue(NetEvent.Data(Peer, channel, payload));
                offset += HeaderBytes + length;
            }

            if (offset > 0 && _stream != null)
            {
                Array.Copy(_received, offset, _received, 0, _receivedLength - offset);
                _receivedLength -= offset;
            }
        }

        private void Lost()
        {
            NetPeer lost = Peer;
            Close();
            if (!lost.IsNone)
            {
                _inbox.Enqueue(NetEvent.Disconnected(lost));
            }
        }

        private void Close()
        {
            _stream?.Dispose();
            _client?.Close();
            _stream = null;
            _client = null;
            _connecting = null;
            _receivedLength = 0;
            Peer = NetPeer.None;
        }

        private static bool IsSocketFailure(Exception e) =>
            e is IOException || e is SocketException || e is ObjectDisposedException || e is InvalidOperationException;
    }
}
