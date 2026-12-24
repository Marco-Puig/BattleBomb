using System;
using System.Collections.Generic;
using System.Linq;
using BattleBomb.Core.Saves;
using UnityEngine;

namespace BattleBomb.Gameplay.Session
{
    /// <summary>
    /// Puts the machine's display settings to work. A new screen mode is only tried: it goes back by itself unless somebody who
    /// can see it keeps it. On the session's object, so no page that closes and no scene that changes can strand it.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DisplayModes : MonoBehaviour
    {
        public const float TrySeconds = 10f;

        private GameSession _session;
        private DisplayChoice _before;
        private float _left;

        /// <summary>Changes the screen itself. The editor's game view has none to change; the suites watch what is asked.</summary>
        public static Action<DisplayChoice> Show { get; set; } = choice =>
        {
            if (!Application.isEditor && !Application.isMobilePlatform)
            {
                Screen.SetResolution(choice.Width, choice.Height, choice.IsWindow ? FullScreenMode.Windowed : FullScreenMode.FullScreenWindow);
            }
        };

        public static DisplayChoice Now => new DisplayChoice(Screen.fullScreenMode == FullScreenMode.Windowed, Screen.width, Screen.height);

        public bool IsTrying => _left > 0f;

        public int SecondsLeft => Mathf.CeilToInt(_left);

        /// <summary>What was last asked of the screen, which takes a frame to follow.</summary>
        public DisplayChoice Shown { get; private set; }

        public static DisplayModes Of(GameSession session)
        {
            DisplayModes modes = session.GetComponent<DisplayModes>();
            modes = modes != null ? modes : session.gameObject.AddComponent<DisplayModes>();
            modes._session = session;
            return modes;
        }

        /// <summary>Every size this screen can show, smallest first and its own last.</summary>
        public static IReadOnlyList<Vector2Int> Sizes()
        {
            var own = new Vector2Int(Display.main.systemWidth, Display.main.systemHeight);
            return Screen.resolutions.Select(each => new Vector2Int(each.width, each.height))
                .Where(size => size != own && size.x >= 1024 && size.x <= own.x && size.y <= own.y)
                .Distinct().OrderBy(size => size.x).ThenBy(size => size.y).Append(own).ToArray();
        }

        /// <summary>The pace of drawing. The editor keeps its own: what is set there while playing stays in the project.</summary>
        internal static void Pace(LocalSettings settings)
        {
            if (!Application.isEditor && !Application.isMobilePlatform)
            {
                QualitySettings.vSyncCount = settings.IsVSync ? 1 : 0;
                Application.targetFrameRate = settings.FrameCap > 0 ? settings.FrameCap : -1;
            }
        }

        public void Try(DisplayChoice choice)
        {
            _before = IsTrying ? _before : Now;
            if (!_session.Settings.Display.IsSet && !Application.isEditor)
            {
                // Unity remembers the last mode over a restart, so a game ended in a black one has to know what to go back to.
                _session.Settings.KeepDisplay(_before);
                _session.KeepSettings();
            }

            _left = TrySeconds;
            Ask(choice);
        }

        public void Keep()
        {
            _left = 0f;
            _session.Settings.KeepDisplay(Shown);
            _session.KeepSettings();
        }

        public void GoBack()
        {
            if (IsTrying)
            {
                _left = 0f;
                Ask(_before);
            }
        }

        private void Ask(DisplayChoice choice)
        {
            Shown = choice;
            Show(choice);
        }

        /// <summary>A screen can take a second to change, in one long frame, and that second is nobody's to decide in.</summary>
        private void Update()
        {
            if (IsTrying && _left <= Time.unscaledDeltaTime)
            {
                GoBack();
            }
            else if (IsTrying)
            {
                _left -= Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            }
        }

        private void OnDestroy() => GoBack();
    }
}
