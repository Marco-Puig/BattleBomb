using BattleBomb.Gameplay.Net;
using BattleBomb.Gameplay.Simulation;
using BattleBomb.UI.Chest;
using BattleBomb.UI.Frontend;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BattleBomb.UI.Combat
{
    /// <summary>
    /// One line at the top of the screen when the connection has something to say, a guest
    /// dropping in waits for a checkpoint room here, or where a bug report went. In a fight it is under the player panels, and
    /// at the front door in the corner beside the heading. IMGUI, so it shows over the loading screen.
    /// Installs itself, so no scene carries it; with nothing to say it draws nothing.
    /// </summary>
    public sealed class NetBanner : MonoBehaviour
    {
        private GUIStyle _style;
        private NetGuest _guest;
        private SimulationDriver _driver;
        private Gameplay.World.StageRunner _runner;
        private Gameplay.Session.CouchJoin _couch;
        private float _nextLook;
        private Gameplay.Session.GameSession _session;

        /// <summary>How long the host is told its guest left.</summary>
        private const double LeftSeconds = 3.0;

        /// <summary>Longer, as it has two versions to read.</summary>
        private const double TurnedAwaySeconds = 12.0;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            var go = new GameObject("Net Banner");
            DontDestroyOnLoad(go);
            go.AddComponent<NetBanner>();
        }

        private void OnEnable()
        {
            SceneManager.activeSceneChanged += OnSceneChanged;
            useGUILayout = false;
        }

        private void OnDisable() => SceneManager.activeSceneChanged -= OnSceneChanged;

        private void OnSceneChanged(Scene from, Scene to)
        {
            _guest = null;
            _nextLook = 0f;
        }

        /// <summary>What the banner says now, or null. Public for the smoke suite.</summary>
        public string Line
        {
            get
            {
                // Looked for at most twice a second, never every frame: searching the scene is slow.
                if ((_guest == null || _session == null || _driver == null) && Time.unscaledTime >= _nextLook)
                {
                    if (_guest == null && _session != null && _session.Net != null && _session.Net.Role == NetRole.Guest)
                    {
                        _guest = FindAnyObjectByType<NetGuest>();
                    }

                    if (_driver == null)
                    {
                        _driver = FindAnyObjectByType<SimulationDriver>();
                        _runner = FindAnyObjectByType<Gameplay.World.StageRunner>();
                        _couch = FindAnyObjectByType<Gameplay.Session.CouchJoin>();
                    }

                    if (_session == null)
                    {
                        _session = Gameplay.Session.GameSession.Find();
                    }

                    _nextLook = Time.unscaledTime + 0.5f;
                }

                if (Gameplay.Session.BugReport.Said != null)
                {
                    return Gameplay.Session.BugReport.Said;
                }

                NetSession net = _session != null ? _session.Net : null;
                if (net != null && net.HasProblem)
                {
                    // From one second of silence; at ten it is a drop.
                    return "Connection problem…";
                }

                if (net != null && Time.unscaledTimeAsDouble - net.GuestLeftAt < LeftSeconds)
                {
                    return "Player 2 left.";
                }

                if (net != null && Time.unscaledTimeAsDouble - net.TurnedAwayAt < TurnedAwaySeconds)
                {
                    return net.TurnedAway;
                }

                if (_driver != null && _driver.HoldForPeer)
                {
                    return "Waiting for Player 2 to load.";
                }

                if (_driver != null && !_driver.IsOnline && net != null && net.Role == NetRole.Host && net.IsConnected)
                {
                    return net.GuestReady ? "Your friend comes in at the next checkpoint room." : "A friend is here and picks a hero.";
                }

                if (_guest != null && _guest.WaitingToAppear)
                {
                    // True while they walk to one, and in one for the moment it takes.
                    return "You join the host in a checkpoint room.";
                }

                if (_couch != null && _couch.IsInviting)
                {
                    return "Player 2 can join: press a button on the other controller.";
                }

                if (_runner != null && _runner.WaitedFor is Core.Players.PlayerId late)
                {
                    return $"Waiting for Player {late.Value + 1}.";
                }

                if (NetSession.FriendJoinWaiting)
                {
                    // Taken at the front door (Task 111); while it waits, the player is told how to get there.
                    return "A friend's game is waiting — leave this one to join it.";
                }

                return null;
            }
        }

        private void OnGUI()
        {
            string line = Line;
            if (line == null)
            {
                return;
            }

            GUI.depth = LoadingScreen.Depth - 1;
            int fontSize = UiText.Wanted(Mathf.Max(14, Screen.height / 36));
            if (_style == null || _style.fontSize != fontSize)
            {
                _style = new GUIStyle(GUI.skin.box) { fontSize = fontSize, alignment = TextAnchor.MiddleCenter, wordWrap = true };
            }

            bool isFight = _driver != null;
            float width = isFight ? Mathf.Min(Screen.width - 32f, fontSize * 30f) : Screen.width * 0.23f;
            float height = Mathf.Max(fontSize * 2.2f, _style.CalcHeight(new GUIContent(line), width));
            var area = new Rect(isFight ? (Screen.width - width) * 0.5f : Screen.width * 0.948f - width, isFight ? Screen.height * 0.16f : 16f, width, height);
            GUI.DrawTexture(area, Texture2D.whiteTexture, ScaleMode.StretchToFill, false, 0f, UiBuild.Bed, 0f, 0f);
            GUI.Box(area, line, _style);
        }
    }
}
