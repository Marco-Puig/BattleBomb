#if DEBUG || UNITY_EDITOR
using BattleBomb.Gameplay.Net;
using BattleBomb.Gameplay.Session;
using UnityEngine;

namespace BattleBomb.UI.Debug
{
    /// <summary>
    /// Development only: host or join over the local socket, with a made-up connection.
    /// Two editors under Multiplayer Play Mode: one clicks Host local at the title, the
    /// other Join. Two machines: the host first turns Other PCs on, which every start turns
    /// off, and the other pastes what it then shows. Not a menu — the real front door is the lobby.
    /// Installs itself, so no scene carries it and a release build has none.
    /// </summary>
    public sealed class NetDevOverlay : MonoBehaviour
    {
        private int _lag;
        private bool _friends;
        private string _friendId = string.Empty;
        private GUIStyle _field;

        private bool _otherMachines;
        private string _joinAt = NetSession.ThisMachine;

        /// <summary>When a "go quiet" ends (unscaled seconds), or 0 — while it lasts this window's session is switched
        /// off, so it neither hears nor says anything: a dead link, for the banner and the ten-second drop.</summary>
        private float _quietUntil;
        private bool _folded;
        private GUIStyle _style;
        private GameSession _session;
        private NetGuest _guest;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            var go = new GameObject("Net Dev Overlay");
            DontDestroyOnLoad(go);
            go.AddComponent<NetDevOverlay>();
        }

        private void OnGUI()
        {
            int fontSize = Mathf.Max(12, Screen.height / 60);
            if (_style == null || _style.fontSize != fontSize)
            {
                _style = new GUIStyle(GUI.skin.button) { fontSize = fontSize, wordWrap = true };
                _field = new GUIStyle(GUI.skin.textField) { fontSize = fontSize };
            }

            float width = fontSize * 22f;
            float row = fontSize + 10f;
            // Top-left, clear of every pointer button: an IMGUI click does not stop the same click reaching a uGUI button
            // underneath, and the front door's and the results' buttons sit along the bottom, the chest's close at its top-right.
            // Below the banner, which reaches over this corner in a small window.
            var area = new Rect(8f, 24f + Mathf.Max(14, Screen.height / 40) * 2.2f, width, row * 10f);
            GUILayout.BeginArea(area, GUI.skin.box);

            if (_session == null)
            {
                _session = FindAnyObjectByType<GameSession>();
            }

            GameSession session = _session;
            NetSession net = session != null ? session.Net : null;
            if (net != null && _quietUntil > 0f && Time.unscaledTime >= _quietUntil)
            {
                net.enabled = true;
                _quietUntil = 0f;
            }

            NetRole role = net != null ? net.Role : NetRole.Offline;

            if (GUILayout.Button(_folded ? "Net ▲" : "Net ▼", _style))
            {
                _folded = !_folded;
            }

            if (!_folded)
            {
                GUILayout.Label(net != null ? net.Status : "Offline", _style);
                if (role == NetRole.Offline)
                {
                    if (GUILayout.Button($"Lag: {NetSession.LocalLagNames[_lag]}", _style))
                    {
                        _lag = (_lag + 1) % NetSession.LocalLagNames.Count;
                        if (_friends)
                        {
                            NetSession.UseLocalFriends(true, _lag);
                        }
                    }

                    if (GUILayout.Button(_otherMachines ? "Other PCs: on" : "Other PCs: off", _style))
                    {
                        _otherMachines = !_otherMachines;
                    }

                    if (GUILayout.Button("Host local", _style))
                    {
                        NetSession.FindOrCreate().HostLocal(_lag, _otherMachines);
                    }

                    GUILayout.BeginHorizontal();
                    _joinAt = GUILayout.TextField(_joinAt, _style);
                    if (GUILayout.Button("Join", _style))
                    {
                        NetSession.FindOrCreate().JoinLocal(_lag, _joinAt.Trim());
                    }

                    GUILayout.EndHorizontal();
                }
                else
                {
                    foreach (string invite in net.Invites)
                    {
                        if (GUILayout.Button($"Copy {invite}", _style))
                        {
                            GUIUtility.systemCopyBuffer = invite;
                        }
                    }

                    if (net.HasProblem)
                    {
                        GUILayout.Label("Connection problem…", _style);
                    }

                    if (GUILayout.Button("Leave", _style))
                    {
                        net.LeaveToFrontDoor();
                    }
                }
            }

            if (!_folded && role == NetRole.Guest)
            {
                _guest = _guest != null ? _guest : FindAnyObjectByType<NetGuest>();
                string moved = _guest != null && net.PredictsOwnKnight ? $", moved {_guest.Corrections}x, last {_guest.LastCorrection:0.00}" : string.Empty;
                if (GUILayout.Button($"Prediction: {(net.PredictsOwnKnight ? "on" : "off")}{moved}", _style))
                {
                    net.PredictsOwnKnight = !net.PredictsOwnKnight;
                }
            }

            string platformPlayer = NetSession.PlatformPlayer;
            if (!_folded && GUILayout.Button(
                _friends ? "Friends: local socket" : platformPlayer != null ? "Friends: platform" : "Friends: off", _style))
            {
                // D59's open-by-default, on the development transport: every solo launch hosts on the local socket, so
                // a second editor can drop in (the platform's network fills the same slot).
                _friends = !_friends;
                NetSession.UseLocalFriends(_friends, _lag);
            }

            if (!_folded && net != null && role != NetRole.Offline)
            {
                if (_quietUntil > 0f)
                {
                    GUILayout.Label($"Quiet for {Mathf.CeilToInt(_quietUntil - Time.unscaledTime)} s", _style);
                }
                else
                {
                    GUILayout.BeginHorizontal();
                    GoQuietButton(net, 4f);
                    GoQuietButton(net, 12f);
                    GUILayout.EndHorizontal();
                }
            }

            if (!_folded && platformPlayer != null)
            {
                // The first two-home test's fallback (Task 113): read this line out to the friend, who types the number below
                // if Steam's "Join Game" does not appear.
                GUILayout.Label(platformPlayer, _style);
                if (role == NetRole.Offline)
                {
                    GUILayout.BeginHorizontal();
                    _friendId = GUILayout.TextField(_friendId, _field);
                    if (GUILayout.Button("Join", _style) && _friendId.Trim().Length > 0)
                    {
                        NetSession.FindOrCreate().JoinFriend(_friendId.Trim());
                    }

                    GUILayout.EndHorizontal();
                }
            }

            GUILayout.EndArea();
        }

        /// <summary>For testing a drop: this window goes silent for a few seconds, as a pulled cable would — the
        /// other window shows the banner after one and drops it after ten.</summary>
        private void GoQuietButton(NetSession net, float seconds)
        {
            if (GUILayout.Button($"Go quiet {seconds:0} s", _style))
            {
                net.enabled = false;
                _quietUntil = Time.unscaledTime + seconds;
            }
        }
    }
}
#endif
