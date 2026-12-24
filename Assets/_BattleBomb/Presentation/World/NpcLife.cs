using System.Collections.Generic;
using BattleBomb.Core.Feel;
using BattleBomb.Gameplay.Characters;
using BattleBomb.Gameplay.Simulation;
using BattleBomb.Gameplay.World;
using BattleBomb.Presentation.Enemies;
using UnityEngine;

namespace BattleBomb.Presentation.World
{
    /// <summary>
    /// Keeps people alive who do not fight. The tavern's breathe, mug in hand, and cheer and bounce when a player
    /// buys or sells, as the shop's <see cref="ShopSales"/> reports it. The barkeep polishes and
    /// blinks, and waves and hops to greet a player who comes within his shop's reach. A patron, who
    /// stands in no shop, sways and sips, and cheers for any shop in their stage. A spectator is one card without
    /// arms: it cheers for a sale as a patron does, and when a knight is hurt, and boos when an enemy is beaten. Observes only.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class NpcLife : HitObserver
    {
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        [Tooltip("A spectator: watches the fight too, and bounces at most as high as after a sale.")]
        [SerializeField] private bool _watchesFight;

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

        [Tooltip("Neutral, blink, greet, cheer, boo: NpcFace's order. An empty one keeps the face before it.")]
        [SerializeField] private Material[] _faces = new Material[4];

        [Tooltip("Where the mug arm goes in each mood, in NpcFace's order. The barkeep holds his across his chest, where the rag can reach it.")]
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
        private NpcMood _mood;
        private Vector3 _restPosition;
        private Vector3 _restScale;
        private float _breath;
        private float _polish;
        private float _wave;
        private float _lastX;

        protected override void OnEnable()
        {
            base.OnEnable();
            _shop = GetComponentInParent<WorldInteractable>();
            _restPosition = transform.localPosition;
            _restScale = transform.localScale;
            _breath = Random.value * _breathSeconds;
            _polish = Random.value;
            _armFrontAngle = Spring.At(_mugAngles[0]);
            _armBackAngle = Spring.At(_polishAngle);
            _mood = NpcMood.Calm(NextBlinkGap());
            if (_driver != null && _watchesFight)
            {
                // Of any element, in the colour an enemy of that element has, paled so that a dark one's face can be read from afar.
                var paint = new MaterialPropertyBlock();
                paint.SetColor(BaseColor, EnemyCard.OverGrey(Color.Lerp(_driver.ColorOf(_driver.Elements.Ids[Random.Range(0, _driver.Elements.Count)], overDrawing: true), Color.white, 0.2f)));
                _head.SetPropertyBlock(paint);
            }

            if (_driver != null)
            {
                _driver.ScreenChanged += OnScreenChanged;
            }
        }

        protected override void OnDisable()
        {
            base.OnDisable();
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
        }

        protected override void OnHit(HitEvent hit)
        {
            bool isBeaten = hit.Target is EnemyActor enemy && enemy.IsDepleted;
            if (_watchesFight && (isBeaten || (hit.Target is CharacterActor && !hit.IsPartner)))
            {
                React(isBeaten ? NpcFace.Boo : NpcFace.Cheer, _saleBounce * Random.Range(0.4f, 1f), _cheerSeconds * Random.Range(0.6f, 1.2f));
            }
        }

        /// <summary>A shop's screen opened. The barkeep listens for sales at his own; a patron or a spectator at any in their stage.</summary>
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

        private void OnSold(int player, int change) => React(NpcFace.Cheer, _saleBounce, _cheerSeconds);

        private void React(NpcFace face, float bounce, float seconds)
        {
            _lift = _lift.Kicked(bounce);
            _mood = _mood.Wearing(face, seconds);
        }

        private void LateUpdate()
        {
            if (_driver != null && _shop != null)
            {
                WatchReach();
            }

            float dt = Time.deltaTime;
            float x = transform.position.x;
            if (_watchesFight && Mathf.Abs(x - _lastX) > 0.5f * dt && _lift.Value <= 0f && _lift.Velocity <= 0f)
            {
                _lift = Spring.At(0f).Kicked(_saleBounce * Random.Range(0.5f, 1f));
            }

            _lastX = x;
            _lift = _lift.Step(0f, _stiffness, _damping, dt);
            _breath = (_breath + dt) % _breathSeconds;
            float breath = Mathf.Sin(_breath / _breathSeconds * Mathf.PI * 2f);
            float stretch = 1f + breath * _breathDepth + Mathf.Clamp(_lift.Velocity * 0.02f, -0.06f, 0.08f);
            transform.localScale = new Vector3(_restScale.x / Mathf.Sqrt(stretch), _restScale.y * stretch, _restScale.z);
            transform.localPosition = _restPosition + Vector3.up * Mathf.Min(_lift.Value, _maxLift);
            transform.localRotation = Quaternion.Euler(0f, 0f, breath * _sway);

            _mood = _mood.Step(dt, _blinkSeconds, NextBlinkGap());
            Wear(_mood.Face);
            if (_armFront == null)
            {
                return;
            }

            _polish = (_polish + dt / _polishSeconds) % 1f;
            _wave = (_wave + dt / _waveSeconds) % 1f;
            bool waving = _mood.Waving;
            float rub = Mathf.Sin(_polish * Mathf.PI * 2f);
            float target = waving
                ? _waveAngle + Mathf.Sin(_wave * Mathf.PI * 2f) * _waveSwing
                : _polishAngle + rub * _polishSwing;
            _armBackAngle = _armBackAngle.Step(target, _armStiffness, _armDamping, dt);
            _armFrontAngle = _armFrontAngle.Step(_mugAngles[(int)_mood.Face], _armStiffness, _armDamping, dt);
            Pose(_armFrontAngle.Value - (waving ? 0f : rub * _holdSwing), _armBackAngle.Value, waving);
        }

        private void Pose(float front, float back, bool waving)
        {
            _armFront.localRotation = Quaternion.Euler(0f, 0f, front);
            _mugGrip.localRotation = Quaternion.Euler(0f, 0f, -front);
            _armBack.localRotation = Quaternion.Euler(0f, 0f, back);
            Show(_backHand, waving ? _openHand : _clothHand);
        }

        private static bool Show(Renderer renderer, Material material)
        {
            bool isNew = material != null && renderer.sharedMaterial != material;
            if (isNew)
            {
                renderer.sharedMaterial = material;
            }

            return isNew;
        }

        /// <summary>Puts a face on. A spectator is all face, and its drawings differ in size, so its card takes the size of each.</summary>
        private void Wear(NpcFace face)
        {
            if (Show(_head, _faces[(int)face]) && _watchesFight)
            {
                Texture drawing = _head.sharedMaterial.mainTexture;
                _head.transform.localScale = new Vector3(drawing.width, drawing.height, 1f);
                _head.transform.localPosition = new Vector3(0f, drawing.height * 0.5f, 0f);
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
                        React(NpcFace.Greet, _greetHop, _greetSeconds);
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
