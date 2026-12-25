using BattleBomb.Gameplay.Characters;
using BattleBomb.Gameplay.Simulation;
using UnityEngine;

namespace BattleBomb.UI.Combat
{
    /// <summary>
    /// The health of an enemy whose data has a face for a bar, along the bottom of the screen
    /// (<c>design/hud-menus/boss-bar.html</c>): no name, its face says whose it is, and the pale part is what the last
    /// hits took. It leaves the screen to an open menu. Only watches.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BossBar : MonoBehaviour
    {
        private static readonly Color Board = new Color32(0x2E, 0x22, 0x39, 0xFF);
        private static readonly Color Gold = new Color32(0xC9, 0xAB, 0x6A, 0xFF);
        private static readonly Color Ink = new Color32(0x12, 0x0D, 0x18, 0xFF);
        private static readonly Color Pale = new Color32(0xF6, 0xEF, 0xE2, 0xFF);
        private static readonly Color Health = new Color32(0xE0, 0x57, 0x4F, 0xFF);
        private static readonly Color Shine = new Color32(0xEF, 0x8A, 0x80, 0xFF);
        private static readonly Color Ring = new Color32(0x96, 0x54, 0xCD, 0xFF);

        [Tooltip("Driver whose enemies are read. Leave empty to find the one in the scene.")]
        [SerializeField] private SimulationDriver _driver;

        [Tooltip("How long the pale part waits after the first of a row of hits before it drains.")]
        [SerializeField] private float _paleSeconds = 0.6f;

        [Tooltip("How much of the whole bar the pale part drains in a second.")]
        [SerializeField] private float _drain = 0.35f;

        private EnemyActor _boss;
        private float _paleUntil;

        public bool IsShowing => _boss != null && !_driver.MenuPauseHeld;

        /// <summary>The share of its health it has left.</summary>
        public float Fraction { get; private set; }

        /// <summary>Where the pale part ends: never short of <see cref="Fraction"/>.</summary>
        public float PaleFraction { get; private set; }

        private void OnEnable()
        {
            _driver = SimulationDriver.Find(_driver);
            useGUILayout = false;
        }

        private void Update()
        {
            EnemyActor boss = Find();
            float left = boss != null ? Mathf.Clamp01(boss.Health.Current / boss.Health.Max) : 0f;
            if (boss != _boss)
            {
                _boss = boss;
                PaleFraction = left;
            }
            else if (left < Fraction && PaleFraction <= Fraction)
            {
                _paleUntil = Time.time + _paleSeconds;
            }

            Fraction = left;
            PaleFraction = Mathf.Max(left, Time.time < _paleUntil ? PaleFraction : PaleFraction - _drain * Time.deltaTime);
        }

        private EnemyActor Find()
        {
            if (_driver == null)
            {
                return null;
            }

            foreach (SimTarget target in _driver.Targets.Ordered)
            {
                if (target is EnemyActor enemy && enemy.IsConfigured && enemy.Definition.BarFace != null)
                {
                    return enemy;
                }
            }

            return null;
        }

        private void OnGUI()
        {
            if (!IsShowing || Event.current.type != EventType.Repaint)
            {
                return;
            }

            Matrix4x4 restore = GUI.matrix;
            float scale = Screen.height / 1080f;
            GUI.matrix = Matrix4x4.TRS(new Vector3(Screen.width * 0.5f, Screen.height), Quaternion.identity, new Vector3(scale, scale, 1f));

            var board = new Rect(-550f, -102f, 1100f, 66f);
            Rounded(new Rect(board.x, board.y + 6f, board.width, board.height), Ink, 20f);
            Rounded(board, Gold, 20f);
            Rounded(new Rect(board.x + 2f, board.y + 2f, board.width - 4f, board.height - 4f), Board, 18f);

            var track = new Rect(board.x + 76f, board.y + 16f, 1004f, 34f);
            Rounded(track, Ink, 17f);
            Filled(track, PaleFraction, track.height, Pale);
            Filled(track, Fraction, track.height, Health);
            Filled(track, Fraction, 11f, Shine);

            var ring = new Rect(board.x - 28f, board.center.y - 48f, 96f, 96f);
            Rounded(ring, Gold, 48f);
            Rounded(new Rect(ring.x + 4f, ring.y + 4f, 88f, 88f), Ring, 44f);
            GUI.DrawTexture(new Rect(ring.center.x - 38f, ring.center.y - 38f, 76f, 76f), _boss.Definition.BarFace, ScaleMode.ScaleToFit);
            GUI.matrix = restore;
        }

        /// <summary>The left share of the whole track, cut off square on its right, as deep from the top as asked.</summary>
        private static void Filled(Rect track, float share, float deep, Color color)
        {
            GUI.BeginClip(new Rect(track.x, track.y, track.width * share, deep));
            Rounded(new Rect(0f, 0f, track.width, track.height), color, 17f);
            GUI.EndClip();
        }

        private static void Rounded(Rect rect, Color color, float radius) =>
            GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, color, 0f, radius);
    }
}
