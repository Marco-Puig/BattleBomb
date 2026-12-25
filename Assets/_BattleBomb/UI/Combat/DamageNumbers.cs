using System.Collections.Generic;
using BattleBomb.Core.Saves;
using BattleBomb.Gameplay.Session;
using BattleBomb.Gameplay.Simulation;
using BattleBomb.UI.Chest;
using UnityEngine;

namespace BattleBomb.UI.Combat
{
    /// <summary>
    /// Floating damage numbers (D20): every landed hit pops its resolved damage at the hit
    /// position, rising and fading, as big as the settings say or not at all. Partner
    /// shoves resolve no damage and therefore show nothing (D21). Purely observational.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DamageNumbers : HitObserver
    {
        [Tooltip("Camera used to project hit positions. Leave empty to use the main camera.")]
        [SerializeField] private Camera _camera;

        [Tooltip("Number text size on a screen 1080 tall, for each size in the settings after Off.")]
        [SerializeField] private int[] _sizes = { 34, 50, 70 };

        [SerializeField] private float _lifetimeSeconds = 0.8f;
        [SerializeField] private float _riseUnitsPerSecond = 1.4f;

        private struct Entry
        {
            public Vector3 World;
            public string Amount;
            public float Born;
            public bool IsCrit;
            public bool IsDamageOverTime;
        }

        private readonly List<Entry> _entries = new List<Entry>();
        private GUIStyle _style;
        private GameSession _session;

        private int Size => GameSession.SettingsOf(_session).DamageNumbers;

        protected override void OnEnable()
        {
            base.OnEnable();
            _session = GameSession.Find();
            useGUILayout = false;
            if (_camera == null)
            {
                _camera = Camera.main;
            }
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            _entries.Clear();
        }

        protected override void OnHit(HitEvent hit)
        {
            if (hit.Damage <= 0f || Size == 0)
            {
                return;
            }

            _entries.Add(new Entry
            {
                World = hit.Position + Vector3.up * 2.2f,
                Amount = Mathf.Max(1, Mathf.RoundToInt(hit.Damage)).ToString(),
                Born = Time.time,
                IsCrit = hit.IsCrit,
                IsDamageOverTime = hit.IsDamageOverTime,
            });
        }

        private void OnGUI()
        {
            int size = Size;
            if (Event.current.type != EventType.Repaint || _camera == null || _entries.Count == 0 || size == 0 || _driver.MenuPauseHeld)
            {
                return;
            }

            for (int i = _entries.Count - 1; i >= 0; i--)
            {
                float age = Time.time - _entries[i].Born;
                if (age > _lifetimeSeconds)
                {
                    _entries.RemoveAt(i);
                    continue;
                }

                Vector3 world = _entries[i].World + Vector3.up * (_riseUnitsPerSecond * age);
                Vector3 screen = _camera.WorldToScreenPoint(world);
                if (screen.z <= 0f || IsUnderScreen(screen.x))
                {
                    continue;
                }

                bool crit = _entries[i].IsCrit;
                bool overTime = _entries[i].IsDamageOverTime;

                // A tick is small and quiet: the same information, styled so it never competes
                // with the strike that started it.
                float scale = crit ? 1.4f : (overTime ? 0.7f : 1f);
                float unit = Screen.height / 1080f;
                _style = _style ?? new GUIStyle(GUI.skin.label) { font = UiBuild.Display, alignment = TextAnchor.MiddleCenter };
                _style.fontSize = Mathf.Max(8, Mathf.RoundToInt(_sizes[size - 1] * scale * unit));

                float alpha = Mathf.Clamp01(2f - 2f * age / _lifetimeSeconds);
                Rect rect = new Rect(screen.x - 150f * unit, Screen.height - screen.y - 70f * unit, 300f * unit, 140f * unit);

                Color color = crit
                    ? new Color(1f, 1f, 1f, alpha)
                    : overTime
                        ? new Color(1f, 0.62f, 0.30f, alpha * 0.85f)
                        : new Color(1f, 0.93f, 0.35f, alpha);
                DrawEdged(rect, _entries[i].Amount, color, 3f * unit);
            }
        }

        /// <summary>IMGUI is over every canvas, so nothing is drawn on the half an open chest or shop has.</summary>
        private bool IsUnderScreen(float x) =>
            _driver.TryGetOpenScreen(x < Screen.width * 0.5f ? 0 : 1, out _) && _driver.Players.LocalCount > 1;

        /// <summary>The number in a dark edge of its own all round, to be read over anything.</summary>
        private void DrawEdged(Rect rect, string text, Color color, float edge)
        {
            // Eight on top of each other are as faint as the text they fade with.
            _style.normal.textColor = new Color(0.1f, 0.1f, 0.09f, 1f - Mathf.Pow(1f - color.a, 0.125f));
            for (int i = 0; i < 8; i++)
            {
                float angle = i * Mathf.PI / 4f;
                GUI.Label(new Rect(rect.x + Mathf.Cos(angle) * edge, rect.y + Mathf.Sin(angle) * edge, rect.width, rect.height), text, _style);
            }

            _style.normal.textColor = color;
            GUI.Label(rect, text, _style);
        }
    }
}
