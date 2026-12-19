using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BattleBomb.Core.Combat;
using BattleBomb.Core.Movement;
using BattleBomb.Core.Net;
using BattleBomb.Core.Stats;
using BattleBomb.Gameplay.Characters;
using BattleBomb.Gameplay.Net;
using BattleBomb.Gameplay.Simulation;
using BattleBomb.Gameplay.World;
using BattleBomb.Gameplay.World.Markers;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace BattleBomb.Tests.PlayMode
{
    /// <summary>
    /// A real guest machine fed a hand-built host that streams stages: the launch stage, the next
    /// one behind the airlock, and the hand-over — with a dummy in the launch stage named by its stage and
    /// prop index. The second half of the recording is written once the guest has the launch stage, so it
    /// names the dummy and the exit line the guest actually has.
    /// </summary>
    public sealed class GuestStageSmokeTests : SmokeFixture
    {
        private const int SecondPart = Start + 60;
        private const int HitAt = Start + 100;
        private const int DecoyHitAt = Start + 110;
        private const int HandOverAt = Start + 160;
        private const int DummiesUntil = HandOverAt - 12;
        private const int End = Start + 240;
        private const float Tolerance = 0.05f;

        private List<(int Frame, byte[] Payload)> _recording;
        private TrainingDummy _dummy;
        private Vector3 _dummyAt;

        [UnitySetUp]
        public IEnumerator JoinAHostThatStreamsStages()
        {
            yield return OpenFrontDoor("guest-stage");

            _recording = FirstPart();
            yield return JoinRecording(_recording);
            yield return UntilFrames(() => _runner.IsStageLoaded, "The guest never streamed the launch stage it was sent");
            _dummy = Object.FindObjectsByType<TrainingDummy>().Where(dummy => dummy.gameObject.scene == _runner.StageScene && dummy.PropIndex >= 0)
                .OrderBy(dummy => dummy.PropIndex).First();
            _dummyAt = _dummy.transform.position;
            StageExitMarker exit = Object.FindObjectsByType<StageExitMarker>(FindObjectsInactive.Include).First(each => each.gameObject.scene == _runner.StageScene);
            Assume.That(_replica.NewestHostFrame, Is.LessThan(SecondPart),
                "Set-up ran late: the recording's second half would arrive in one burst and prove less than it should.");
            AddSecondPart(_dummy.PropIndex, exit.X);
        }

        [UnityTest]
        public IEnumerator The_guest_hands_over_when_its_picture_does_and_names_a_dummy_by_its_stage_and_prop()
        {
            float firstRenderOnStageOne = -1f;
            var raised = new List<HitEvent>();
            float worst = 0f;
            int compared = 0;
            _driver.HitLanded += raised.Add;
            _driver.Stepped += frame =>
            {
                float render = _replica.RenderFrame;
                if (firstRenderOnStageOne < 0f && _runner.StageIndex == 1)
                {
                    firstRenderOnStageOne = render;
                }

                if (render >= SecondPart + 2 && render <= DummiesUntil - 2)
                {
                    worst = Mathf.Max(worst, Mathf.Abs(_dummy.Position.x - DummyX(render)));
                    compared++;
                }
            };
            yield return PlayToTheEnd(_playback, _replica, End);

            Assert.That(compared, Is.GreaterThan(20), "The guest drew almost nothing of the dummy to compare.");
            Assert.That(worst, Is.LessThan(Tolerance),
                $"The guest's dummy was drawn {worst:F2} from where the host's snapshots put it — or another stage's moved it.");
            Assert.That(raised.Select(hit => ((TrainingDummy)hit.Target).StageIndex), Is.EquivalentTo(new[] { 0, 1 }),
                "A hit never landed, or landed on another stage's dummy with the same prop index.");
            Assert.That(raised.Count(hit => hit.Target == _dummy), Is.EqualTo(1));

            Assert.That(_runner.StageIndex, Is.EqualTo(1), "The guest never took the stage the host handed over.");
            Assert.That(firstRenderOnStageOne, Is.GreaterThanOrEqualTo(HandOverAt),
                "The guest handed over before its picture reached the host's hand-over.");
            Assert.That(firstRenderOnStageOne, Is.LessThan(HandOverAt + 2f), "The guest handed over well after its picture reached it.");
            Assert.That(SceneLoaded("FixtureStage2"), Is.True, "The stage behind the airlock was never streamed on the guest.");
            yield return LeftStage.LoadedOnlyWhileShown("FixtureStage1",
                "The stage the host left is still loaded on the guest, though the guest's camera has passed it.");
        }

        [UnityTest]
        public IEnumerator A_stage_load_hard_on_a_hand_over_does_not_strand_it()
        {
            // The next preload right behind a hand-over, as a corridor stage whose gate opens at once
            // would send it. The fixture has two stages, so the next one here is the launch stage again,
            // far along.
            int after = _recording.FindIndex(entry => entry.Frame > HandOverAt);
            _recording.Insert(after, (HandOverAt + NetProtocol.SnapshotEverySteps, LoadStage(new LoadStageMessage(0, false, _dummyAt.x + 400f, -1))));

            yield return PlayToTheEnd(_playback, _replica, End);

            Assert.That(_runner.StageIndex, Is.EqualTo(1),
                "A stage load that landed while a hand-over waited for the picture threw the hand-over away.");
        }

        private float DummyX(float frame) => _dummyAt.x + (frame - SecondPart) * 0.05f;

        /// <summary>The launch, the launch stage (both arrive while the guest is still loading and must be
        /// held), and snapshots up to the second part.</summary>
        private List<(int Frame, byte[] Payload)> FirstPart()
        {
            List<(int Frame, byte[] Payload)> recording = Recording(new[] { (Start - LoadMargin, LoadStage(new LoadStageMessage(0, true, 0f, -1))) });
            recording.RemoveAll(message => message.Frame >= SecondPart);
            return recording;
        }

        /// <summary>
        /// Written once the guest has the launch stage: the stage behind the airlock at the guest's own exit
        /// line; the dummy moving, and a decoy of the same prop index in the next stage far away; a hit on
        /// each; and the hand-over, sent after its step's snapshot as the host sends it.
        /// </summary>
        private void AddSecondPart(int prop, float exitX)
        {
            _recording.Add((SecondPart, LoadStage(new LoadStageMessage(1, false, exitX, -1))));
            for (int frame = SecondPart; frame <= End; frame += NetProtocol.SnapshotEverySteps)
            {
                if (frame == HitAt || frame == DecoyHitAt)
                {
                    EntityRef target = EntityRef.Dummy(frame == HitAt ? 0 : 1, prop);
                    _recording.Add((frame, Events(ReplicatedEvent.OfHit(
                        new HitRecord(EntityRef.Player(0), target, 5f, _dummyAt, false, false, false)).At(frame))));
                }

                // The two snapshots around the hand-over are lost on the way, as unreliable ones can be:
                // the guest must still hand over at the host's step, not at whatever it drew last.
                if (frame != HandOverAt - NetProtocol.SnapshotEverySteps && frame != HandOverAt)
                {
                    _recording.Add((frame, Snapshot(frame, frame <= DummiesUntil ? prop : -1)));
                }

                if (frame == HandOverAt)
                {
                    _recording.Add((frame, Message(writer => StageCodec.WriteHandOver(writer, 1, HandOverAt))));
                }
            }
        }

        private byte[] Snapshot(int frame, int dummyProp)
        {
            var world = new WorldSnapshot { HostFrame = frame, AckGuestFrame = -1 };
            world.Players.Add(AtRest(0, 0f));
            world.Players.Add(AtRest(1, 1f));
            if (dummyProp >= 0)
            {
                world.Dummies.Add(new DummySnapshot(0, dummyProp,
                    MotorState.AtRest(new Vector3(DummyX(frame), _dummyAt.y, _dummyAt.z)), Health.FromValues(100f, 100f)));
                world.Dummies.Add(new DummySnapshot(1, dummyProp,
                    MotorState.AtRest(_dummyAt + new Vector3(50f, 0f, 0f)), Health.FromValues(100f, 100f)));
            }

            return Message(writer => SnapshotCodec.Write(writer, world));
        }
    }
}
