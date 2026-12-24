using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BattleBomb.Core.Combat;
using BattleBomb.Core.Enemies;
using BattleBomb.Core.Items;
using BattleBomb.Core.Movement;
using BattleBomb.Core.Net;
using BattleBomb.Core.Players;
using BattleBomb.Core.Stats;
using BattleBomb.Gameplay.Characters;
using BattleBomb.Gameplay.Data;
using BattleBomb.Gameplay.Items;
using BattleBomb.Gameplay.Net;
using BattleBomb.Gameplay.Session;
using BattleBomb.Gameplay.Simulation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace BattleBomb.Tests.PlayMode
{
    /// <summary>
    /// A real guest machine fed a hand-built host: a launch,
    /// snapshots in which two players and an enemy move on known straight paths, and a few events — two
    /// drops announced while the guest is still loading, one of them later taken away, a partner
    /// hit, and Player 1 casting, with the bolt that leaves them if the cast is Ice's, and its hit. The picture
    /// must follow the snapshots; a drop stays until a DropRemoved says otherwise, because snapshots
    /// carry no drops at all.
    /// </summary>
    public sealed class GuestReplicaSmokeTests : SmokeFixture
    {
        private const int Length = 240;
        private const int EnemyNetId = 7;
        private const int KeptDrop = 1;
        private const int RemovedDrop = 2;
        private const int RemovedAt = Start + 60;
        private const int HitAt = Start + 90;
        private const int TeleportAt = Start + 150;
        private const int BoltAt = Start + 170;
        private const int BoltHitAt = Start + 180;
        private const int CastAt = BoltAt - 10;
        private const float BoltSpeed = 14f;
        private const float TeleportJump = 10f;
        private const float Tolerance = 0.05f;

        /// <summary>Player 1's fire line, as the host's combat would carry it: all but Fire's own 22 damage is gear's.</summary>
        private static readonly AttackTuning FireLine = new AttackTuning(
            startupSteps: 10, activeSteps: 4, recoverySteps: 16, damage: 522f, reachX: 3.2f, depthTolerance: 0.9f,
            lungeDistance: 0f, maxTargets: 3, knockbackSpeed: 4f, launchSpeed: 0f, hitstopSteps: 2, moveSpeedScale: 0.4f);

        /// <summary>Player 1's ice bolt, as the host's projectiles would carry it: Ice's id, Ice's damage.</summary>
        private static readonly ElementId IceBolt = new ElementId(2);

        /// <summary>Where the enemy stood, as the host's hit names it, when Player 1's bolt hit it.</summary>
        private static readonly Vector3 BoltHitPosition = new Vector3(BoltX(BoltHitAt) + 0.4f, 0f, 0f);

        /// <summary>The seat a guest plays in — the one NetGuest sends for.</summary>
        private static int GuestOwnPlayerId => GameSession.Find().Net.GuestPlayerId.Value;

        private CharacterDefinition[] _couch;

        [UnitySetUp]
        public IEnumerator JoinAHandBuiltHost()
        {
            yield return OpenFrontDoor("guest-replica");
            GameSession session = GameSession.Find();

            // The recording's launch picks roster entry 0 for the host's seat, so the couch holds a copy of
            // it: a distinct reference is the only way to tell the couch came back.
            _couch = new CharacterDefinition[] { Object.Instantiate(session.Roster[0]), null };
            session.Characters[0] = _couch[0];
            session.Characters[1] = _couch[1];

            yield return JoinRecording(Recording());
        }

        [TearDown]
        public void DropTheCouchCopy() => Object.Destroy(_couch?[0]);

        /// <summary>One recording, watched to its end: every body is drawn where the snapshots put it and jumps across a
        /// teleport, the partner hit is raised at its own step with one spark, and only the drop the host took is gone.</summary>
        [UnityTest]
        public IEnumerator The_guest_draws_what_the_host_sent()
        {
            Assert.That(_driver.Characters.Ordered.Select(player => player.Definition), Is.EqualTo(new[] { GameSession.Find().Roster[0], GameSession.Find().Roster[3] }),
                "The guest seats somebody other than the two heroes the host launched with.");
            int compared = 0;
            float worstPlayer = 0f;
            float worstEnemy = 0f;
            float widest = 0f;
            void Sample(int frame)
            {
                foreach (SimTarget target in _driver.Targets.Ordered)
                {
                    widest = Mathf.Max(widest, Vector3.Distance(target.PreviousPosition, target.Position));
                }

                foreach (CharacterActor player in _driver.Characters.Ordered)
                {
                    widest = Mathf.Max(widest, Vector3.Distance(player.PreviousPosition, player.Position));
                }
            }

            var impacts = Object.FindAnyObjectByType<BattleBomb.Presentation.Effects.ImpactFx>();
            var raised = new List<(float Render, HitEvent Hit, int Sparks)>();
            void Record(HitEvent hit) =>
                raised.Add((_replica.RenderFrame, hit, impacts.GetComponentsInChildren<MeshRenderer>().Length));
            _driver.HitLanded += Record;
            _driver.Stepped += Sample;
            for (int guard = 0; guard < PatienceFrames && !_playback.DrawnBy(_replica); guard++)
            {
                yield return null;
                float render = _replica.RenderFrame;
                if (render < Start || Mathf.Abs(render - TeleportAt) < NetProtocol.SnapshotEverySteps)
                {
                    continue;
                }

                foreach (CharacterActor actor in _driver.Characters.Ordered)
                {
                    worstPlayer = Mathf.Max(worstPlayer, Mathf.Abs(actor.Position.x - PlayerX(actor.PlayerId.Value, render)));
                }

                foreach (EnemyActor enemy in Object.FindObjectsByType<EnemyActor>())
                {
                    worstEnemy = Mathf.Max(worstEnemy, Mathf.Abs(enemy.Position.x - EnemyX(render)));
                }

                compared++;
            }

            Assert.That(compared, Is.GreaterThan(60), "The guest drew almost nothing to compare.");
            Assert.That(_replica.NewestHostFrame, Is.EqualTo(Start + Length), "The guest never received the whole recording.");
            Assert.That(_driver.Characters.Ordered.Count, Is.EqualTo(2), "The guest does not draw both players.");
            Assert.That(worstPlayer, Is.LessThan(Tolerance), $"A player was drawn {worstPlayer:F2} from the host's snapshots.");
            Assert.That(worstEnemy, Is.LessThan(Tolerance), $"The enemy was drawn {worstEnemy:F2} from the host's snapshots.");
            EnemyActor[] enemies = Object.FindObjectsByType<EnemyActor>();
            Assert.That(enemies.Length == 1 && enemies[0].NetId == EnemyNetId, Is.True, "The host's enemy is not on the guest once, by its id.");

            Assert.That(_driver.Characters.Ordered[0].Position.x, Is.GreaterThan(PlayerX(0, TeleportAt) - 1f), "Player 1 never reached the far side of the teleport.");
            Assert.That(widest, Is.LessThan(NetProtocol.ReplicaTeleportDistance), $"A body was drawn sliding {widest:F2} between two steps across a teleport.");

            Assert.That(raised.Count, Is.EqualTo(2), "The host's two hits were raised on the guest a different number of times.");
            Assert.That(raised[0].Render, Is.InRange(HitAt, HitAt + 2f), "The hit was not raised as the picture reached its step.");
            Assert.That(raised[0].Sparks, Is.EqualTo(1), "The hit was raised and no spark answered it.");
            Assert.That(raised[0].Hit.IsPartner, Is.True);
            Assert.That(raised[0].Hit.Attacker, Is.EqualTo(_driver.Characters.Ordered[0]), "The hit's attacker is not the guest's Player 1.");
            Assert.That(raised[0].Hit.Target, Is.EqualTo(_driver.Characters.Ordered[1]), "The hit's target is not the guest's Player 2.");

            Assert.That(PickupIds(), Is.EqualTo(new[] { KeptDrop }),
                "Snapshots carry no drops: one the host never removed stays, and one it said had gone does not.");
        }

        /// <summary>The same recorded cast, with the guest's Player 1 wearing each element in turn: the guest draws
        /// that element's signature, filled out by the damage the host's cast carried, from where the host released it out
        /// to the reach it carried. Fire5 is in the look of the weapon the host last said its player wears: look 2 with the
        /// first copy of their gear, then look 5 when they change it in play.</summary>
        [UnityTest]
        public IEnumerator The_guest_draws_a_signature_where_the_host_cast_it([Values("Fire", "Fire5", "Earth", "Air", "Ice")] string look)
        {
            string element = look.TrimEnd('5');
            CharacterActor caster = _driver.Characters.Ordered[0];
            Assert.That(caster.PlayerId.Value, Is.EqualTo(0), "The guest's first player is not Player 1.");
            Assert.That(_replica.RenderFrame, Is.LessThan(CastAt), $"The guest drew the cast before Player 1 could wear {element}.");
            CharacterDefinition worn = OnlineHostSmokeTests.Wear(caster, element);
            try
            {
                int[] looks = look == "Fire5" ? new[] { 2, 5 } : new int[0];
                foreach (int next in looks)
                {
                    _playback.Deliver(PartnerWearing(KnifeFor(caster, next)));
                    yield return UntilFrames(() => FxOf(caster).LookOf(caster.WeaponRank) == next, $"the partner's new knife never brought look {next}");
                }

                Assert.That(_replica.RenderFrame, Is.LessThan(CastAt), "The guest drew the cast before the partner's knife came.");
                BattleBomb.Presentation.Effects.SignatureFx fx = FxOf(caster);
                var balls = Object.FindAnyObjectByType<BattleBomb.Presentation.Enemies.ProjectileVisuals>();
                bool ball = false;
                float nearest = float.MaxValue;
                float furthest = float.MinValue;
                int most = 0;
                int marks = 0;
                for (int guard = 0; guard < 6000 && !_playback.DrawnBy(_replica); guard++)
                {
                    yield return null;
                    ball |= System.Array.Exists(balls.GetComponentsInChildren<MeshRenderer>(), each => each.name.StartsWith("Bolt"));
                    int standing = 0;
                    foreach (string part in Standing[element])
                    {
                        foreach (ParticleSystem.Particle piece in Alive(fx, part))
                        {
                            standing++;
                            nearest = Mathf.Min(nearest, piece.position.x);
                            furthest = Mathf.Max(furthest, piece.position.x);
                        }
                    }

                    most = Mathf.Max(most, standing);
                    marks = Mathf.Max(marks, Alive(fx, "Mark").Count);
                }

                float released = PlayerX(0, CastAt + FireLine.StartupSteps);
                Assert.That(ball, Is.False, "The guest drew the host's ice bolt as a ball.");
                Assert.That(marks, Is.EqualTo(element == "Ice" ? 3 : 1), $"The guest drew the floor marked {marks} times by the host's cast.");
                Assert.That(most, Is.GreaterThanOrEqualTo(element == "Ice" ? 4 : element == "Earth" ? 8 : 5), $"The guest never drew the host's cast as {element}'s signature at full power.");
                Assert.That(nearest - released, Is.InRange(0f, 0.8f),
                    $"The guest's {element} signature starts {nearest - released:F2} from where the host released it.");
                Assert.That(furthest - released, Is.InRange(FireLine.ReachX - 0.6f, FireLine.ReachX + 0.3f),
                    $"The guest's {element} signature ends {furthest - released:F2} out; the host's cast hits to {FireLine.ReachX:F2}.");
            }
            finally
            {
                Object.Destroy(worn);
            }
        }

        internal static readonly Dictionary<string, string[]> Standing = new Dictionary<string, string[]>
        {
            ["Fire"] = new[] { "Blasts", "Rush" },
            ["Earth"] = new[] { "Rocks", "Crest", "Spire" },
            ["Air"] = new[] { "Whirls", "Rush" },
            ["Ice"] = new[] { "Spikes", "Cluster" },
        };

        /// <summary>A guest draws what the host sends, so the dev element switch does nothing to either of its players.</summary>
        [UnityTest]
        public IEnumerator On_a_guest_the_dev_element_switch_does_nothing()
        {
#if UNITY_EDITOR
            Assert.That(_driver.IsReplica, Is.True, "This machine is not a guest.");
            IReadOnlyList<CharacterActor> players = _driver.Characters.Ordered;
            Assert.That(players.Count, Is.EqualTo(2), "The guest never drew both players.");
            ElementId one = players[0].Element;
            ElementId two = players[1].Element;
            UnityEditor.EditorApplication.ExecuteMenuItem("BattleBomb/Dev/Element/Player 1/Earth");
            UnityEditor.EditorApplication.ExecuteMenuItem("BattleBomb/Dev/Element/Player 2/Earth");
            Assert.That(players[0].Element, Is.EqualTo(one), "The dev switch changed the guest's picture of Player 1.");
            Assert.That(players[1].Element, Is.EqualTo(two), "The dev switch changed the guest's own player.");
            yield break;
#else
            Assert.Ignore("The dev element switch is an editor menu.");
            yield break;
#endif
        }

        [UnityTest]
        public IEnumerator A_guest_who_leaves_mid_match_writes_no_save()
        {
            GameSession.Find().Net.Leave();
            yield return null;

            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo(NetSession.GameplayScene),
                "A guest who left mid-match was pulled out of the replica scene.");

            Object.FindAnyObjectByType<SaveService>().SaveNow();
            Assert.That(_store.Names(), Is.Empty,
                "A guest who left mid-match wrote the replica's empty stash over their save.");
        }

        [UnityTest]
        public IEnumerator The_guests_couch_comes_back_after_the_match()
        {
            GameSession session = GameSession.Find();
            Assert.That(session.Characters, Is.Not.EqualTo(_couch),
                "The launch never replaced the couch — this case proves nothing.");

            _playback.Disconnect(default);
            yield return UntilFrames(() => SceneManager.GetActiveScene().name == NetSession.FrontendScene,
                "The guest never returned to the front door once the host vanished.");

            Assert.That(session.Characters, Is.EqualTo(_couch),
                "The guest's front door lost its couch to the host's picks.");
        }

        [UnityTest]
        public IEnumerator The_guests_own_menu_never_reaches_the_host()
        {
            const CommandButtons South = CommandButtons.Jump | CommandButtons.Confirm;

            DisableDevices();
            ScriptedCommandSource source = Drive(_driver.Characters.Ordered[GuestOwnPlayerId]);

            // Stepped fires after SettingsMenu has ticked (it subscribed first, in its own OnEnable),
            // so sampling here catches the menu's state and this step's own raw buttons exactly —
            // unlike reading _driver.Frame between yields, which the editor can advance by more than
            // one step per render frame.
            var openAfter = new Dictionary<int, bool>();
            var raw = new Dictionary<int, CommandButtons>();
            void RecordStep(int frame)
            {
                openAfter[frame] = _driver.MenuPauseHeld;
                raw[frame] = _driver.CommandFor(GuestOwnPlayerId).Held;
            }

            _driver.Stepped += RecordStep;
            try
            {
                // Pause opens the guest's own settings menu the same step it is pressed, and that step
                // has already sent — the send that must go out neutral starts the step after.
                source.Set(Vector2.zero, CommandButtons.Pause);
                yield return Steps(1);
                source.Release();
                yield return UntilFrames(() => _driver.MenuPauseHeld, "Pause never opened the guest's own settings menu.");

                // AutoEquip is the first row, so a fresh Confirm here only toggles it — Back is what closes.
                source.Set(Vector2.right, South);
                yield return Steps(3);
                source.Set(Vector2.right, South | CommandButtons.Back);
                yield return Steps(1);
                Assert.That(_driver.MenuPauseHeld, Is.False, "Back never closed the guest's own settings menu.");

                // South stays held across the close (D57's held-across rule) before being let go and pressed fresh.
                source.Set(Vector2.zero, South);
                yield return Steps(10);
                source.Release();
                yield return Steps(5);
                source.Set(Vector2.zero, CommandButtons.Jump);
                yield return Steps(5);
                source.Release();
            }
            finally
            {
                _driver.Stepped -= RecordStep;
            }

            var sent = new Dictionary<int, WireCommand>();
            foreach (WireCommand command in Commands(_playback.Sent))
            {
                sent[command.Frame] = command;
            }

            var frames = new List<int>(sent.Keys);
            frames.Sort();

            bool sawDuringOpen = false;
            bool sawBetween = false;
            bool sawFreshJump = false;
            bool inBetweenRun = false;
            foreach (int frame in frames)
            {
                // The send for frame f went out before f's own menu tick, so it saw the menu as it
                // stood after f - 1's tick.
                if (!openAfter.TryGetValue(frame - 1, out bool openAtSend))
                {
                    continue;
                }

                WireCommand command = sent[frame];
                if (openAtSend)
                {
                    sawDuringOpen = true;
                    inBetweenRun = true;
                    Assert.That(command.Held, Is.EqualTo(CommandButtons.None),
                        $"Frame {frame}: the guest's own menu was open and a held button reached the host.");
                    Assert.That(command.Move, Is.EqualTo(Vector2.zero),
                        $"Frame {frame}: the guest's own menu was open and its stick reached the host.");
                    continue;
                }

                if (inBetweenRun)
                {
                    bool rawStillHasJump = raw.TryGetValue(frame, out CommandButtons rawHeld)
                        && (rawHeld & CommandButtons.Jump) != CommandButtons.None;
                    if (rawStillHasJump)
                    {
                        sawBetween = true;
                        Assert.That(command.Held & CommandButtons.Jump, Is.EqualTo(CommandButtons.None),
                            $"Frame {frame}: South held across the menu's close reached the host as a jump.");
                        continue;
                    }

                    inBetweenRun = false;
                }

                if ((command.Held & CommandButtons.Jump) != CommandButtons.None)
                {
                    sawFreshJump = true;
                }
            }

            Assert.That(sawDuringOpen, Is.True, "Nothing was sent while the guest's own menu was open — the case proves nothing.");
            Assert.That(sawBetween, Is.True, "Nothing was sent between the close and the release — the case proves nothing.");
            Assert.That(sawFreshJump, Is.True, "Jump never reached the host once South was fully let go and pressed again.");
        }

        [UnityTest]
        public IEnumerator A_guests_action_waits_for_its_own_answer_and_a_close_lets_it_go()
        {
            IPlayerRequests requests = _driver.RequestsFor(GuestOwnPlayerId);
            Assert.That(requests.Pending, Is.False);

            int answered = 0;
            RequestOutcome heard = default;
            requests.Send(PlayerRequest.Sell(0), outcome =>
            {
                answered++;
                heard = outcome;
            });
            Assert.That(requests.Pending, Is.True, "An action sent to the host is not waiting for its answer.");
            Assert.That(Requests(_playback.Sent).Count, Is.EqualTo(1));
            int first = Requests(_playback.Sent)[0].Sequence;

            RequestOutcome busy = default;
            requests.Send(PlayerRequest.Equip(0), outcome => busy = outcome);
            Assert.That(busy.Refusal, Is.EqualTo(RequestRefusal.Busy), "A second action was not turned away while the first was on the wire.");
            Assert.That(Requests(_playback.Sent).Count, Is.EqualTo(1), "A second action went out while the first was on the wire.");

            requests.Send(PlayerRequest.SetAutoSell(true), null);
            Assert.That(Requests(_playback.Sent).Count, Is.EqualTo(2), "A setting nobody waits on was held up by the action on the wire.");
            Assert.That(requests.Pending, Is.True);

            Answer(first + 100, RequestOutcome.Done(9));
            yield return Steps(2);
            Assert.That(answered, Is.Zero, "An answer to another request was taken for this one.");
            Assert.That(requests.Pending, Is.True);

            // The host's bag copy lands with its answer: a press later in that frame would act on a sack not yet drawn.
            Answer(first, RequestOutcome.Done(7));
            yield return null;
            Assert.That(requests.Pending, Is.True, "In the frame its answer landed, the screen was free to act on a sack not yet drawn.");
            yield return null;
            Assert.That(requests.Pending, Is.False, "The answer was drawn and the screen still waits.");
            Assert.That(answered, Is.EqualTo(1), "The answer was not heard exactly once.");
            Assert.That(heard.A, Is.EqualTo(7));

            requests.Send(PlayerRequest.Sell(0), outcome => answered++);
            Assert.That(requests.Pending, Is.True);
            int second = Requests(_playback.Sent)[^1].Sequence;
            requests.Send(PlayerRequest.CloseScreen(), null);
            Assert.That(requests.Pending, Is.False, "A closed screen still waits for an answer that may never come.");

            Answer(second, RequestOutcome.Done());
            yield return Steps(2);
            Assert.That(answered, Is.EqualTo(1), "An answer reached a screen that had closed.");
        }

        /// <summary>The host's answer to one of the guest's actions, delivered now.</summary>
        private void Answer(int sequence, in RequestOutcome outcome)
        {
            RequestOutcome answer = outcome;
            _playback.Deliver(Message(writer => RequestCodec.WriteResult(writer, sequence, answer)));
        }

        private static float PlayerX(int playerId, float frame) =>
            playerId == 0
                ? -2f + (frame - Start) * 0.1f + (frame >= TeleportAt ? TeleportJump : 0f)
                : 2f - (frame - Start) * 0.1f;

        private static float EnemyX(float frame) =>
            4f + (frame - Start) * 0.05f + (frame >= TeleportAt ? TeleportJump : 0f);

        private static float BoltX(int frame) => PlayerX(0, BoltAt) + (frame - BoltAt) * BoltSpeed / 60f;

        /// <summary>
        /// What a host would have sent, in the order it would have sent it: the launch; both drops
        /// announced at once, so they arrive while the guest is still loading (and must be held); a
        /// snapshot every second step, which never names either drop — snapshots carry no drops; the
        /// removal of the other; a partner hit; and Player 1's cast, with an ice bolt, then its hit.
        /// </summary>
        private static List<(int Frame, byte[] Payload)> Recording()
        {
            var recording = new List<(int Frame, byte[] Payload)>();
            recording.Add((Start - LoadMargin, Message(writer => HandshakeCodec.WriteLaunch(writer, new LaunchMessage("fixture", 0, 0, -1, new[] { 0, 3 }, 1)))));

            ItemInstance knife = ItemWire.StandIn(7);
            recording.Add((Start - LoadMargin, Events(
                ReplicatedEvent.OfDrop(new DropRecord(KeptDrop, new Vector3(-1f, 0.35f, 1f), knife)).At(Start - LoadMargin),
                ReplicatedEvent.OfDrop(new DropRecord(RemovedDrop, new Vector3(1f, 0.35f, 1f), knife)).At(Start - LoadMargin))));

            for (int frame = Start; frame <= Start + Length; frame += NetProtocol.SnapshotEverySteps)
            {
                if (frame == RemovedAt)
                {
                    recording.Add((frame, Events( ReplicatedEvent.OfDropRemoved(RemovedDrop).At(frame))));
                }

                if (frame == HitAt)
                {
                    recording.Add((frame, Events( ReplicatedEvent.OfHit(new HitRecord(
                        EntityRef.Player(0), EntityRef.Player(1), 0f, Vector3.zero, true, false, false)).At(frame))));
                }

                if (frame == BoltHitAt)
                {
                    recording.Add((frame, Events( ReplicatedEvent.OfHit(new HitRecord(
                        EntityRef.Player(0), EntityRef.Enemy(EnemyNetId), 10f, BoltHitPosition, false, false, false, 2)).At(frame))));
                }

                var world = new WorldSnapshot { HostFrame = frame, AckGuestFrame = -1 };
                world.Players.Add(AtRest(0, PlayerX(0, frame), Casting(frame)));
                world.Players.Add(AtRest(1, PlayerX(1, frame)));
                if (frame >= BoltAt && frame < BoltHitAt)
                {
                    world.Projectiles.Add(new ProjectileState(
                        new Vector3(BoltX(frame), 0f, 0f), new Vector3(BoltSpeed, 0f, 0f), 10f, IceBolt, 240 - (frame - BoltAt), 0));
                }

                world.Enemies.Add(new EnemySnapshot(
                    EnemyNetId, 0, 0, false, 0, ElementId.None, MotorState.AtRest(new Vector3(EnemyX(frame), 0f, 2f)), EnemyState.Fresh,
                    Health.FromValues(30f, 30f), -1, 0, null));

                recording.Add((frame, Message(writer => SnapshotCodec.Write(writer, world))));
            }

            return recording;
        }

        /// <summary>Player 1's combat at a host step: wound up from <see cref="CastAt"/>, released, recovering.</summary>
        private static CombatState Casting(int frame)
        {
            int into = frame - CastAt;
            int released = FireLine.StartupSteps;
            int recovered = released + FireLine.ActiveSteps;
            if (into < 0 || into >= recovered + FireLine.RecoverySteps)
            {
                return CombatState.Ready;
            }

            AttackPhase phase = into < released ? AttackPhase.Startup
                : into < recovered ? AttackPhase.Active : AttackPhase.Recovery;
            int steps = phase == AttackPhase.Startup ? into : phase == AttackPhase.Active ? into - released : into - recovered;
            return new CombatState(phase, steps, 0, 0, CommandButtons.None, 0, 0, 0, FireLine,
                MagicCastKind.None, MagicCastKind.Splash);
        }
    }
}
