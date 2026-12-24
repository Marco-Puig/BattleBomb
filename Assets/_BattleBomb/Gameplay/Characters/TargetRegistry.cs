using System.Collections.Generic;

namespace BattleBomb.Gameplay.Characters
{
    /// <summary>
    /// The scene's hittable targets — dummies and enemies alike — ordered by body name so hit
    /// resolution walks them in an order independent of scene load or spawn order (D10). One that comes or goes while
    /// somebody walks the list changes the next list, never the one in their hands.
    /// </summary>
    public sealed class TargetRegistry
    {
        private static readonly System.Comparison<SimTarget> ByName =
            (a, b) => string.CompareOrdinal(a.name, b.name);

        private List<SimTarget> _targets = new List<SimTarget>();

        public IReadOnlyList<SimTarget> Ordered
        {
            get
            {
                _targets.Sort(ByName);
                return _targets;
            }
        }

        public void Register(SimTarget target)
        {
            if (target == null || _targets.Contains(target))
            {
                return;
            }

            _targets = new List<SimTarget>(_targets) { target };
        }

        public void Unregister(SimTarget target)
        {
            _targets = new List<SimTarget>(_targets);
            _targets.Remove(target);
        }
    }
}
