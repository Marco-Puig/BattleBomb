using UnityEngine;

namespace BattleBomb.Gameplay.World.Markers
{
    /// <summary>A place in a stage scene where somebody stands or sits, and who: the runner places them with the stage's props.
    /// With nobody, a spot that a beat's cue calls by its object's name.</summary>
    [DisallowMultipleComponent]
    public sealed class NpcMarker : MonoBehaviour
    {
        [SerializeField] private GameObject _npc;

        public GameObject Npc => _npc;
    }
}
