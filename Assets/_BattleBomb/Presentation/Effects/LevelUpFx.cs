using System.Linq;
using BattleBomb.Core.Feel;
using BattleBomb.Gameplay.Characters;
using BattleBomb.Gameplay.Items;
using BattleBomb.Gameplay.Session;
using BattleBomb.Gameplay.World;
using UnityEngine;

namespace BattleBomb.Presentation.Effects
{
    /// <summary>
    /// A knight's new level, heard and seen: a ring runs out over the ground, a few stars rise, and the level stands over their head. Every
    /// tenth is a little bigger. Levels that come together are one burst, with the last one's number. Each knight carries their own, so a
    /// partner's is seen too, on either PC.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CharacterActor), typeof(PlayerInventory))]
    public sealed class LevelUpFx : MonoBehaviour
    {
        private const float Seconds = 1.3f;
        private const float RingSeconds = 0.6f;
        private const float Grown = 1.35f;
        private const int Stars = 5;

        /// <summary>Over the button a prompt shows above a head.</summary>
        private const float HeadHeight = 3.1f;

        private const float Edge = 0.035f;

        private static readonly Color Gold = new Color(1f, 0.83f, 0.3f);
        private static readonly Color Pale = new Color(1f, 0.97f, 0.82f);
        private static readonly Color Ink = new Color(0.1f, 0.08f, 0.12f);
        private static readonly Vector3[] Places = { new Vector3(-Edge, 0f, 0.01f), new Vector3(Edge, 0f, 0.01f), new Vector3(0f, -Edge, 0.01f), new Vector3(0f, Edge, 0.01f), Vector3.zero };

        [SerializeField] private Font _font;
        [SerializeField] private Material _star;

        private CharacterActor _actor;
        private PlayerInventory _bag;
        private SpriteRenderer _ring;
        private ParticleSystem _stars;
        private TextMesh[] _words;
        private int _reached;
        private float _age = Seconds;
        private float _size;

        private void Awake()
        {
            _actor = GetComponent<CharacterActor>();
            _bag = GetComponent<PlayerInventory>();
        }

        private void OnEnable() => _bag.LeveledUp += OnLeveledUp;

        private void OnDisable() => _bag.LeveledUp -= OnLeveledUp;

        private void OnLeveledUp(int level) => _reached = level;

        private void LateUpdate()
        {
            if (_reached > 0)
            {
                Begin(_reached);
                _reached = 0;
            }

            if (_age >= Seconds)
            {
                return;
            }

            _age += Time.deltaTime;
            float spread = 1f - Mathf.Pow(1f - Mathf.Clamp01(_age / RingSeconds), 3f);
            _ring.transform.position = new Vector3(_actor.Position.x, 0.04f, _actor.Position.z);
            _ring.transform.localScale = Vector3.one * (_size * Mathf.Lerp(0.8f, 3f, spread));
            _ring.color = Faded(Pale, 1.6f * (1f - _age / RingSeconds));

            Transform words = _words[0].transform.parent;
            words.position = transform.position + Vector3.up * (HeadHeight + 0.4f * spread);
            words.rotation = Camera.main != null ? Camera.main.transform.rotation : Quaternion.identity;
            words.localScale = Vector3.one * (_size * Mathf.Min(1f, 0.4f + _age * 6f));
            for (int i = 0; i < _words.Length; i++)
            {
                _words[i].color = Faded(i == _words.Length - 1 ? Gold : Ink, (Seconds - _age) * 4f);
            }

            _ring.transform.parent.gameObject.SetActive(_age < Seconds);
        }

        private static Color Faded(Color color, float alpha) => new Color(color.r, color.g, color.b, Mathf.Clamp01(alpha));

        private void Begin(int level)
        {
            if (_ring == null)
            {
                Build();
            }

            // One on the heels of the last only changes the number.
            bool isNew = _age >= Seconds;
            _age = isNew ? 0f : Mathf.Min(_age, RingSeconds);
            _size = level % 10 == 0 ? Grown : 1f;
            foreach (TextMesh word in _words)
            {
                word.text = $"Level {level}";
            }

            _ring.transform.parent.gameObject.SetActive(true);
            if (isNew)
            {
                SoundBoard.PlayAt(SoundId.LevelUp, _actor.Position);
                _stars.transform.position = _actor.Position + Vector3.up * 0.3f;
                _stars.Emit(Mathf.RoundToInt(Stars * _size));
            }
        }

        private void Build()
        {
            Transform home = new GameObject("Level Up").transform;
            home.SetParent(transform, false);
            _ring = PlainShape.Disc("Ring", home, 0.76f, Pale);

            Transform words = new GameObject("Words").transform;
            words.SetParent(home, false);
            _words = Places.Select((place, i) =>
            {
                var word = new GameObject("Word").AddComponent<TextMesh>();
                word.transform.SetParent(words, false);
                word.transform.localPosition = place;
                word.font = _font;
                word.fontSize = 80;
                word.characterSize = 0.06f;
                word.anchor = TextAnchor.MiddleCenter;
                var ink = word.GetComponent<MeshRenderer>();
                ink.sharedMaterial = _font.material;
                ink.sortingOrder = i == Places.Length - 1 ? 2 : 1;
                return word;
            }).ToArray();

            _stars = new GameObject("Stars").AddComponent<ParticleSystem>();
            _stars.Stop();
            _stars.transform.SetParent(home, false);
            _stars.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);
            _stars.GetComponent<ParticleSystemRenderer>().sharedMaterial = _star;
            ParticleSystem.MainModule main = _stars.main;
            main.playOnAwake = main.loop = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 0.9f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2f, 3.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.2f, 0.32f);
            main.gravityModifier = 0.15f;
            ParticleSystem.ShapeModule shape = _stars.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 8f;
            shape.radius = 0.6f;
            ParticleSystem.SizeOverLifetimeModule shrink = _stars.sizeOverLifetime;
            shrink.enabled = true;
            shrink.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));
        }
    }
}
