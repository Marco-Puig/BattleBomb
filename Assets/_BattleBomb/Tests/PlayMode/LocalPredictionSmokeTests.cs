using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BattleBomb.Core.Combat;
using BattleBomb.Core.Movement;
using BattleBomb.Core.Net;
using BattleBomb.Core.Players;
using BattleBomb.Gameplay.Characters;
using BattleBomb.Gameplay.Combat;
using BattleBomb.Gameplay.Session;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace BattleBomb.Tests.PlayMode
{
    /// <summary>
    /// A guest's own knight (D62). A prediction steps a knight exactly as the host does; and on a real guest machine, whose
    /// host answers <see cref="RoundTrip"/> steps late, they move at once, are never corrected by a host that agrees, and slide to
    /// one that does not.
    /// </summary>
    public sealed class LocalPredictionSmokeTests : SmokeFixture
    {
        /// <summary>About Bad lag: 200 ms there and back.</summary>
        private const int RoundTrip = 12;

        private int _roundTrip = RoundTrip;
        private int _rescueFrom = int.MaxValue;

        private readonly Dictionary<int, PlayerSnapshot> _stood = new Dictionary<int, PlayerSnapshot>();
        private ScriptedCommandSource _hands;
        private int _hostMovesThemAt;
        private int _movedAt;
        private bool _isSilent;
        private PlayerSnapshot? _hostHoldsThemAt;

        /// <summary>Runs, a jump, swings, a lunge at a dummy, a cast and a throw, as the host steps them: from any step the host might
        /// answer for, the steps after it played again as a prediction end where the host's did.</summary>
        [UnityTest]
        public IEnumerator Played_again_the_same_steps_end_in_the_same_state()
        {
            yield return OpenFrontDoor("prediction-replay");
            yield return LaunchTheHost(1);
            var commands = new Dictionary<int, PlayerCommand>();
            _stood.Clear();
            TrainingDummy dummy = InStage<TrainingDummy>();
            System.Reflection.FieldInfo dummyAt = typeof(TrainingDummy).GetField("_state", Hidden);
            var dummyStood = new Dictionary<int, object>();
            void Log(int frame)
            {
                dummyStood[frame] = dummyAt.GetValue(dummy);
                commands[frame] = _driver.CommandFor(0);
                _stood[frame] = Capture(_host);
            }

            _driver.Stepped += Log;
            int from = _driver.Frame + 2;
            yield return Hold(Vector2.right, CommandButtons.None, 20);
            yield return Hold(new Vector2(0.7f, 0.7f), CommandButtons.Jump, 50);
            yield return Hold(Vector2.left, CommandButtons.Light, 4);
            yield return Hold(Vector2.left, CommandButtons.None, 12);
            yield return Hold(Vector2.zero, CommandButtons.Light, 5);
            yield return Hold(Vector2.zero, CommandButtons.Jump, 3);
            yield return Hold(Vector2.zero, CommandButtons.None, 42);
            typeof(TrainingDummy).GetField("_hasHome", Hidden).SetValue(dummy, false);
            dummyAt.SetValue(dummy, MotorState.AtRest(_host.Position + Vector3.left * 2f));
            yield return Hold(Vector2.zero, CommandButtons.None, 3);
            int beside = _driver.Frame;
            yield return Hold(Vector2.zero, CommandButtons.Light, 40);
            yield return Hold(Vector2.zero, CommandButtons.Heavy, 3);
            yield return Hold(Vector2.right, CommandButtons.None, 60);
            yield return Hold(Vector2.zero, CommandButtons.Magic, 5);
            yield return Hold(Vector2.zero, CommandButtons.None, 60);
            typeof(CharacterActor).GetMethod("Throw", Hidden).Invoke(_host, new object[] { _host.Position + Vector3.left * 3f, 30, _driver.StepDuration });
            yield return Hold(Vector2.right, CommandButtons.None, 60);
            _driver.Stepped -= Log;
            int to = _stood.Keys.Max();

            Assert.That(_stood[beside + 1].Carried.LungeSteps, Is.GreaterThan(0), "They never lunged.");
            Assert.That(_stood.Values.Any(body => body.Combat.IsCasting) && _stood.Values.Any(body => !body.Motor.IsGrounded), Is.True, "Too little happened to prove anything.");
            for (int answered = from; answered + RoundTrip <= to; answered++)
            {
                typeof(CharacterActor).GetMethod("ApplyReplica", Hidden).Invoke(_host, new object[] { _stood[answered] });
                for (int frame = answered + 1; frame <= answered + RoundTrip; frame++)
                {
                    dummyAt.SetValue(dummy, dummyStood[frame - 1]);
                    typeof(CharacterActor).GetMethod("Step", Hidden).Invoke(_host, new object[] { frame, commands[frame], _driver.Bounds, _driver.StepDuration, -1, false, false, true, false, false });
                }

                PlayerSnapshot again = Capture(_host);
                PlayerSnapshot host = _stood[answered + RoundTrip];
                if (WasTouched(answered, answered + RoundTrip))
                {
                    continue;
                }

                Assert.That((again.Motor, again.Combat, again.Mana, again.Carried), Is.EqualTo((host.Motor, host.Combat, host.Mana, host.Carried)),
                    $"Played again from {answered - from} steps in, they end at {again.Motor.Position} and not {host.Motor.Position}.");
            }
        }

        /// <summary>A Jump pressed at any step of a Light, a Heavy or a charge gets them off the ground, though never before the blow has
        /// had its moment, and nothing cuts a cast or a slam short (D26).</summary>
        [UnityTest]
        public IEnumerator A_jump_pressed_in_a_swing_always_answers()
        {
            yield return OpenFrontDoor("prediction-jump");
            yield return LaunchTheHost(1);
            yield return Steps(30);
            PlayerSnapshot rest = Capture(_host);
            CombatKit kit = CombatKit.Default;

            (int Left, AttackPhase During) Press(CommandButtons verb, int verbSteps, int jumpAt, bool fromTheAir = false)
            {
                typeof(CharacterActor).GetMethod("ApplyReplica", Hidden).Invoke(_host, new object[] { fromTheAir ? rest.WithMotor(rest.Motor.Knocked(Vector3.up, MovementTuning.Default, 0)) : rest });
                CommandButtons before = CommandButtons.None;
                AttackPhase during = AttackPhase.Ready;
                bool hasLanded = !fromTheAir;
                for (int step = 0; step < jumpAt + 60; step++)
                {
                    CommandButtons held = (step < verbSteps ? verb : CommandButtons.None) | (step >= jumpAt && step < jumpAt + 3 ? CommandButtons.Jump : CommandButtons.None);
                    PlayerCommand command = PlayerCommand.FromState(step, Vector2.zero, held, before);
                    before = held;
                    typeof(CharacterActor).GetMethod("Step", Hidden).Invoke(_host, new object[] { step, command, _driver.Bounds, _driver.StepDuration, -1, false, false, true, false, false });
                    PlayerSnapshot now = Capture(_host);
                    if (hasLanded && !now.Motor.IsGrounded)
                    {
                        return (step, during);
                    }

                    hasLanded |= now.Motor.IsGrounded;
                    during = now.Combat.Phase;
                }

                return (-1, during);
            }

            AttackTuning light = kit.StepAt(0).OnLight;
            for (int at = 0; at < light.TotalSteps; at++)
            {
                (int left, AttackPhase during) = Press(CommandButtons.Light, 2, at);
                Assert.That(left, Is.InRange(at, Mathf.Max(at, light.StartupSteps + light.ActiveSteps + 1)), $"A Jump {at} steps into a Light.");
                Assert.That(during, Is.Not.EqualTo(AttackPhase.Startup), "It cut the blow off.");
            }

            for (int at = 0; at < kit.Heavy.TotalSteps; at++)
            {
                Assert.That(Press(CommandButtons.Heavy, 2, at).Left, Is.InRange(at, Mathf.Max(at, kit.Heavy.StartupSteps + kit.Heavy.ActiveSteps + 4)), $"A Jump {at} steps into a Heavy.");
            }

            Assert.That(Press(CommandButtons.Heavy, 40, 20).Left, Is.EqualTo(20), "A charge held them down.");
            Assert.That(Press(CommandButtons.Heavy, 2, 14, fromTheAir: true).Left, Is.GreaterThanOrEqualTo(kit.AerialHeavy.TotalSteps), "A Jump cut the slam's recovery short.");
            var magic = (MagicKit)typeof(CharacterActor).GetField("_activeMagic", Hidden).GetValue(_host);
            int cast = magic.For(MagicKit.Choose(Vector2.zero, true)).Attack.TotalSteps;
            Assert.That(Press(CommandButtons.Magic, 2, cast - 6).Left, Is.GreaterThanOrEqualTo(cast), "A Jump cut a cast short.");
        }

        /// <summary>The host freezes them as their blow lands, and says so a round trip later: they step back into the swing and are not
        /// seen to strike twice.</summary>
        [UnityTest]
        public IEnumerator A_blow_that_lands_is_drawn_once()
        {
            yield return JoinAHostThatAnswers();
            int strikes = 0;
            int struckAt = 0;
            AttackPhase last = AttackPhase.Ready;
            void Watch(int frame)
            {
                strikes += _guestBody.CombatPhase == AttackPhase.Active && last != AttackPhase.Active ? 1 : 0;
                struckAt = struckAt == 0 && strikes == 1 ? frame : struckAt;
                last = _guestBody.CombatPhase;
            }

            _driver.Stepped += Watch;
            _hands.Set(Vector2.zero, CommandButtons.Light);
            yield return UntilFrames(() => strikes == 1 && _guestBody.CombatPhase == AttackPhase.Recovery, "they never swung");
            PlayerSnapshot struck = _stood[struckAt];
            _hostHoldsThemAt = new PlayerSnapshot(struck.PlayerId, struck.Motor, struck.Combat.WithHitstop(RoundTrip + 2), struck.Condition,
                struck.Revive, struck.Mana, struck.LeapAvailable, struck.Statuses, -1, 0, 0, 0, struck.Carried);
            yield return UntilFrames(() => ((CombatState)typeof(CharacterActor).GetField("_combat", Hidden).GetValue(_guestBody)).Phase == AttackPhase.Active,
                "the host's word never took them back into the swing");
            _hostHoldsThemAt = null;
            yield return Steps(40);
            _driver.Stepped -= Watch;
            Assert.That(strikes, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator They_move_at_once_and_a_host_that_agrees_corrects_nothing()
        {
            yield return JoinAHostThatAnswers();
            float stood = _guestBody.Position.x;
            _hands.Set(Vector2.right, CommandButtons.None);
            yield return Steps(3);
            Assert.That(_guestBody.Position.x, Is.GreaterThan(stood), "They waited for the host.");
            Assert.That(_guestBody.CombatPhase, Is.EqualTo(AttackPhase.Ready));

            yield return Hold(Vector2.right, CommandButtons.Jump, 40);
            yield return Hold(Vector2.left, CommandButtons.Light, 3);
            Assert.That(_guestBody.CombatPhase, Is.Not.EqualTo(AttackPhase.Ready), "Their swing waited for the host.");
            yield return Hold(Vector2.zero, CommandButtons.None, 60);
            yield return Hold(Vector2.zero, CommandButtons.Magic, 3);
            yield return Hold(Vector2.zero, CommandButtons.None, 60);

            // Into their partner, who stands still: the crowding that keeps bodies apart is part of moving.
            Vector3 partner = _driver.Characters.Ordered.First(actor => actor != _guestBody).Position;
            _hands.Set(Vector2.left, CommandButtons.None);
            yield return UntilFrames(() => _guestBody.Position.x < partner.x + 0.2f, "they never reached their partner");
            _hands.Release();
            yield return Steps(60);
            Assert.That(Vector3.Distance(partner, _guestBody.Position), Is.GreaterThan(0.4f), "They stand in their partner.");
            Assert.That((_replica.IsPredicting, _replica.Corrections, _guestBody.CorrectionOffset.magnitude < 0.001f), Is.EqualTo((true, 0, true)),
                $"A host that agrees moved them, by {_replica.LastCorrection}.");
        }

        [UnityTest]
        public IEnumerator A_host_that_disagrees_wins_and_they_slide_to_it()
        {
            yield return JoinAHostThatAnswers();
            var drawn = new List<Vector3>();
            void Watch(int frame) => drawn.Add(_guestBody.Position + _guestBody.CorrectionOffset);
            _driver.Stepped += Watch;
            _hostMovesThemAt = _driver.Frame;
            yield return Hold(Vector2.right, CommandButtons.None, 60);
            _driver.Stepped -= Watch;

            Assert.That(_replica.Corrections, Is.EqualTo(1));
            Assert.That(_replica.LastCorrection, Is.EqualTo(1f).Within(0.05f));
            Assert.That(_guestBody.CorrectionOffset.magnitude, Is.LessThan(0.01f), "They never got there.");
            for (int i = 1; i < drawn.Count; i++)
            {
                Assert.That(Vector3.Distance(drawn[i - 1], drawn[i]), Is.LessThan(0.4f), $"They were drawn jumping at step {i}.");
            }
        }

        /// <summary>Whatever the lag, a guest who presses when their heart is drawn at its biggest is on the host's beat, whether their
        /// knight is predicted or the picture's.</summary>
        [UnityTest]
        public IEnumerator A_press_at_the_biggest_heart_is_on_the_hosts_beat([Values(2, 7, 13)] int lag, [Values] bool isPredicted)
        {
            yield return JoinAHostThatAnswers();
            _roundTrip = lag;
            GameSession.Find().Net.PredictsOwnKnight = isPredicted;
            yield return Steps(60);
            _rescueFrom = _driver.Frame;
            yield return Steps(60);
            for (int beat = 0; beat < 3; beat++)
            {
                yield return UntilFrames(() => _guestBody.ReviveBeat < 0.3f, "the heart never got small");
                yield return UntilFrames(() => _guestBody.ReviveBeat > 0.95f, "the heart never got big");
                Assert.That(ReviveChannel.PressAccuracy(_driver.Frame + 1 - _rescueFrom, _guestBody.Definition.ReviveBeatSteps), Is.GreaterThan(0.85f),
                    $"At {lag} steps of lag the heart is drawn off the beat.");
            }
        }

        /// <summary>A host that falls silent: they stop where they are, and are not pulled back; the switch gives them to the picture.</summary>
        [UnityTest]
        public IEnumerator They_wait_for_a_silent_host_and_the_switch_gives_them_to_the_picture()
        {
            yield return JoinAHostThatAnswers();
            _isSilent = true;
            yield return Hold(Vector2.right, CommandButtons.None, NetProtocol.PredictionMaxAheadSteps + 5);
            Vector3 stopped = _guestBody.Position;
            yield return Steps(20);
            Assert.That((_guestBody.Position, _guestBody.PreviousPosition), Is.EqualTo((stopped, stopped)), "They ran on, or were pulled back.");

            _isSilent = false;
            _hostHoldsThemAt = _stood[_driver.Frame - 1];
            GameSession.Find().Net.PredictsOwnKnight = false;
            _hands.Release();
            yield return Steps(60);
            float stood = _guestBody.Position.x;
            _hands.Set(Vector2.right, CommandButtons.None);
            yield return Steps(5);
            Assert.That((_replica.IsPredicting, _guestBody.Position.x), Is.EqualTo((false, stood)), "Switched off, they still moved at once.");
        }

        /// <summary>Between these two steps the host did something no prediction does: moved, stopped or threw them.</summary>
        private bool WasTouched(int answered, int to)
        {
            for (int frame = answered + 1; frame <= to; frame++)
            {
                PlayerSnapshot before = _stood[frame - 1];
                PlayerSnapshot after = _stood[frame];
                if (after.Carried.ThrownSteps > before.Carried.ThrownSteps || after.Combat.HitstopSteps > before.Combat.HitstopSteps
                    || NetProtocol.IsTeleport(before.Motor.Position, after.Motor.Position))
                {
                    return true;
                }
            }

            return false;
        }

        private IEnumerator JoinAHostThatAnswers()
        {
            _stood.Clear();
            _roundTrip = RoundTrip;
            _rescueFrom = int.MaxValue;
            _hostMovesThemAt = int.MaxValue;
            _movedAt = int.MaxValue;
            _isSilent = false;
            _hostHoldsThemAt = null;
            yield return OpenFrontDoor("prediction");
            yield return JoinRecording(Recording(new (int, byte[])[0]));
            _guestBody = _driver.Characters.Ordered.First(actor => actor.PlayerId.Value == 1);
            DisableDevices();
            _hands = Drive(_guestBody);
            _driver.Stepped += frame =>
            {
                _stood[frame] = Capture(_guestBody);
                _movedAt = _replica.Corrections > 0 ? Mathf.Min(_movedAt, frame) : _movedAt;
            };
            _playback.Answer = Answered;
            GameSession.Find().Net.PredictsOwnKnight = true;
            yield return UntilFrames(() => _replica.IsPredicting, "the guest never predicted its own knight");
            yield return Steps(2);
        }

        /// <summary>The recorded snapshot, but with the guest's knight where the guest itself had them a round trip ago, and from one
        /// step on, a unit to the right of that until the guest has taken it.</summary>
        private byte[] Answered(byte[] payload)
        {
            var reader = new NetReader(payload);
            int answers = _driver.Frame - _roundTrip;
            if ((NetMessageKind)reader.ReadByte() != NetMessageKind.Snapshot || !_stood.TryGetValue(answers, out PlayerSnapshot stood))
            {
                return payload;
            }

            if (_isSilent)
            {
                return Message(writer => HandshakeCodec.WriteBare(writer, NetMessageKind.KeepAlive));
            }

            if (answers > _hostMovesThemAt && answers < _movedAt)
            {
                stood = stood.WithMotor(stood.Motor.Nudged(Vector3.right, _driver.Bounds));
            }

            if (answers > _rescueFrom)
            {
                stood = new PlayerSnapshot(stood.PlayerId, stood.Motor, stood.Combat, stood.Condition,
                    new ReviveChannel(0, 1f, answers - _rescueFrom, 0, 0f, 0), stood.Mana, stood.LeapAvailable, stood.Statuses, -1, 0, 0, 0, stood.Carried);
            }

            var world = new WorldSnapshot();
            SnapshotCodec.Read(reader, world);
            world.AckGuestFrame = answers;
            world.Players[1] = _hostHoldsThemAt ?? stood;
            return Message(writer => SnapshotCodec.Write(writer, world));
        }

        private static PlayerSnapshot Capture(CharacterActor body) =>
            (PlayerSnapshot)typeof(CharacterActor).GetMethod("CaptureReplica", Hidden).Invoke(body, new object[] { -1, 0, 0 });

        private IEnumerator Hold(Vector2 move, CommandButtons held, int steps)
        {
            (_hands != null ? _hands : _hostInput).Set(move, held);
            yield return Steps(steps);
        }
    }
}
