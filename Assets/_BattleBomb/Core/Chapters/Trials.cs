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

        public bool Holds(bool isElite, bool isHard) =>
            (isElite && WindupsHold != WindupsHold.Nobody) || (isHard && WindupsHold == WindupsHold.EveryoneOnHard);
    }
}
