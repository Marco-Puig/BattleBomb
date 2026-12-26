using System;
using UnityEngine;

namespace BattleBomb.Core.Chapters
{
    /// <summary>Whose wind-up a Light no longer stops once it has begun.</summary>
    public enum WindupsHold
    {
        Nobody = 0,
        Elites = 1,

        /// <summary>Elites on Normal, everyone from Hard on.</summary>
        EveryoneOnHard = 2,
    }

    /// <summary>
    /// Rules on trial, which a chapter holds. Each is off until Michael chooses it. One that is chosen becomes the rule and one that is turned
    /// down goes, and either way its field leaves this list.
    /// </summary>
    [Serializable]
    public struct Trials
    {
        [Tooltip("A wave is thrown in from beyond the arena's edge. Nothing hits a body, and it hits nothing, until it has landed.")]
        public bool FallsIn;

        [Tooltip("Once per chest, a knight who is down and alone can beat their own heart back up.")]
        public bool SecondWind;

        [Tooltip("A finisher or a killing blow throws a small or medium body, and it bowls into the first one it meets.")]
        public bool BodiesBowl;

        [Tooltip("Whose wind-up a Light no longer stops once it has begun. Everything stronger still does, and their warnings are never short.")]
        public WindupsHold WindupsHold;

        [Tooltip("What each Mana point adds to the damage of spells and to the mana that comes back, as a share: 0.01 is a hundredth. 0 is off.")]
        public float MagicPerMana;

        [Tooltip("Each enemy a weapon hits gives 2 mana, and each it beats 3 more.")]
        public bool FightingFeedsMagic;

        [Tooltip("A blow that throws up throws a friend 1.4 times as fast as an enemy, high enough for a big slam.")]
        public bool ThrowsFriendsHigh;

        [Tooltip("A spell that flies goes on through everybody in its lane, and hits each once.")]
        public bool BoltsPierce;

        public bool Holds(bool isElite, bool isHard) =>
            (isElite && WindupsHold != WindupsHold.Nobody) || (isHard && WindupsHold == WindupsHold.EveryoneOnHard);
    }
}
