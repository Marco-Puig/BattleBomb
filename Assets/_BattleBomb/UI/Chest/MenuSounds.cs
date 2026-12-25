using BattleBomb.Core.Feel;
using BattleBomb.Core.Items;
using BattleBomb.Core.Players;
using BattleBomb.Gameplay.Session;
using UnityEngine;

namespace BattleBomb.UI.Chest
{
    /// <summary>What a menu sounds like: the same everywhere.</summary>
    internal static class MenuSounds
    {
        /// <summary>One step of a menu's buttons and stick.</summary>
        internal static void Hear(in MenuPress press, Vector2Int step)
        {
            if (press.Confirm)
            {
                SoundBoard.Play(SoundId.MenuConfirm);
            }

            HearMoves(press, step);
        }

        /// <summary>The same without the confirm, for a screen whose actions sound for themselves.</summary>
        internal static void HearMoves(in MenuPress press, Vector2Int step)
        {
            if (press.Back)
            {
                SoundBoard.Play(SoundId.MenuBack);
            }
            else if (press.Tab != 0)
            {
                SoundBoard.Play(SoundId.MenuTab);
            }
            else if (step != Vector2Int.zero)
            {
                SoundBoard.Play(SoundId.MenuMove);
            }
        }

        /// <summary>What came of an action on the bag.</summary>
        internal static void Answer(in PlayerRequest request, in RequestOutcome outcome) =>
            SoundBoard.Play(outcome.Ok ? SoundOf(request.Kind, outcome) : SoundId.MenuError);

        private static SoundId SoundOf(PlayerRequestKind kind, in RequestOutcome outcome)
        {
            switch (kind)
            {
                case PlayerRequestKind.Equip:
                case PlayerRequestKind.TakeKept:
                    return SoundId.Equip;
                case PlayerRequestKind.Unequip:
                    return SoundId.Unequip;
                case PlayerRequestKind.Sell:
                    return SoundId.Sell;
                case PlayerRequestKind.SellJunk:
                    return SoundId.SellJunk;
                case PlayerRequestKind.Lock:
                case PlayerRequestKind.LockWorn:
                    return SoundId.Lock;
                case PlayerRequestKind.Upgrade:
                case PlayerRequestKind.UpgradeWorn:
                    return SoundId.Upgrade;
                case PlayerRequestKind.Combine:
                    return outcome.A != 0 ? SoundId.CombinePromote : SoundId.Combine;
                case PlayerRequestKind.CombineAll:
                    return outcome.B > 0 ? SoundId.CombinePromote : SoundId.Combine;
                case PlayerRequestKind.Allocate:
                    return SoundId.StatPoint;
                case PlayerRequestKind.Prestige:
                    return SoundId.LevelUp;
                case PlayerRequestKind.Buy:
                    return SoundId.Buy;
                default:
                    return SoundId.MenuConfirm;
            }
        }
    }
}
