using System.Collections;
using BattleBomb.Core.Combat;
using BattleBomb.Gameplay.Data;
using UnityEngine;

namespace BattleBomb.Presentation.Effects
{
    /// <summary>
    /// An element's signature cast drawn ahead of its caster: Fire's line, Earth's wall, Air's gust. Which element
    /// each draws is authored on its prefab, so another element's look is data.
    /// <see cref="Characters.CastTell"/> plays it, from replicated state only, so a guest draws it too.
    /// </summary>
    public abstract class SignatureFx : MonoBehaviour
    {
        [Tooltip("The element whose signature this draws.")]
        [SerializeField] private ElementDefinition _element;

        [Tooltip("What bursts from the hand as the cast leaves it.")]
        [SerializeField] private ParticleSystem _burst;

        [Tooltip("Where the hand is against the caster's feet, facing right.")]
        [SerializeField] private Vector3 _hand = new Vector3(0.35f, 0.9f, -0.3f);

        [Tooltip("How far toward the camera the cast is drawn, so it reads over the cards it hits.")]
        [SerializeField] private float _forward = 0.3f;

        public bool Draws(ElementId element) => _element != null && _element.Id == element;

        /// <summary>Starts the cast at a caster's feet, reaching <paramref name="reach"/> units their way.</summary>
        public abstract void Play(Vector3 feet, float facing, float reach);

        /// <summary>Bursts from the caster's hand, their way.</summary>
        protected void Burst(Vector3 feet, float facing) =>
            _burst.Emit(new ParticleSystem.EmitParams
            {
                position = feet + new Vector3(facing * _hand.x, _hand.y, _hand.z),
                velocity = new Vector3(facing * 0.8f, 0f, 0f),
                applyShapeToPosition = false,
            }, 1);

        /// <summary>The point <paramref name="along"/> the caster's way and <paramref name="up"/>, drawn toward the camera.</summary>
        protected Vector3 Ahead(Vector3 feet, float facing, float along, float up, float across) =>
            feet + new Vector3(facing * along, up, across - _forward);

        /// <summary>Emits one piece <paramref name="delay"/> seconds from now.</summary>
        protected void Later(ParticleSystem system, ParticleSystem.EmitParams emit, float delay) =>
            StartCoroutine(Emit(system, emit, delay));

        private static IEnumerator Emit(ParticleSystem system, ParticleSystem.EmitParams emit, float delay)
        {
            yield return new WaitForSeconds(delay);
            system.Emit(emit, 1);
        }
    }
}
