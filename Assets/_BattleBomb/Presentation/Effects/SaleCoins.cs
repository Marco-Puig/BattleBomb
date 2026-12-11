using System.Collections.Generic;
using BattleBomb.Gameplay.Characters;
using BattleBomb.Presentation.World;
using UnityEngine;

namespace BattleBomb.Presentation.Effects
{
    /// <summary>
    /// A sale's coins (EFFECTS.md): a handful pops up one after another and arcs across the counter,
    /// spinning, lands, bounces once and fades, so nothing is left lying around. A purchase throws
    /// them from the player to the keeper's counter, a sale from the counter to the player's feet,
    /// and a bigger sale throws more, up to a cap. A coin spins by narrowing its face until the edge
    /// drawing takes over. Every shop carries one beside the <see cref="ShopSales"/> it listens to.
    /// Observes only.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SaleCoins : MonoBehaviour
    {
        [SerializeField] private ParticleSystem _faces;
        [SerializeField] private ParticleSystem _edges;

        [Tooltip("Where coins land on the keeper's side, his counter top, from the shop's position in world units.")]
        [SerializeField] private Vector3 _counter = new Vector3(0f, 0.85f, -0.3f);

        [Tooltip("How high above a player's feet coins leave their hand.")]
        [SerializeField] private float _hand = 0.9f;

        [Tooltip("How far in front of a player's feet coins land, so the player never hides them.")]
        [SerializeField] private float _front = 0.6f;

        [Tooltip("Fewest and most coins one sale throws; between them, the square root of the coins moved.")]
        [SerializeField] private Vector2Int _count = new Vector2Int(3, 12);

        [Tooltip("Lowest and highest a coin pops above the higher end of its throw, so every throw arcs over heads.")]
        [SerializeField] private Vector2 _apex = new Vector2(0.45f, 0.75f);

        [Tooltip("Seconds between one coin leaving and the next, so a sale pours rather than lands in a clump.")]
        [SerializeField] private float _stagger = 0.05f;

        [SerializeField] private float _gravity = 14f;
        [SerializeField] private float _spread = 0.55f;
        [SerializeField] private Vector2 _size = new Vector2(0.36f, 0.44f);

        [Tooltip("Turns a second a coin spins in the air, fewest and most.")]
        [SerializeField] private Vector2 _turns = new Vector2(2f, 3.5f);

        [Tooltip("How much of its landing speed a coin keeps for its one bounce.")]
        [SerializeField] private float _bounce = 0.3f;

        [SerializeField] private float _fadeSeconds = 0.3f;

        [Tooltip("How narrow a face may squash before the edge drawing is shown instead.")]
        [SerializeField] private float _edgeBelow = 0.3f;

        private readonly List<Coin> _coins = new List<Coin>();
        private ParticleSystem.Particle[] _faceBuffer = new ParticleSystem.Particle[16];
        private ParticleSystem.Particle[] _edgeBuffer = new ParticleSystem.Particle[16];
        private ShopSales _sales;
        private bool _drawing;

        private struct Coin
        {
            public Vector3 From;
            public Vector3 Launch;
            public Vector3 Landing;
            public Vector3 Rebound;
            public float Flight;
            public float Age;
            public float Turn;
            public float Spin;
            public float Size;
        }

        private void OnEnable()
        {
            _sales = GetComponentInParent<ShopSales>();
            if (_sales != null)
            {
                _sales.Sold += OnSold;
            }

            Play(_faces);
            Play(_edges);
        }

        private void OnDisable()
        {
            if (_sales != null)
            {
                _sales.Sold -= OnSold;
            }

            _coins.Clear();
            Show(_faces, _faceBuffer, 0);
            Show(_edges, _edgeBuffer, 0);
            _drawing = false;
        }

        private void OnSold(int player, int change)
        {
            CharacterActor actor = PlayerOf(player);
            if (actor == null || change == 0 || _sales.Shop == null)
            {
                return;
            }

            Vector3 counter = _sales.Shop.Position + _counter;
            Vector3 feet = actor.Position;
            int count = Mathf.Clamp(Mathf.RoundToInt(Mathf.Sqrt(Mathf.Abs(change))), _count.x, _count.y);
            for (int i = 0; i < count; i++)
            {
                float along = Random.Range(-_spread, _spread);
                float depth = Random.Range(0f, _spread * 0.4f);
                Vector3 hand = feet + new Vector3(along * 0.3f, _hand, 0f);
                Vector3 top = counter + new Vector3(along, 0f, -depth * 0.5f);
                Vector3 floor = feet + new Vector3(along, 0f, -_front - depth);
                Vector3 from = change < 0 ? hand : top + Vector3.up * 0.15f;
                Vector3 to = change < 0 ? top : floor;
                float rise = Mathf.Max(from.y, to.y) + Random.Range(_apex.x, _apex.y) - from.y;
                float up = Mathf.Sqrt(2f * _gravity * rise);
                float flight = (up + Mathf.Sqrt(up * up - 2f * _gravity * (to.y - from.y))) / _gravity;
                Vector3 launch = new Vector3((to.x - from.x) / flight, up, (to.z - from.z) / flight);
                float landing = up - _gravity * flight;
                _coins.Add(new Coin
                {
                    From = from,
                    Launch = launch,
                    Landing = to,
                    Rebound = new Vector3(launch.x * 0.3f, -landing * _bounce, launch.z * 0.3f),
                    Flight = flight,
                    Age = -i * _stagger,
                    Turn = Random.value * Mathf.PI,
                    Spin = Random.Range(_turns.x, _turns.y) * Mathf.PI * 2f,
                    Size = Random.Range(_size.x, _size.y),
                });
            }
        }

        private void LateUpdate()
        {
            if (_coins.Count == 0 && !_drawing)
            {
                return;
            }

            if (_faceBuffer.Length < _coins.Count)
            {
                _faceBuffer = new ParticleSystem.Particle[_coins.Count * 2];
                _edgeBuffer = new ParticleSystem.Particle[_coins.Count * 2];
            }

            float dt = Time.deltaTime;
            int faces = 0;
            int edges = 0;
            for (int i = _coins.Count - 1; i >= 0; i--)
            {
                Coin coin = _coins[i];
                coin.Age += dt;
                if (coin.Age < 0f)
                {
                    _coins[i] = coin;
                    continue;
                }

                float hop = 2f * coin.Rebound.y / _gravity;
                float settled = coin.Flight + hop;
                if (coin.Age >= settled + _fadeSeconds)
                {
                    _coins.RemoveAt(i);
                    continue;
                }

                Vector3 at;
                if (coin.Age < coin.Flight)
                {
                    at = coin.From + coin.Launch * coin.Age + Vector3.down * (0.5f * _gravity * coin.Age * coin.Age);
                    coin.Turn += coin.Spin * dt;
                }
                else if (coin.Age < settled)
                {
                    float s = coin.Age - coin.Flight;
                    at = coin.Landing + coin.Rebound * s + Vector3.down * (0.5f * _gravity * s * s);
                    coin.Turn += coin.Spin * 0.5f * dt;
                }
                else
                {
                    at = coin.Landing + new Vector3(coin.Rebound.x, 0f, coin.Rebound.z) * hop;
                    coin.Turn = Mathf.MoveTowards(coin.Turn, Mathf.Round(coin.Turn / Mathf.PI) * Mathf.PI, 12f * dt);
                }

                _coins[i] = coin;
                float alpha = coin.Age < settled ? 1f : 1f - (coin.Age - settled) / _fadeSeconds;
                float width = Mathf.Abs(Mathf.Cos(coin.Turn));
                if (width >= _edgeBelow)
                {
                    _faceBuffer[faces++] = Drawn(at, new Vector3(coin.Size * width, coin.Size, 1f), alpha);
                }
                else
                {
                    _edgeBuffer[edges++] = Drawn(at, new Vector3(coin.Size, coin.Size, 1f), alpha);
                }
            }

            Show(_faces, _faceBuffer, faces);
            Show(_edges, _edgeBuffer, edges);
            _drawing = _coins.Count > 0;
        }

        private CharacterActor PlayerOf(int player)
        {
            if (_sales == null || _sales.Driver == null)
            {
                return null;
            }

            IReadOnlyList<CharacterActor> players = _sales.Driver.Characters.Ordered;
            for (int i = 0; i < players.Count; i++)
            {
                if (players[i].PlayerId.Value == player)
                {
                    return players[i];
                }
            }

            return null;
        }

        private static ParticleSystem.Particle Drawn(Vector3 at, Vector3 size, float alpha) => new ParticleSystem.Particle
        {
            position = at,
            velocity = Vector3.zero,
            startSize3D = size,
            startColor = new Color(1f, 1f, 1f, alpha),
            startLifetime = 10f,
            remainingLifetime = 10f,
        };

        private static void Play(ParticleSystem system)
        {
            if (system != null && !system.isPlaying)
            {
                system.Play();
            }
        }

        private static void Show(ParticleSystem system, ParticleSystem.Particle[] buffer, int count)
        {
            if (system != null)
            {
                system.SetParticles(buffer, count);
            }
        }
    }
}
