using System.Linq;
using BattleBomb.Core.Chapters;
using BattleBomb.Core.Combat;
using BattleBomb.Core.Items;
using BattleBomb.Core.Movement;
using BattleBomb.Core.Players;
using BattleBomb.Core.Spatial;
using BattleBomb.Gameplay.Characters;
using BattleBomb.Gameplay.Loot;
using BattleBomb.Gameplay.Players;
using BattleBomb.Gameplay.Simulation;
using UnityEngine;

namespace BattleBomb.Editor.Dev
{
    /// <summary>
    /// A player for the camera: walks right, fights what is nearest, helps a partner up and takes what drops. It only presses buttons.
    /// </summary>
    internal sealed class ClipBot : IPlayerCommandSource, IInputDeviceReport
    {
        private readonly SimulationDriver _driver;
        private readonly CharacterActor _me;
        private readonly Habit _habit;
        private CommandButtons _held;
        private float _height;

        /// <summary>What Player 2 does for a clip: fights, throws the friend up with every spell, or casts from afar.</summary>
        internal enum Habit
        {
            Fights,
            Throws,
            Casts,
        }

        internal ClipBot(SimulationDriver driver, CharacterActor me, Habit habit)
        {
            _habit = habit;
            _driver = driver;
            _me = me;
            PlayerId = me.PlayerId;
            driver.Players.Unregister(PlayerId);
            driver.Players.Register(this);
        }

        public PlayerId PlayerId { get; }

        public InputFamily Family => InputFamily.Gamepad;

        public int LastDeviceId => SeatAssignment.NoDevice;

        public PlayerCommand Sample(int frame)
        {
            (Vector2 move, CommandButtons buttons) = Think(frame);
            PlayerCommand command = PlayerCommand.FromState(frame, move, buttons, _held);
            _held = buttons;
            return command;
        }

        private (Vector2, CommandButtons) Think(int frame)
        {
            Vector3 at = _me.Position;
            if (_me.Condition.IsDown || _driver.TryGetOpenScreen(PlayerId.Value, out _))
            {
                return (Vector2.zero, Tap(frame, 20, CommandButtons.Back));
            }

            if (_me.Condition.IsSwallowed)
            {
                return (Vector2.zero, Tap(frame, 12, CommandButtons.Light));
            }

            CharacterActor down = _driver.Characters.Ordered.FirstOrDefault(each => each != _me && each.Condition.IsDown);
            if (down != null)
            {
                return GoAndPress(down.Position - at, 1f, Tap(frame, 45, CommandButtons.Light));
            }

            float height = at.y - _driver.Bounds.GroundY;
            bool isFalling = height > 0.5f && height < _height;
            _height = height;
            if (height > 0.1f)
            {
                return (Vector2.zero, isFalling ? CommandButtons.Heavy : CommandButtons.None);
            }

            EnemyActor[] foes = _driver.Targets.Ordered.OfType<EnemyActor>().Where(each => !each.IsDepleted).ToArray();
            ArenaBounds bounds = _driver.Bounds;
            DropPickup drop = _driver.Pickups.Where(each => each != null && each.Position.x > bounds.MinX && each.Position.x < bounds.MaxX)
                .OrderBy(each => (each.Position - at).sqrMagnitude).FirstOrDefault();
            if (drop != null && (drop.Position - at).magnitude < (foes.Length > 0 ? 1.2f : 10f))
            {
                return GoAndPress(drop.Position - at, 0.5f, Tap(frame, 24, CommandButtons.Light));
            }

            if (foes.Length == 0)
            {
                return (new Vector2(1f, Mathf.Clamp((bounds.Center.z + 0.8f - PlayerId.Value * 1.6f - at.z) * 0.5f, -0.5f, 0.5f)), CommandButtons.None);
            }

            CharacterActor friend = _driver.Characters.Ordered.FirstOrDefault(each => each != _me);
            if (_habit == Habit.Throws && friend != null && _me.CanCast(MagicCastKind.Splash))
            {
                Vector3 behind = friend.Position - at - new Vector3(1.2f, 0f, 0f);
                behind.y = 0f;
                return behind.magnitude > 0.4f ? (Toward(behind), CommandButtons.None)
                    : (new Vector2(_me.Facing == Facing.Right ? 0f : 0.5f, 0f), friend.Position.y - at.y > 0.1f ? CommandButtons.None : Tap(frame, 14, CommandButtons.Magic));
            }

            return Fight(foes.OrderBy(each => (each.Position - at).sqrMagnitude).ElementAt(Mathf.Min(PlayerId.Value, foes.Length - 1)), at, frame, bounds);
        }

        private (Vector2, CommandButtons) Fight(EnemyActor foe, Vector3 at, int frame, ArenaBounds bounds)
        {
            Vector3 way = foe.Position - at;
            bool shoots = _me.WeaponClass == WeaponClass.Bow;
            bool casts = _habit == Habit.Casts && _me.CanCast(MagicCastKind.Splash);
            float reach = casts ? 6f : shoots ? 4f : 0.75f + 0.45f * foe.Spec.BodyRadius;
            if (Mathf.Abs(way.x) > reach || Mathf.Abs(way.z) > 0.35f)
            {
                way.x = Mathf.Abs(way.x) < 0.3f ? (at.x > bounds.Center.x ? -0.5f : 0.5f) : way.x - Mathf.Sign(way.x) * reach * 0.8f;
                return (Toward(way), CommandButtons.None);
            }

            bool faces = _me.Facing == (way.x > 0f ? Facing.Right : Facing.Left);
            int beat = (frame + PlayerId.Value * 90) % 420;
            CommandButtons attack = casts || beat < 60 && _me.CanCast(MagicCastKind.Splash) ? CommandButtons.Magic
                : _me.LightInChain >= 2 && !shoots ? CommandButtons.Heavy : CommandButtons.Light;
            return (new Vector2(faces ? 0f : Mathf.Sign(way.x) * 0.5f, 0f), Tap(frame, 14, attack));
        }

        private static (Vector2, CommandButtons) GoAndPress(Vector3 way, float near, CommandButtons press)
        {
            way.y = 0f;
            return way.magnitude > near ? (Toward(way), CommandButtons.None) : (Vector2.zero, press);
        }

        private static CommandButtons Tap(int frame, int every, CommandButtons button) => frame % every < every * 0.45f ? button : CommandButtons.None;

        private static Vector2 Toward(Vector3 way) => new Vector2(Mathf.Clamp(way.x * 3f, -1f, 1f), Mathf.Clamp(way.z * 3f, -1f, 1f));
    }
}
