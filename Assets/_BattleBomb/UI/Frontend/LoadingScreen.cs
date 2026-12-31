using System.Linq;
using BattleBomb.Core.Chapters;
using BattleBomb.Core.Players;
using BattleBomb.Gameplay.Net;
using BattleBomb.Gameplay.World;
using BattleBomb.UI.Chest;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BattleBomb.UI.Frontend
{
    /// <summary>
    /// Covers the screen from the front door until the stage stands: a slime rides the bar,
    /// over one tip. It holds nothing up: it leaves the moment the stage is there to be looked at. IMGUI, since a canvas would lie under the combat HUD.
    /// </summary>
    internal sealed class LoadingScreen : MonoBehaviour
    {
        /// <summary>In front of everything the HUD draws.</summary>
        internal const int Depth = -100;

        private static readonly (PromptKey Key, string Text)[] Tips =
        {
            (PromptKey.Heavy, "Hold {0} to charge a heavy attack."),
            (PromptKey.Magic, "Press Down and {0} for a burst all round you."),
            (PromptKey.Magic, "Press {0} in the air for a second jump."),
            (PromptKey.Light, "Press {0} beside a fallen friend to revive them."),
        };

        /// <summary>One for each twist, in their order (working labels).</summary>
        private static readonly string[] Twists =
        {
            null,
            "Together: every group arrives with the one before it.",
            "Joining: slimes left alone soon join, and more of them come.",
            "Armoured: one enemy in four carries a prize inside.",
            "Big ones: one of every group is a size bigger.",
        };

        private string _title;
        private string _twist;
        private string _tip;
        private Texture _slime;
        private Texture _face;
        private StageRunner _stages;
        private GUIStyle _style;
        private Scene _from;
        private float _filled;

        internal static void Show(string title, Twist twist, InputFamily family, Texture slime, Texture face)
        {
            var screen = new GameObject("Loading Screen").AddComponent<LoadingScreen>();
            DontDestroyOnLoad(screen.gameObject);
            (PromptKey key, string text) = Tips[Random.Range(0, Tips.Length)];
            screen._from = SceneManager.GetActiveScene();
            screen._title = title;
            screen._twist = Twists.ElementAtOrDefault((int)twist);
            screen._tip = string.Format(text, PromptRow.Inline(family, key));
            screen._slime = slime;
            screen._face = face;
        }

        private void Update()
        {
            Scene now = SceneManager.GetActiveScene();
            bool isThere = now.name == NetSession.GameplayScene;
            if (isThere && _stages == null)
            {
                _stages = FindAnyObjectByType<StageRunner>();
            }

            if (now != _from && (!isThere || (_stages != null && _stages.IsStageSet)))
            {
                Destroy(gameObject);
                return;
            }

            float done = _stages != null ? 0.4f + 0.6f * _stages.LoadProgress : 0.4f;
            _filled = Mathf.MoveTowards(_filled, done, Mathf.Min(Time.unscaledDeltaTime, 0.05f) * 2f);
        }

        private void OnGUI()
        {
            GUI.depth = Depth;
            float unit = Screen.height / 1080f;
            float left = (Screen.width - 1920f * unit) * 0.5f;
            Rect At(float x, float y, float width, float height) => new Rect(left + x * unit, y * unit, width * unit, height * unit);

            Fill(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture, UiBuild.Bed);
            Fill(At(-100f, 760f, 1100f, 520f), UiBuild.Disc.texture, UiBuild.Board);
            Fill(At(820f, 800f, 1300f, 520f), UiBuild.Disc.texture, UiBuild.BoardDeep);

            Write(At(0f, 400f, 1920f, 100f), _title, UiBuild.Display, 92f * unit, UiBuild.Gold);
            Write(At(0f, 496f, 1920f, 56f), _twist, UiBuild.Display, 44f * unit, UiBuild.Bone);
            Write(At(0f, 970f, 1920f, 60f), _tip, UiBuild.Ui, UiText.Wanted(UiBuild.MinText) * unit, UiBuild.Bone);

            Fill(At(508f, 676f, 904f, 26f), Texture2D.whiteTexture, UiBuild.BrassDim);
            Fill(At(510f, 678f, 900f, 22f), Texture2D.whiteTexture, UiBuild.Well);
            Fill(At(510f, 678f, 900f * _filled, 22f), Texture2D.whiteTexture, UiBuild.Gold);

            float hop = Mathf.Abs(Mathf.Sin(Time.unscaledTime * 7f)) * 24f;
            Rect slime = At(510f + 900f * _filled - 65f, 678f - 118f - hop, 130f, 130f);
            Fill(slime, _slime, UiBuild.Gold);
            Fill(slime, _face, Color.white);
        }

        private static void Fill(Rect rect, Texture texture, Color color)
        {
            if (texture != null)
            {
                GUI.DrawTexture(rect, texture, ScaleMode.StretchToFill, true, 0f, color, 0f, 0f);
            }
        }

        private void Write(Rect rect, string text, Font font, float size, Color color)
        {
            _style ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, richText = true };
            _style.font = font;
            _style.fontSize = Mathf.RoundToInt(size);
            _style.normal.textColor = color;
            GUI.Label(rect, text, _style);
        }
    }
}
