using UnityEngine;

namespace BattleBomb.Gameplay.World
{
    /// <summary>
    /// What this machine's screen can see. Asked only whether a stage walked out of is still on
    /// screen, so its scene can stay drawn until it is not; nothing the simulation reads depends
    /// on the answer, so host and guest may each answer from their own camera.
    /// </summary>
    public interface IStageView
    {
        bool Shows(Bounds drawn);
    }
}
