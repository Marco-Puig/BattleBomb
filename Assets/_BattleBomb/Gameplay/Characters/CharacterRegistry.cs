using System.Collections.Generic;

namespace BattleBomb.Gameplay.Characters
{
    /// <summary>
    /// The scene's characters in ascending <see cref="Core.Players.PlayerId"/> order. Stepping
    /// walks this list, so the simulation's outcome never depends on scene load order (D10).
    /// </summary>
    public sealed class CharacterRegistry
    {
        private static readonly System.Comparison<CharacterActor> ByPlayerId =
            (a, b) => a.PlayerId.Value.CompareTo(b.PlayerId.Value);

        private readonly List<CharacterActor> _actors = new List<CharacterActor>();

        /// <summary>
        /// Sorted on every read because a source can register before or after its partner, and the
        /// order players are listed in must not depend on which — an order frozen at Register time
        /// could be stale.
        /// </summary>
        public IReadOnlyList<CharacterActor> Ordered
        {
            get
            {
                _actors.Sort(ByPlayerId);
                return _actors;
            }
        }

        /// <summary>This player's knight, or null when nobody by that id is in the world.</summary>
        public CharacterActor ById(int playerId)
        {
            for (int i = 0; i < _actors.Count; i++)
            {
                if (_actors[i].PlayerId.Value == playerId)
                {
                    return _actors[i];
                }
            }

            return null;
        }

        public void Register(CharacterActor actor)
        {
            if (actor == null || _actors.Contains(actor))
            {
                return;
            }

            _actors.Add(actor);
        }

        public void Unregister(CharacterActor actor) => _actors.Remove(actor);
    }
}
