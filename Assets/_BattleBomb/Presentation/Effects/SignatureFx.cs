using BattleBomb.Core.Combat;
using UnityEngine;

namespace BattleBomb.Presentation.Effects
{
    /// <summary>
    /// An element's signature cast drawn ahead of its caster: Fire's line, Earth's wall. Which element
    /// each draws is authored on its prefab, so another element's look is data.
    /// <see cref="Characters.CastTell"/> plays it, from replicated state only, so a guest draws it too.
    /// </summary>
    public abstract class SignatureFx : MonoBehaviour
    {
        public abstract bool Draws(ElementId element);

        /// <summary>Starts the cast at a caster's feet, reaching <paramref name="reach"/> units their way.</summary>
        public abstract void Play(Vector3 feet, float facing, float reach);
    }
}
