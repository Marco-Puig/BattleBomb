using UnityEngine;

namespace BattleBomb.Gameplay.World.Markers
{
    /// <summary>A place in a stage scene where somebody sits, and who: the runner places them with the stage's props.</summary>
    [DisallowMultipleComponent]
    public sealed class SeatMarker : MonoBehaviour
    {
        [SerializeField] private GameObject _sitter;

        public GameObject Sitter => _sitter;
    }
}
