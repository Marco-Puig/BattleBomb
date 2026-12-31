using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.InteropServices;
using BattleBomb.Core.Net;
using BattleBomb.Platform.Net;
using Steamworks;

namespace BattleBomb.Platform.Steam
{
    /// <summary>
    /// Steam's peer-to-peer network (docs/NETCODE.md §2): ISteamNetworkingSockets over Valve's relay, so
    /// neither player opens a port and neither learns the other's address. Connection-oriented, so a peer leaving is an event
    /// rather than a silence. The address is a Steam ID, as digits. One peer at a time, like the local socket (D11): a second
    /// caller is turned away at once, unless it is the same player again: their first connection is a dead one Steam has not noticed.
    /// </summary>
    public sealed class SteamP2PTransport : INetTransport
    {
        /// <summary>The only virtual port BattleBomb uses.</summary>
        private const int VirtualPort = 0;

        private const int ReceiveBatch = 32;

        private const string IsFull = "The game is full.";

        /// <summary>Task 96 measured the paper case at 86–117 KB/s of snapshots. Steam's estimator starts lower and climbs, so
        /// the floor is set above that, and the ceiling well above the worst case.</summary>
        internal const int SendRateMinBytes = 256 * 1024;
        internal const int SendRateMaxBytes = 1024 * 1024;

        /// <summary>Longer than the game's own ten-second drop (design §1), so the game — not Steam — says why a friend went.</summary>
        internal const int TimeoutConnectedMs = 15000;

        private readonly Queue<NetEvent> _inbox = new Queue<NetEvent>();
        private readonly IntPtr[] _received = new IntPtr[ReceiveBatch];
        private Callback<SteamNetConnectionStatusChangedCallback_t> _statusChanged;
        private HSteamListenSocket _listen = HSteamListenSocket.Invalid;
        private HSteamNetConnection _connection = HSteamNetConnection.Invalid;
        private NetPeer _peer;
        private bool _connected;

        /// <summary>Told true while this transport listens with its one seat free, false otherwise — how friends see "Join
        /// Game" (Task 111). Null for a transport that only joins.</summary>
        private readonly Action<bool> _joinable;

        public SteamP2PTransport(Action<bool> joinable = null)
        {
            _joinable = joinable;
        }

        /// <summary>Tests: one end of Steam's in-process socket pair, already connected (see <see cref="TryCreatePair"/>).</summary>
        private SteamP2PTransport(HSteamNetConnection connection, NetPeer peer)
        {
            Watch();
            _connection = connection;
            _peer = peer;
            _connected = true;
            _inbox.Enqueue(NetEvent.Connected(peer));
        }

        /// <summary>
        /// Tests: two transports joined by Steam's in-process socket pair — no network and no second account — so sending and
        /// receiving are proven against the real library on one PC. The friend-to-friend path is the two-home pass (113).
        /// </summary>
        internal static bool TryCreatePair(out SteamP2PTransport host, out SteamP2PTransport guest)
        {
            var one = new SteamNetworkingIdentity();
            one.SetLocalHost();
            var two = new SteamNetworkingIdentity();
            two.SetLocalHost();
            if (!SteamNetworkingSockets.CreateSocketPair(
                out HSteamNetConnection a, out HSteamNetConnection b, false, ref one, ref two))
            {
                host = null;
                guest = null;
                return false;
            }

            host = new SteamP2PTransport(a, new NetPeer(2));
            guest = new SteamP2PTransport(b, new NetPeer(1));
            return true;
        }

        /// <summary>Who is on the other end, or <see cref="NetPeer.None"/>.</summary>
        public NetPeer Peer => _connected ? _peer : NetPeer.None;

        public string Listen()
        {
            Watch();
            SteamNetworkingConfigValue_t[] options = Options();
            _listen = SteamNetworkingSockets.CreateListenSocketP2P(VirtualPort, options.Length, options);
            NetTrail.Add($"Steam: {(_listen == HSteamListenSocket.Invalid ? "would not listen" : "listening")}; {Relay()}");
            if (_listen == HSteamListenSocket.Invalid)
            {
                return "Steam would not open a listening socket.";
            }

            Advertise();
            return null;
        }

        public void Connect(string address)
        {
            if (!TryParseSteamId(address, out ulong steamId))
            {
                throw new ArgumentException($"'{address}' is not a Steam ID.", nameof(address));
            }

            Watch();
            var identity = new SteamNetworkingIdentity();
            identity.SetSteamID64(steamId);
            SteamNetworkingConfigValue_t[] options = Options();
            _peer = new NetPeer(steamId);
            _connection = SteamNetworkingSockets.ConnectP2P(ref identity, VirtualPort, options.Length, options);
            NetTrail.Add($"Steam: {(_connection == HSteamNetConnection.Invalid ? "would not start a connection" : "connecting")}; {Relay()}");
            if (_connection == HSteamNetConnection.Invalid)
            {
                _inbox.Enqueue(NetEvent.Disconnected(_peer, "Steam would not start the connection."));
                _peer = NetPeer.None;
            }
        }

        public void Send(NetPeer peer, NetChannel channel, byte[] payload, int length)
        {
            if (!_connected || peer != _peer || length <= 0)
            {
                return;
            }

            int flags = channel == NetChannel.Reliable
                ? Constants.k_nSteamNetworkingSend_ReliableNoNagle
                : Constants.k_nSteamNetworkingSend_UnreliableNoNagle;
            GCHandle pinned = GCHandle.Alloc(payload, GCHandleType.Pinned);
            try
            {
                EResult result = SteamNetworkingSockets.SendMessageToConnection(
                    _connection, pinned.AddrOfPinnedObject(), (uint)length, flags, out long _);

                // A full send buffer drops an unreliable message, which is what unreliable means. Anything else — no
                // connection, or a reliable message that cannot be queued — is a connection that is gone.
                if (result != EResult.k_EResultOK
                    && !(result == EResult.k_EResultLimitExceeded && channel == NetChannel.Unreliable))
                {
                    NetTrail.Add($"Steam: a message could not be sent, {result}");
                    Lost();
                }
            }
            finally
            {
                pinned.Free();
            }
        }

        public void Update(double nowSeconds)
        {
            while (_connected)
            {
                int count = SteamNetworkingSockets.ReceiveMessagesOnConnection(_connection, _received, ReceiveBatch);
                if (count < 0)
                {
                    Lost();
                    return;
                }

                for (int i = 0; i < count; i++)
                {
                    Take(_received[i]);
                }

                if (count < ReceiveBatch)
                {
                    return;
                }
            }
        }

        public bool TryReceive(out NetEvent netEvent)
        {
            if (_inbox.Count > 0)
            {
                netEvent = _inbox.Dequeue();
                return true;
            }

            netEvent = default;
            return false;
        }

        public void Disconnect(NetPeer peer)
        {
            if (!_connected || peer != _peer)
            {
                return;
            }

            // Linger, so a goodbye already queued (the session's Bye) still reaches them.
            SteamNetworkingSockets.CloseConnection(
                _connection, (int)ESteamNetConnectionEnd.k_ESteamNetConnectionEnd_App_Generic, "left", true);
            _connection = HSteamNetConnection.Invalid;
            Lost();
        }

        internal bool IsDisposed { get; private set; }

        public void Dispose()
        {
            if (IsDisposed)
            {
                return;
            }

            IsDisposed = true;
            if (_connection != HSteamNetConnection.Invalid)
            {
                SteamNetworkingSockets.CloseConnection(
                    _connection, (int)ESteamNetConnectionEnd.k_ESteamNetConnectionEnd_App_Generic, "left", true);
                _connection = HSteamNetConnection.Invalid;
            }

            if (_listen != HSteamListenSocket.Invalid)
            {
                SteamNetworkingSockets.CloseListenSocket(_listen);
                _listen = HSteamListenSocket.Invalid;
            }

            _connected = false;
            _peer = NetPeer.None;
            _statusChanged?.Dispose();
            _statusChanged = null;
            Advertise();
        }

        internal static bool TryParseSteamId(string address, out ulong steamId) =>
            ulong.TryParse(address, NumberStyles.None, CultureInfo.InvariantCulture, out steamId) && steamId != 0UL;

        private void Watch()
        {
            if (_statusChanged == null)
            {
                _statusChanged = Callback<SteamNetConnectionStatusChangedCallback_t>.Create(OnStatusChanged);
            }
        }

        /// <summary>
        /// Every Steam connection's news reaches every transport, so each keeps to its own: a knock on its listen socket, and
        /// changes to its one connection.
        /// </summary>
        private void OnStatusChanged(SteamNetConnectionStatusChangedCallback_t change)
        {
            HSteamNetConnection connection = change.m_hConn;
            SteamNetConnectionInfo_t info = change.m_info;
            if (connection == _connection || (_listen != HSteamListenSocket.Invalid && info.m_hListenSocket == _listen))
            {
                string end = info.m_eEndReason != 0 ? $", end reason {info.m_eEndReason}: {info.m_szEndDebug}" : string.Empty;
                NetTrail.Add($"Steam: {StateName(change.m_eOldState)} to {StateName(info.m_eState)}{end}");
            }

            switch (info.m_eState)
            {
                case ESteamNetworkingConnectionState.k_ESteamNetworkingConnectionState_Connecting:
                    if (_listen == HSteamListenSocket.Invalid || info.m_hListenSocket != _listen)
                    {
                        return;
                    }

                    if (_connection != HSteamNetConnection.Invalid && _peer == new NetPeer(info.m_identityRemote.GetSteamID64()))
                    {
                        NetTrail.Add("Steam: the same friend is back");
                        Lost();
                    }

                    if (_connection != HSteamNetConnection.Invalid)
                    {
                        // D11: one guest. A second caller is turned away at the door.
                        NetTrail.Add("Steam: a second friend was turned away");
                        SteamNetworkingSockets.CloseConnection(
                            connection, (int)ESteamNetConnectionEnd.k_ESteamNetConnectionEnd_App_Generic, IsFull, false);
                        return;
                    }

                    EResult accepted = SteamNetworkingSockets.AcceptConnection(connection);
                    NetTrail.Add($"Steam: a friend is knocking, accept says {accepted}");
                    if (accepted == EResult.k_EResultOK)
                    {
                        _connection = connection;
                        _peer = new NetPeer(info.m_identityRemote.GetSteamID64());
                    }

                    return;

                case ESteamNetworkingConnectionState.k_ESteamNetworkingConnectionState_Connected:
                    if (connection == _connection && !_connected)
                    {
                        _connected = true;
                        _inbox.Enqueue(NetEvent.Connected(_peer));
                        Advertise();
                    }

                    return;

                case ESteamNetworkingConnectionState.k_ESteamNetworkingConnectionState_ClosedByPeer:
                case ESteamNetworkingConnectionState.k_ESteamNetworkingConnectionState_ProblemDetectedLocally:
                    if (connection == _connection)
                    {
                        Lost(WhyOf(info));
                    }

                    return;
            }
        }

        private void Take(IntPtr pointer)
        {
            SteamNetworkingMessage_t message = SteamNetworkingMessage_t.FromIntPtr(pointer);
            try
            {
                if (message.m_cbSize <= 0 || message.m_cbSize > NetProtocol.MaxMessageBytes)
                {
                    return;
                }

                var payload = new byte[message.m_cbSize];
                Marshal.Copy(message.m_pData, payload, 0, message.m_cbSize);

                // Received messages keep only the reliable bit of the flags they were sent with.
                NetChannel channel = (message.m_nFlags & Constants.k_nSteamNetworkingSend_Reliable) != 0
                    ? NetChannel.Reliable
                    : NetChannel.Unreliable;
                _inbox.Enqueue(NetEvent.Data(_peer, channel, payload));
            }
            finally
            {
                SteamNetworkingMessage_t.Release(pointer);
            }
        }

        /// <summary>The connection is gone: close what is left of it and tell the session once. A host keeps listening.</summary>
        private void Lost(string why = null)
        {
            NetPeer lost = _peer;
            bool wasConnected = _connected || _connection != HSteamNetConnection.Invalid;
            if (_connection != HSteamNetConnection.Invalid)
            {
                SteamNetworkingSockets.CloseConnection(_connection, 0, null, false);
            }

            _connection = HSteamNetConnection.Invalid;
            _connected = false;
            _peer = NetPeer.None;
            if (wasConnected && !lost.IsNone)
            {
                _inbox.Enqueue(NetEvent.Disconnected(lost, why));
            }

            // A host that lost its guest is still listening, with the seat free again (D59: a friend can drop in).
            Advertise();
        }

        private static string WhyOf(in SteamNetConnectionInfo_t info)
        {
            int reason = info.m_eEndReason;
            string debug = info.m_szEndDebug ?? string.Empty;
            string why = debug.Contains(IsFull) ? IsFull
                : reason < 3000 ? "The other game closed the connection."
                : reason < 4000 ? "This PC could not reach Steam's network."
                : reason == (int)ESteamNetConnectionEnd.k_ESteamNetConnectionEnd_Remote_Timeout
                    || reason == (int)ESteamNetConnectionEnd.k_ESteamNetConnectionEnd_Misc_Timeout ? "The other game did not answer."
                : "Steam could not connect the two PCs.";
            return $"{why} (Steam {reason})";
        }

        private static string StateName(ESteamNetworkingConnectionState state) => state.ToString().Replace("k_ESteamNetworkingConnectionState_", string.Empty);

        private static string Relay()
        {
            ESteamNetworkingAvailability relay = SteamNetworkingUtils.GetRelayNetworkStatus(out SteamRelayNetworkStatus_t status);
            return $"relay {relay.ToString().Replace("k_ESteamNetworkingAvailability_", string.Empty)}, {status.m_debugMsg}";
        }

        private void Advertise() =>
            _joinable?.Invoke(_listen != HSteamListenSocket.Invalid && _connection == HSteamNetConnection.Invalid);

        private static SteamNetworkingConfigValue_t[] Options() => new[]
        {
            Int32(ESteamNetworkingConfigValue.k_ESteamNetworkingConfig_SendRateMin, SendRateMinBytes),
            Int32(ESteamNetworkingConfigValue.k_ESteamNetworkingConfig_SendRateMax, SendRateMaxBytes),
            Int32(ESteamNetworkingConfigValue.k_ESteamNetworkingConfig_TimeoutConnected, TimeoutConnectedMs),
        };

        private static SteamNetworkingConfigValue_t Int32(ESteamNetworkingConfigValue key, int value) =>
            new SteamNetworkingConfigValue_t
            {
                m_eValue = key,
                m_eDataType = ESteamNetworkingConfigDataType.k_ESteamNetworkingConfig_Int32,
                m_val = new SteamNetworkingConfigValue_t.OptionValue { m_int32 = value },
            };
    }
}
