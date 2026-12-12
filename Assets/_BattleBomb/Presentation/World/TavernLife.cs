using System.Collections.Generic;
using BattleBomb.Core.Feel;
using BattleBomb.Gameplay.Characters;
using BattleBomb.Gameplay.Simulation;
using BattleBomb.Gameplay.World;
using UnityEngine;

namespace BattleBomb.Presentation.World
{
    /// <summary>
    /// Keeps the tavern's people alive: they breathe, mug in hand, and cheer and bounce when a player
    /// buys or sells, as the shop's <see cref="ShopSales"/> reports it. The barkeep polishes and
    /// blinks, and waves and hops to greet a player who comes within his shop's reach. A patron, who
    /// stands in no shop, sways and sips, and cheers for any shop in their stage. Observes only.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TavernLife : MonoBehaviour
    {
        [Tooltip("Driver whose players and screens are observed. Leave empty to find the one in the scene.")]
        [SerializeField] private SimulationDriver _driver;

        [SerializeField] private float _breathDepth = 0.018f;
        [SerializeField] private float _breathSeconds = 2.8f;

        [Tooltip("Degrees they rock from side to side as they breathe.")]
        [SerializeField] private float _sway;

        [Tooltip("Upward speed of the greeting hop: about 1.5 lifts him six hundredths of a unit.")]
        [SerializeField] private float _greetHop = 1.5f;

        [Tooltip("Upward speed of the bounce after a sale.")]
        [SerializeField] private float _saleBounce = 1.8f;

        [Tooltip("Highest he may rise: his legs must stay behind the bar.")]
        [SerializeField] private float _maxLift = 0.1f;

        [SerializeField] private float _stiffness = 220f;
        [SerializeField] private float _damping = 10f;

        [SerializeField] private Transform _armFront;
        [SerializeField] private Transform _armBack;

        [Tooltip("The joint the mug hangs from, turned against the front arm so the mug stays upright.")]
        [SerializeField] private Transform _mugGrip;

        [SerializeField] private Renderer _head;
        [SerializeField] private Renderer _backHand;

        [Tooltip("Neutral, blink, greet, cheer: TavernFace's order. An empty one keeps the face before it.")]
        [SerializeField] private Material[] _faces = new Material[4];

        [Tooltip("Where the mug arm goes in each mood, in TavernFace's order. The barkeep holds his across his chest, where the rag can reach it.")]
        [SerializeField] private float[] _mugAngles = { -60f, -60f, -60f, -60f };

        [SerializeField] private Material _clothHand;
        [SerializeField] private Material _openHand;

        [SerializeField] private float _holdSwing = 3f;
        [SerializeField] private float _polishAngle = 60f;
        [SerializeField] private float _polishSwing = 14f;
        [SerializeField] private float _polishSeconds = 0.7f;
        [SerializeField] private float _waveAngle = 150f;
        [SerializeField] private float _waveSwing = 15f;
        [SerializeField] private float _waveSeconds = 0.35f;
        [SerializeField] private float _armStiffness = 260f;
        [SerializeField] private float _armDamping = 22f;

        [SerializeField] private float _greetSeconds = 1.2f;
        [SerializeField] private float _cheerSeconds = 0.9f;

        [Tooltip("How long a blink lasts, or a patron's sip.")]
        [SerializeField] private float _blinkSeconds = 0.12f;

        [Tooltip("Shortest and longest wait between blinks or sips, in seconds.")]
        [SerializeField] private Vector2 _blinkGap = new Vector2(2.5f, 5f);

        private readonly HashSet<int> _inReach = new HashSet<int>();
        private WorldInteractable _shop;
        private ShopSales _sales;
        private Spring _lift = Spring.At(0f);
        private Spring _armFrontAngle;
        private Spring _armBackAngle;
        private TavernMood _mood;
        private Vector3 _restPosition;
        private Vector3 _restScale;
        private float _breath;
        private float _polish;
        private float _wave;

        private void OnEnable()
        {
            if (_driver == null)
            {
                _driver = FindAnyObjectByType<SimulationDriver>();
            }

            _shop = GetComponentInParent<WorldInteractable>();
            _restPosition = transform.localPosition;
            _restScale = transform.localScale;
            _breath = Random.value * _breathSeconds;
            _polish = Random.value;
            _armFrontAngle = Spring.At(_mugAngles[0]);
            _armBackAngle = Spring.At(_polishAngle);
            _mood = TavernMood.Calm(NextBlinkGap());
            if (_driver != null)
            {
                _driver.ScreenChanged += OnScreenChanged;
            }
        }

        private void OnDisable()
        {
            if (_driver != null)
            {
                _driver.ScreenChanged -= OnScreenChanged;
            }

            Listen(null);
            _inReach.Clear();
            _lift = Spring.At(0f);
            transform.localPosition = _restPosition;
            transform.localScale = _restScale;
            transform.localRotation = Quaternion.identity;
            Pose(_mugAngles[0], _polishAngle, TavernFace.Neutral, false);
        }

        /// <summary>A shop's screen opened. The barkeep listens for sales at his own; a patron at any in their stage.</summary>
        private void OnScreenChanged(int player, InteractionKind kind, bool open)
        {
            if (open && kind == InteractionKind.Shopkeeper && _driver.TryGetOpenInteractable(player, out WorldInteractable shop)
                && (_shop != null ? shop == _shop : shop.gameObject.scene == gameObject.scene))
            {
                Listen(shop.GetComponentInChildren<ShopSales>());
            }
        }

        private void Listen(ShopSales sales)
        {
            if (_sales != null)
            {
                _sales.Sold -= OnSold;
            }

            _sales = sales;
            if (_sales != null)
            {
                _sales.Sold += OnSold;
            }
        }

        private void OnSold(int player, int change)
        {
            _lift = _lift.Kicked(_saleBounce);
            _mood = _mood.Sold(_cheerSeconds);
        }

        private void LateUpdate()
        {
            if (_driver != null && _shop != null)
            {
                WatchReach();
            }

            float dt = Time.deltaTime;
            _lift = _lift.Step(0f, _stiffness, _damping, dt);
            _breath = (_breath + dt) % _breathSeconds;
            float breath = Mathf.Sin(_breath / _breathSeconds * Mathf.PI * 2f);
            float stretch = 1f + breath * _breathDepth + Mathf.Clamp(_lift.Velocity * 0.02f, -0.06f, 0.08f);
            transform.localScale = new Vector3(_restScale.x / Mathf.Sqrt(stretch), _restScale.y * stretch, _restScale.z);
            transform.localPosition = _restPosition + Vector3.up * Mathf.Min(_lift.Value, _maxLift);
            transform.localRotation = Quaternion.Euler(0f, 0f, breath * _sway);

            _mood = _mood.Step(dt, _blinkSeconds, NextBlinkGap());
            _polish = (_polish + dt / _polishSeconds) % 1f;
            _wave = (_wave + dt / _waveSeconds) % 1f;
            bool waving = _mood.Waving;
            float rub = Mathf.Sin(_polish * Mathf.PI * 2f);
            float target = waving
                ? _waveAngle + Mathf.Sin(_wave * Mathf.PI * 2f) * _waveSwing
                : _polishAngle + rub * _polishSwing;
            _armBackAngle = _armBackAngle.Step(target, _armStiffness, _armDamping, dt);
            _armFrontAngle = _armFrontAngle.Step(_mugAngles[(int)_mood.Face], _armStiffness, _armDamping, dt);
            Pose(_armFrontAngle.Value - (waving ? 0f : rub * _holdSwing), _armBackAngle.Value, _mood.Face, waving);
        }

        private void Pose(float front, float back, TavernFace face, bool waving)
        {
            if (_armFront == null || _armBack == null || _mugGrip == null || _head == null || _backHand == null)
            {
                return;
            }

            _armFront.localRotation = Quaternion.Euler(0f, 0f, front);
            _mugGrip.localRotation = Quaternion.Euler(0f, 0f, -front);
            _armBack.localRotation = Quaternion.Euler(0f, 0f, back);
            if ((int)face < _faces.Length)
            {
                Show(_head, _faces[(int)face]);
            }

            Show(_backHand, waving ? _openHand : _clothHand);
        }

        private static void Show(Renderer renderer, Material material)
        {
            if (material != null && renderer.sharedMaterial != material)
            {
                renderer.sharedMaterial = material;
            }
        }

        private float NextBlinkGap() => Random.Range(_blinkGap.x, _blinkGap.y);

        private void WatchReach()
        {
            float radius = _shop.Radius;
            IReadOnlyList<CharacterActor> players = _driver.Characters.Ordered;
            for (int i = 0; i < players.Count; i++)
            {
                Vector3 to = players[i].Position - _shop.Position;
                to.y = 0f;
                int id = players[i].PlayerId.Value;
                if (to.sqrMagnitude <= radius * radius)
                {
                    if (_inReach.Add(id))
                    {
                        _lift = _lift.Kicked(_greetHop);
                        _mood = _mood.Greeted(_greetSeconds);
                    }
                }
                else
                {
                    _inReach.Remove(id);
                }
            }
        }
    }
}
