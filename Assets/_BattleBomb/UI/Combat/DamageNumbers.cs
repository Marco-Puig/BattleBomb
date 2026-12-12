using System.Collections.Generic;
using BattleBomb.Gameplay.Simulation;
using UnityEngine;

namespace BattleBomb.UI.Combat
{
    /// <summary>
    /// Floating damage numbers (D20): every landed hit pops its resolved damage at the hit
    /// position, rising and fading. Font size is a serialized parameter from day one so the future
    /// settings menu can bind it — alongside a full disable — without touching this code. Partner
    /// shoves resolve no damage and therefore show nothing (D21). Purely observational.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DamageNumbers : HitObserver
    {
        [Tooltip("Camera used to project hit positions. Leave empty to use the main camera.")]
        [SerializeField] private Camera _camera;

        [Tooltip("Number text size (D20): the settings menu binds this later.")]
        [SerializeField] private int _fontSize = 30;

        [SerializeField] private float _lifetimeSeconds = 0.8f;
        [SerializeField] private float _riseUnitsPerSecond = 1.4f;

        private struct Entry
        {
            public Vector3 World;
            public int Amount;
            public float Born;
            public bool IsCrit;
            public bool IsDamageOverTime;
        }

        private readonly List<Entry> _entries = new List<Entry>();
        private GUIStyle _style;

        protected override void OnEnable()
        {
            base.OnEnable();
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
            if (hit.Damage <= 0f)
            {
                return;
            }

            _entries.Add(new Entry
            {
                World = hit.Position + Vector3.up * 2.2f,
                Amount = Mathf.Max(1, Mathf.RoundToInt(hit.Damage)),
                Born = Time.time,
                IsCrit = hit.IsCrit,
                IsDamageOverTime = hit.IsDamageOverTime,
            });
        }

        private void OnGUI()
        {
            if (_camera == null || _entries.Count == 0)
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
                if (screen.z <= 0f)
                {
                    continue;
                }

                bool crit = _entries[i].IsCrit;
                bool overTime = _entries[i].IsDamageOverTime;

                // A tick is small and quiet: the same information, styled so it never competes
                // with the strike that started it.
                float scale = crit ? 1.4f : (overTime ? 0.7f : 1f);
                HudText.Size(ref _style, Mathf.RoundToInt(_fontSize * scale));

                float alpha = 1f - age / _lifetimeSeconds;
                Rect rect = new Rect(screen.x - 60f, Screen.height - screen.y - 20f, 120f, 40f);

                Color color = crit
                    ? new Color(1f, 0.45f, 0.15f, alpha)
                    : overTime
                        ? new Color(1f, 0.62f, 0.30f, alpha * 0.85f)
                        : new Color(1f, 0.93f, 0.35f, alpha);
                HudText.Draw(rect, _entries[i].Amount.ToString(), _style, color, drop: 2f, shade: alpha);
            }
        }
    }
}
