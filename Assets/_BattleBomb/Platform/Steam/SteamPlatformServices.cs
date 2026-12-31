using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using BattleBomb.Platform.Net;
using Steamworks;
using UnityEngine;

namespace BattleBomb.Platform.Steam
{
    /// <summary>
    /// Steam, behind the platform seam (D58, rule 6): who the player is, and — from Tasks 110 to 112 — the peer-to-peer
    /// network, friends joining, and the cloud. Registered before the first scene and brought up by the first caller. With
    /// the Steam client closed it declines to start, and the game runs on <see cref="NullPlatformServices"/>. Until the close-out
    /// (Task 114) steam_appid.txt names Spacewar, Valve's shared test app (Michael's decision 8a).
    /// </summary>
    public sealed class SteamPlatformServices : IPlatformServices, IPlayerIdentity, ILobbyService
    {
        /// <summary>What a goodbye is given to leave this PC before Steam's network goes with the game.</summary>
        private const int GoodbyeMs = 200;

        private readonly NullPlatformServices _offline = new NullPlatformServices();
        private SteamCallbackPump _pump;
        private readonly List<SteamP2PTransport> _transports = new List<SteamP2PTransport>();
        private static string _lastError;
        private bool _running;
        private Callback<GameRichPresenceJoinRequested_t> _joinRequested;

        /// <summary>A friend's game this player asked to join (D59) — "Join Game", an accepted invite, or the command line —
        /// waiting for the front door.</summary>
        private string _pendingJoin;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Register() => PlatformRegistry.Register(() => new SteamPlatformServices());

        public bool IsAvailable => _running;

        /// <summary>Steam achievements and leaderboards are Early Access work (M13); until then they are the offline ones.</summary>
        public IAchievements Achievements => _offline.Achievements;

        public IPlayerIdentity Identity => _running ? this : _offline.Identity;

        public ILeaderboards Leaderboards => _offline.Leaderboards;

        public ISaveStore Saves => _offline.Saves;

        public ILobbyService Lobby => _running ? this : _offline.Lobby;

        public bool Initialise()
        {
            if (_running)
            {
                return true;
            }

            if (!Packsize.Test())
            {
                Debug.LogWarning("Steam: the Steamworks.NET library does not match this platform — running offline.");
                return false;
            }

            ESteamAPIInitResult result = SteamAPI.InitEx(out string error);
            if (result != ESteamAPIInitResult.k_ESteamAPIInitResult_OK)
            {
                if (_lastError != error)
                {
                    Debug.Log($"Steam: not available ({result}: {error}) — running offline.");
                }

                _lastError = error;
                return false;
            }

            _running = true;
            // The relay's routes are measured in the background from now, so the first friend to join does not wait for it.
            SteamNetworkingUtils.InitRelayNetworkAccess();
            _joinRequested = Callback<GameRichPresenceJoinRequested_t>.Create(OnJoinRequested);
            if (JoinAddress.TryParse(System.Environment.GetCommandLineArgs(), out string launchedToJoin))
            {
                // Steam started the game to join a friend (an invite accepted while it was closed).
                _pendingJoin = launchedToJoin;
                NetTrail.Add("Steam: started to join a friend");
            }

            _pump = SteamCallbackPump.Create(this);
            Debug.Log($"Steam: signed in as {DisplayName} on app {SteamUtils.GetAppID().m_AppId}.");
            return true;
        }

        public void Shutdown()
        {
            if (!_running)
            {
                return;
            }

            HangUp();
            _running = false;
            if (_pump != null)
            {
                // Edit mode (the Steam tests) cannot Destroy; play mode must not DestroyImmediate.
                if (Application.isPlaying)
                {
                    Object.Destroy(_pump.gameObject);
                }
                else
                {
                    Object.DestroyImmediate(_pump.gameObject);
                }

                _pump = null;
            }

            _joinRequested?.Dispose();
            _joinRequested = null;
            _pendingJoin = null;
            SteamFriends.ClearRichPresence();
            SteamAPI.Shutdown();
            PlatformRegistry.Release(this);
        }

        /// <summary>A connection cannot be closed once Steam has shut down, and the friend on it would wait out the drop timer.</summary>
        private void HangUp()
        {
            bool hadFriend = false;
            foreach (SteamP2PTransport transport in _transports)
            {
                hadFriend |= !transport.Peer.IsNone;
                transport.Dispose();
            }

            _transports.Clear();
            if (hadFriend)
            {
                Thread.Sleep(GoodbyeMs);
            }
        }

        // IPlayerIdentity — the Steam ID is the save's name (Task 109); plain digits, so every store can hold it.

        public bool IsSignedIn => _running && SteamUser.BLoggedOn();

        public string UserId => _running ? SteamUser.GetSteamID().m_SteamID.ToString(CultureInfo.InvariantCulture) : string.Empty;

        public string DisplayName => _running ? SteamFriends.GetPersonaName() : "Player";

        // ILobbyService — Steam's own network (Task 110) and friends' joins (Task 111).

        public bool CanHost => _running;

        public INetTransport CreateTransport()
        {
            if (!_running)
            {
                return null;
            }

            _transports.RemoveAll(each => each.IsDisposed);
            var transport = new SteamP2PTransport(SetJoinable);
            _transports.Add(transport);
            return transport;
        }

        public bool HasJoinRequest => _pendingJoin != null;

        public bool TryTakeJoinRequest(out string address)
        {
            address = _pendingJoin;
            _pendingJoin = null;
            return address != null;
        }

        /// <summary>Friends see "Join Game" while this is set (D59). An empty value deletes the key.</summary>
        private void SetJoinable(bool joinable)
        {
            if (_running)
            {
                SteamFriends.SetRichPresence("connect", joinable ? JoinAddress.Format(SteamUser.GetSteamID().m_SteamID) : string.Empty);
            }
        }

        private void OnJoinRequested(GameRichPresenceJoinRequested_t request)
        {
            bool isJoin = JoinAddress.TryParse(request.m_rgchConnect, out string address) && address != UserId;
            NetTrail.Add(isJoin ? "Steam: asked to join a friend" : "Steam: asked to join, but not a friend's game of ours");
            if (isJoin)
            {
                _pendingJoin = address;
            }
        }
    }
}
