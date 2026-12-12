using System.Collections;
using System.Collections.Generic;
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
using BattleBomb.Gameplay.Loot;
using BattleBomb.Gameplay.Net;
using BattleBomb.Gameplay.Players;
using BattleBomb.Gameplay.Session;
using BattleBomb.Gameplay.Simulation;
using BattleBomb.Platform;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace BattleBomb.Tests.PlayMode
{
    /// <summary>
    /// A real guest machine fed a hand-built host (Task 93, ahead of Task 95's recorded one): a launch,
    /// snapshots in which two players and an enemy move on known straight paths, and a few events — two
    /// drops announced while the guest is still loading, one of them later taken away, a partner
    /// hit, Player 1 casting Fire's line, and Player 2's ice bolt flying and then hitting. The picture
    /// must follow the snapshots; a drop stays until a DropRemoved says otherwise, because snapshots
    /// carry no drops at all.
    /// </summary>
    public sealed class GuestReplicaSmokeTests
    {
        private const int Start = 1000;
        private const int Length = 240;

        /// <summary>The launch goes this far ahead of the first snapshot, so the guest's scene load
        /// never eats into what it is meant to draw.</summary>
        private const int LoadMargin = 120;
        private const int EnemyNetId = 7;
        private const int KeptDrop = 1;
        private const int RemovedDrop = 2;
        private const int RemovedAt = Start + 60;
        private const int HitAt = Start + 90;
        private const int CastAt = Start + 30;
        private const int TeleportAt = Start + 150;
        private const int BoltAt = Start + 170;
        private const int BoltHitAt = Start + 200;
        private const float BoltFromX = 0f;
        private const float BoltSpeed = 14f;
        private const float TeleportJump = 10f;
        private const float Tolerance = 0.05f;

        /// <summary>Player 1's fire line, as the host's combat would carry it.</summary>
        private static readonly AttackTuning FireLine = new AttackTuning(
            startupSteps: 10, activeSteps: 4, recoverySteps: 16, damage: 22f, reachX: 3.2f, depthTolerance: 0.9f,
            lungeDistance: 0f, maxTargets: 3, knockbackSpeed: 4f, launchSpeed: 0f, hitstopSteps: 2, moveSpeedScale: 0.4f);

        /// <summary>Player 2's ice bolt, as the host's projectiles would carry it: Ice's id, Ice's damage.</summary>
        private static readonly ElementId IceBolt = new ElementId(2);

        /// <summary>Where the enemy stood, as the host's hit names it, when Player 2's bolt hit it.</summary>
        private static readonly Vector3 BoltHitPosition = new Vector3(BoltX(BoltHitAt) + 0.4f, 0f, 0f);

        /// <summary>The seat a guest plays in — the one NetGuest sends for.</summary>
        private static int GuestOwnPlayerId => GameSession.Find().Net.GuestPlayerId.Value;

        private PlaybackTransport _playback;
        private NetGuest _guest;
        private SimulationDriver _driver;
        private MemorySaveStore _store;
        private CharacterDefinition[] _couch;

        [UnitySetUp]
        public IEnumerator JoinAHandBuiltHost()
        {
            GameSession stale = GameSession.Find();
            if (stale != null)
            {
                Object.Destroy(stale.gameObject);
                yield return null;
            }

            GameSession session = GameSession.FindOrCreate();
            _store = new MemorySaveStore();
            session.Store = _store;
            session.SaveName = "guest-replica";
            SceneManager.LoadScene("Frontend", LoadSceneMode.Single);
            yield return null;
            yield return null;

            // The recording's launch picks roster entry 0 for both seats, so the couch holds a copy of
            // it: a distinct reference is the only way to tell the couch came back.
            _couch = new CharacterDefinition[] { Object.Instantiate(session.Roster[0]), null };
            session.Characters[0] = _couch[0];
            session.Characters[1] = _couch[1];

            _playback = new PlaybackTransport(Recording());
            NetSession.FindOrCreate().Join(_playback, "playback");
            for (int i = 0; i < 1500 && _guest == null; i++)
            {
                yield return null;
                _guest = Object.FindAnyObjectByType<NetGuest>();
            }

            Assert.That(_guest, Is.Not.Null, "The guest never loaded the host's run.");
            _driver = Object.FindAnyObjectByType<SimulationDriver>();
        }

        [UnityTearDown]
        public IEnumerator Close()
        {
            GameSession session = GameSession.Find();
            if (session != null)
            {
                Object.Destroy(session.gameObject);
            }

            if (_couch != null && _couch[0] != null)
            {
                Object.Destroy(_couch[0]);
            }

            yield return null;
        }

        [UnityTest]
        public IEnumerator A_drop_stays_until_the_host_says_it_is_gone()
        {
            yield return PlayToTheEnd();

            Assert.That(PickupIds(), Does.Contain(KeptDrop),
                "A drop the host never removed was deleted — snapshots carry no drops at all.");
            Assert.That(PickupIds(), Has.No.Member(RemovedDrop), "A drop the host said had gone is still drawn.");
        }

        [UnityTest]
        public IEnumerator The_guests_picture_follows_the_host_snapshots()
        {
            int compared = 0;
            float worstPlayer = 0f;
            float worstEnemy = 0f;
            for (int guard = 0; guard < 6000 && !Finished(); guard++)
            {
                yield return null;
                float render = _guest.RenderFrame;
                if (render < Start || Mathf.Abs(render - TeleportAt) < NetProtocol.SnapshotEverySteps)
                {
                    continue;
                }

                foreach (CharacterActor actor in _driver.Characters.Ordered)
                {
                    worstPlayer = Mathf.Max(worstPlayer, Mathf.Abs(actor.Position.x - PlayerX(actor.PlayerId.Value, render)));
                }

                foreach (EnemyActor enemy in Object.FindObjectsByType<EnemyActor>(FindObjectsInactive.Exclude))
                {
                    if (enemy.NetId == EnemyNetId)
                    {
                        worstEnemy = Mathf.Max(worstEnemy, Mathf.Abs(enemy.Position.x - EnemyX(render)));
                    }
                }

                compared++;
            }

            Assert.That(compared, Is.GreaterThan(60), "The guest drew almost nothing to compare.");
            Assert.That(_guest.NewestHostFrame, Is.EqualTo(Start + Length), "The guest never received the whole recording.");
            Assert.That(_driver.Characters.Ordered.Count, Is.EqualTo(2), "The guest does not draw both players.");
            Assert.That(worstPlayer, Is.LessThan(Tolerance), $"A player was drawn {worstPlayer:F2} from the host's snapshots.");
            Assert.That(worstEnemy, Is.LessThan(Tolerance), $"The enemy was drawn {worstEnemy:F2} from the host's snapshots.");
            Assert.That(EnemyOnTheGuest(), Is.True, "The host's enemy never appeared on the guest by its id.");
        }

        [UnityTest]
        public IEnumerator A_hit_is_raised_on_the_guest_when_the_picture_reaches_its_step()
        {
            var raised = new List<(float Render, HitEvent Hit)>();
            void Record(HitEvent hit) => raised.Add((_guest.RenderFrame, hit));
            _driver.HitLanded += Record;
            try
            {
                yield return PlayToTheEnd();
            }
            finally
            {
                _driver.HitLanded -= Record;
            }

            Assert.That(raised.Count, Is.EqualTo(2), "The host's two hits were raised on the guest a different number of times.");
            Assert.That(raised[0].Render, Is.GreaterThanOrEqualTo(HitAt), "The hit was raised before the picture reached its step.");
            Assert.That(raised[0].Render, Is.LessThan(HitAt + 2f), "The hit was raised well after the picture reached its step.");
            Assert.That(raised[0].Hit.IsPartner, Is.True);
            var attacker = raised[0].Hit.Attacker as CharacterActor;
            var target = raised[0].Hit.Target as CharacterActor;
            Assert.That(attacker != null && attacker.PlayerId.Value == 0, Is.True, "The hit's attacker is not the guest's Player 1.");
            Assert.That(target != null && target.PlayerId.Value == 1, Is.True, "The hit's target is not the guest's Player 2.");
        }

        [UnityTest]
        public IEnumerator The_guest_draws_the_hosts_fire_line_where_the_host_cast_it()
        {
            var line = Object.FindAnyObjectByType<BattleBomb.Presentation.Effects.LineEruptionFx>();
            Assert.That(line, Is.Not.Null, "The guest's scene has nothing to draw a fire line with.");
            ParticleSystem tongues = line.transform.Find("Tongues").GetComponent<ParticleSystem>();
            var drawn = new ParticleSystem.Particle[tongues.main.maxParticles];
            float nearest = float.MaxValue;
            float furthest = float.MinValue;
            int most = 0;
            for (int guard = 0; guard < 6000 && !Finished(); guard++)
            {
                yield return null;
                int alive = tongues.GetParticles(drawn);
                most = Mathf.Max(most, alive);
                for (int i = 0; i < alive; i++)
                {
                    nearest = Mathf.Min(nearest, drawn[i].position.x);
                    furthest = Mathf.Max(furthest, drawn[i].position.x);
                }
            }

            float released = PlayerX(0, CastAt + FireLine.StartupSteps);
            Assert.That(most, Is.GreaterThanOrEqualTo(5), "The guest never drew the host's fire line.");
            Assert.That(nearest - released, Is.InRange(0f, 0.8f),
                $"The guest's fire line starts {nearest - released:F2} from where the host released it.");
            Assert.That(furthest - released, Is.InRange(FireLine.ReachX - 0.8f, FireLine.ReachX + 0.3f),
                $"The guest's fire line ends {furthest - released:F2} out; the host's hits to {FireLine.ReachX:F2}.");
        }

        /// <summary>A guest draws what the host sends, so the dev element switch does nothing to either of its players.</summary>
        [UnityTest]
        public IEnumerator On_a_guest_the_dev_element_switch_does_nothing()
        {
#if UNITY_EDITOR
            for (int guard = 0; guard < 6000 && _driver.Characters.Ordered.Count < 2; guard++)
            {
                yield return null;
            }

            Assert.That(_driver.IsReplica, Is.True, "This machine is not a guest.");
            IReadOnlyList<CharacterActor> players = _driver.Characters.Ordered;
            Assert.That(players.Count, Is.EqualTo(2), "The guest never drew both players.");
            ElementId one = players[0].Element;
            ElementId two = players[1].Element;
            UnityEditor.EditorApplication.ExecuteMenuItem("BattleBomb/Dev/Element/Player 1/Earth");
            UnityEditor.EditorApplication.ExecuteMenuItem("BattleBomb/Dev/Element/Player 2/Earth");
            Assert.That(players[0].Element, Is.EqualTo(one), "The dev switch changed the guest's picture of Player 1.");
            Assert.That(players[1].Element, Is.EqualTo(two), "The dev switch changed the guest's own player.");
#else
            Assert.Ignore("The dev element switch is an editor menu.");
            yield break;
#endif
        }

        /// <summary>The same recorded cast, with the guest's Player 1 wearing Earth: the guest raises the wall from
        /// where the host released it out to the reach the host's cast carried.</summary>
        [UnityTest]
        public IEnumerator The_guest_raises_an_earth_casters_wall_where_the_host_cast_it()
        {
            var wall = Object.FindAnyObjectByType<BattleBomb.Presentation.Effects.RockWallFx>();
            Assert.That(wall, Is.Not.Null, "The guest's scene has nothing to draw Earth's wall with.");
            for (int guard = 0; guard < 6000 && _driver.Characters.Ordered.Count == 0; guard++)
            {
                yield return null;
            }

            CharacterActor caster = _driver.Characters.Ordered[0];
            Assert.That(caster.PlayerId.Value, Is.EqualTo(0), "The guest's first player is not Player 1.");
            Assert.That(_guest.RenderFrame, Is.LessThan(CastAt), "The guest drew the cast before Player 1 could wear Earth.");
            CharacterDefinition worn = OnlineHostSmokeTests.Wear(caster, "Earth");
            try
            {
                var parts = new[] { "Rocks", "Crest", "Spire" };
                var drawn = new ParticleSystem.Particle[64];
                float nearest = float.MaxValue;
                float furthest = float.MinValue;
                int most = 0;
                for (int guard = 0; guard < 6000 && !Finished(); guard++)
                {
                    yield return null;
                    int standing = 0;
                    foreach (string part in parts)
                    {
                        int alive = wall.transform.Find(part).GetComponent<ParticleSystem>().GetParticles(drawn);
                        standing += alive;
                        for (int i = 0; i < alive; i++)
                        {
                            nearest = Mathf.Min(nearest, drawn[i].position.x);
                            furthest = Mathf.Max(furthest, drawn[i].position.x);
                        }
                    }

                    most = Mathf.Max(most, standing);
                }

                float released = PlayerX(0, CastAt + FireLine.StartupSteps);
                Assert.That(most, Is.GreaterThanOrEqualTo(5), "The guest never raised the host's earth wall.");
                Assert.That(nearest - released, Is.InRange(0f, 1f),
                    $"The guest's wall starts {nearest - released:F2} from where the host released it.");
                Assert.That(furthest - released, Is.InRange(FireLine.ReachX - 0.6f, FireLine.ReachX + 0.3f),
                    $"The guest's wall ends {furthest - released:F2} out; the host's cast hits to {FireLine.ReachX:F2}.");
            }
            finally
            {
                Object.Destroy(worn);
            }
        }

        [UnityTest]
        public IEnumerator The_guest_runs_the_hosts_ice_wave_and_bursts_it_where_the_host_hit()
        {
            var wave = Object.FindAnyObjectByType<BattleBomb.Presentation.Effects.SpikeWaveFx>();
            Assert.That(wave, Is.Not.Null, "The guest's scene has nothing to draw Ice's wave with.");
            var balls = Object.FindAnyObjectByType<BattleBomb.Presentation.Enemies.ProjectileVisuals>();
            ParticleSystem spikes = wave.transform.Find("Spikes").GetComponent<ParticleSystem>();
            ParticleSystem cluster = wave.transform.Find("Cluster").GetComponent<ParticleSystem>();
            var drawn = new ParticleSystem.Particle[Mathf.Max(spikes.main.maxParticles, cluster.main.maxParticles)];
            float nearest = float.MaxValue;
            float furthest = float.MinValue;
            int most = 0;
            bool burst = false;
            bool ball = false;
            for (int guard = 0; guard < 6000 && !Finished(); guard++)
            {
                yield return null;
                ball |= _driver.Projectiles.Count > 0 && System.Array.Exists(
                    balls.GetComponentsInChildren<MeshRenderer>(), drawn => drawn.name.StartsWith("Bolt"));
                int alive = spikes.GetParticles(drawn);
                most = Mathf.Max(most, alive);
                for (int i = 0; i < alive; i++)
                {
                    nearest = Mathf.Min(nearest, drawn[i].position.x);
                    furthest = Mathf.Max(furthest, drawn[i].position.x);
                }

                int clusters = cluster.GetParticles(drawn);
                for (int i = 0; i < clusters; i++)
                {
                    burst |= Mathf.Abs(drawn[i].position.x - BoltHitPosition.x) < 0.6f;
                }
            }

            Assert.That(most, Is.GreaterThanOrEqualTo(5), "The guest never ran the host's ice wave.");
            Assert.That(ball, Is.False, "The guest drew the host's ice bolt as a ball as well as a wave.");
            Assert.That(nearest - BoltFromX, Is.InRange(-BoltSpeed / 60f, 1f),
                $"The guest's wave starts {nearest - BoltFromX:F2} from where the host's bolt left.");
            Assert.That(furthest, Is.InRange(BoltHitPosition.x - 1.5f, BoltHitPosition.x + 0.3f),
                $"The guest's wave ends at {furthest:F2}; the host's bolt hit at {BoltHitPosition.x:F2}.");
            Assert.That(burst, Is.True, "The guest burst no cluster where the host's bolt hit.");
        }

        [UnityTest]
        public IEnumerator A_teleport_is_drawn_as_one_never_as_a_slide()
        {
            CharacterActor one = null;
            foreach (CharacterActor actor in _driver.Characters.Ordered)
            {
                if (actor.PlayerId.Value == 0)
                {
                    one = actor;
                }
            }

            Assert.That(one, Is.Not.Null);
            float widest = 0f;
            void Sample(int frame) => widest = Mathf.Max(widest, Vector3.Distance(one.PreviousPosition, one.Position));
            _driver.Stepped += Sample;
            try
            {
                yield return PlayToTheEnd();
            }
            finally
            {
                _driver.Stepped -= Sample;
            }

            Assert.That(one.Position.x, Is.GreaterThan(PlayerX(0, TeleportAt) - 1f), "Player 1 never reached the far side of the teleport.");
            Assert.That(widest, Is.LessThan(NetProtocol.ReplicaTeleportDistance),
                $"Player 1 was drawn sliding {widest:F2} between two steps across a teleport.");
        }

        [UnityTest]
        public IEnumerator A_guest_who_leaves_mid_match_writes_no_save()
        {
            yield return AdvanceUntil(() => _guest.RenderFrame >= Start, "The guest never started drawing.");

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
            yield return AdvanceUntil(() => SceneManager.GetActiveScene().name == NetSession.FrontendScene,
                "The guest never returned to the front door once the host vanished.");

            Assert.That(session.Characters, Is.EqualTo(_couch),
                "The guest's front door lost its couch to the host's picks.");
        }

        [UnityTest]
        public IEnumerator The_guests_own_menu_never_reaches_the_host()
        {
            const CommandButtons South = CommandButtons.Jump | CommandButtons.Confirm;

            CharacterActor own = null;
            foreach (CharacterActor actor in _driver.Characters.Ordered)
            {
                if (actor.PlayerId.Value == GuestOwnPlayerId)
                {
                    own = actor;
                }
            }

            Assert.That(own, Is.Not.Null, $"Player {GuestOwnPlayerId} — the launch's guest seat — never spawned.");
            foreach (InputSystemCommandSource device in
                Object.FindObjectsByType<InputSystemCommandSource>(FindObjectsInactive.Include))
            {
                device.enabled = false;
            }

            _driver.Players.Unregister(own.PlayerId);
            var source = own.gameObject.AddComponent<ScriptedCommandSource>();
            source.Bind(own.PlayerId.Value);
            _driver.Players.Register(source);

            yield return AdvanceUntil(() => _guest.RenderFrame >= Start, "The guest never started drawing.");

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
                yield return AdvanceSteps(1);
                source.Release();
                yield return AdvanceUntil(() => _driver.MenuPauseHeld, "Pause never opened the guest's own settings menu.");

                // AutoEquip is the first row, so a fresh Confirm here only toggles it — Back is what closes.
                source.Set(Vector2.right, South);
                yield return AdvanceSteps(3);
                source.Set(Vector2.right, South | CommandButtons.Back);
                yield return AdvanceSteps(1);
                Assert.That(_driver.MenuPauseHeld, Is.False, "Back never closed the guest's own settings menu.");

                // South stays held across the close (D57's held-across rule) before being let go and pressed fresh.
                source.Set(Vector2.zero, South);
                yield return AdvanceSteps(10);
                source.Release();
                yield return AdvanceSteps(5);
                source.Set(Vector2.zero, CommandButtons.Jump);
                yield return AdvanceSteps(5);
                source.Release();
            }
            finally
            {
                _driver.Stepped -= RecordStep;
            }

            var sent = new Dictionary<int, WireCommand>();
            var batch = new List<WireCommand>();
            foreach (byte[] message in _playback.Sent)
            {
                var reader = new NetReader(message);
                if ((NetMessageKind)reader.ReadByte() != NetMessageKind.Commands)
                {
                    continue;
                }

                CommandCodec.Read(reader, batch);
                foreach (WireCommand command in batch)
                {
                    sent[command.Frame] = command;
                }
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
            yield return AdvanceUntil(() => _guest.RenderFrame >= Start, "The guest never started drawing.");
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
            Assert.That(SentRequests().Count, Is.EqualTo(1));
            int first = SentRequests()[0].Sequence;

            RequestOutcome busy = default;
            requests.Send(PlayerRequest.Equip(0), outcome => busy = outcome);
            Assert.That(busy.Refusal, Is.EqualTo(RequestRefusal.Busy), "A second action was not turned away while the first was on the wire.");
            Assert.That(SentRequests().Count, Is.EqualTo(1), "A second action went out while the first was on the wire.");

            requests.Send(PlayerRequest.SetAutoSell(true), null);
            Assert.That(SentRequests().Count, Is.EqualTo(2), "A setting nobody waits on was held up by the action on the wire.");
            Assert.That(requests.Pending, Is.True);

            Answer(first + 100, RequestOutcome.Done(9));
            yield return AdvanceSteps(2);
            Assert.That(answered, Is.Zero, "An answer to another request was taken for this one.");
            Assert.That(requests.Pending, Is.True);

            Answer(first, RequestOutcome.Done(7));
            yield return AdvanceSteps(2);
            Assert.That(answered, Is.EqualTo(1), "The answer was not heard exactly once.");
            Assert.That(heard.A, Is.EqualTo(7));
            Assert.That(requests.Pending, Is.False, "The answer came and the screen still waits.");

            requests.Send(PlayerRequest.Sell(0), outcome => answered++);
            Assert.That(requests.Pending, Is.True);
            int second = SentRequests()[SentRequests().Count - 1].Sequence;
            requests.Send(PlayerRequest.CloseScreen(), null);
            Assert.That(requests.Pending, Is.False, "A closed screen still waits for an answer that may never come.");

            Answer(second, RequestOutcome.Done());
            yield return AdvanceSteps(2);
            Assert.That(answered, Is.EqualTo(1), "An answer reached a screen that had closed.");
        }

        [UnityTest]
        public IEnumerator An_answer_holds_the_screen_through_the_frame_it_lands_in()
        {
            // The host's bag copy and its answer arrive together at the top of a frame; a press later in that
            // frame would act on a sack the player has not yet seen drawn.
            yield return AdvanceUntil(() => _guest.RenderFrame >= Start, "The guest never started drawing.");
            IPlayerRequests requests = _driver.RequestsFor(GuestOwnPlayerId);
            requests.Send(PlayerRequest.Sell(0), _ => { });
            int sequence = SentRequests()[SentRequests().Count - 1].Sequence;

            Answer(sequence, RequestOutcome.Done(5));
            yield return null;
            Assert.That(requests.Pending, Is.True, "In the frame its answer landed, the screen was free to act on a sack not yet drawn.");

            yield return null;
            Assert.That(requests.Pending, Is.False, "The screen still waits a frame after the answer was drawn.");
        }

        private IEnumerator AdvanceSteps(int steps)
        {
            int target = _driver.Frame + steps;
            for (int guard = 0; guard < 6000 && _driver.Frame < target; guard++)
            {
                yield return null;
            }
        }

        private IEnumerator AdvanceUntil(System.Func<bool> condition, string failure)
        {
            for (int guard = 0; guard < 6000 && !condition(); guard++)
            {
                yield return null;
            }

            Assert.That(condition(), Is.True, failure);
        }

        /// <summary>Every menu action the guest sent, in order.</summary>
        private List<PlayerRequest> SentRequests()
        {
            var requests = new List<PlayerRequest>();
            foreach (byte[] message in _playback.Sent)
            {
                var reader = new NetReader(message);
                if ((NetMessageKind)reader.ReadByte() == NetMessageKind.Request)
                {
                    requests.Add(RequestCodec.ReadRequest(reader));
                }
            }

            return requests;
        }

        /// <summary>The host's answer to one of the guest's actions, delivered now.</summary>
        private void Answer(int sequence, in RequestOutcome outcome)
        {
            var writer = new NetWriter();
            RequestCodec.WriteResult(writer, sequence, outcome);
            _playback.Deliver(writer.ToArray());
        }

        private IEnumerator PlayToTheEnd()
        {
            for (int guard = 0; guard < 6000 && !Finished(); guard++)
            {
                yield return null;
            }

            Assert.That(Finished(), Is.True, "The guest never drew the end of the recording.");
            Assert.That(_guest.NewestHostFrame, Is.EqualTo(Start + Length), "The guest never received the whole recording.");
        }

        private bool Finished() => _playback.Finished && _guest.RenderFrame >= _guest.NewestHostFrame - 1;

        private List<int> PickupIds()
        {
            var ids = new List<int>();
            foreach (DropPickup pickup in _driver.Pickups)
            {
                if (pickup != null)
                {
                    ids.Add(pickup.NetId);
                }
            }

            return ids;
        }

        private static bool EnemyOnTheGuest()
        {
            foreach (EnemyActor enemy in Object.FindObjectsByType<EnemyActor>(FindObjectsInactive.Exclude))
            {
                if (enemy.NetId == EnemyNetId)
                {
                    return true;
                }
            }

            return false;
        }

        private static float PlayerX(int playerId, float frame) =>
            playerId == 0
                ? -2f + (frame - Start) * 0.1f + (frame >= TeleportAt ? TeleportJump : 0f)
                : 2f - (frame - Start) * 0.1f;

        private static float EnemyX(float frame) => 4f + (frame - Start) * 0.05f;

        private static float BoltX(int frame) => BoltFromX + (frame - BoltAt) * BoltSpeed / 60f;

        /// <summary>
        /// What a host would have sent, in the order it would have sent it: the launch; both drops
        /// announced at once, so they arrive while the guest is still loading (and must be held); a
        /// snapshot every second step, which never names either drop — snapshots carry no drops; the
        /// removal of the other; a partner hit; and Player 2's ice bolt, then its hit.
        /// </summary>
        private static List<(int Frame, byte[] Payload)> Recording()
        {
            var recording = new List<(int Frame, byte[] Payload)>();
            var writer = new NetWriter();
            HandshakeCodec.WriteLaunch(writer, new LaunchMessage("fixture", 0, 0, -1, new[] { 0, 0 }, 1));
            recording.Add((Start - LoadMargin, writer.ToArray()));

            ItemInstance knife = ItemWire.StandIn(QualityRank.Shiny);
            recording.Add((Start - LoadMargin, Events(writer,
                ReplicatedEvent.OfDrop(new DropRecord(KeptDrop, new Vector3(-1f, 0.35f, 1f), knife)).At(Start - LoadMargin),
                ReplicatedEvent.OfDrop(new DropRecord(RemovedDrop, new Vector3(1f, 0.35f, 1f), knife)).At(Start - LoadMargin))));

            for (int frame = Start; frame <= Start + Length; frame += NetProtocol.SnapshotEverySteps)
            {
                if (frame == RemovedAt)
                {
                    recording.Add((frame, Events(writer, ReplicatedEvent.OfDropRemoved(RemovedDrop).At(frame))));
                }

                if (frame == HitAt)
                {
                    recording.Add((frame, Events(writer, ReplicatedEvent.OfHit(new HitRecord(
                        EntityRef.Player(0), EntityRef.Player(1), 0f, Vector3.zero, true, false, false)).At(frame))));
                }

                if (frame == BoltHitAt)
                {
                    recording.Add((frame, Events(writer, ReplicatedEvent.OfHit(new HitRecord(
                        EntityRef.Player(1), EntityRef.Enemy(EnemyNetId), 10f, BoltHitPosition, false, false, false, 2)).At(frame))));
                }

                var world = new WorldSnapshot { HostFrame = frame, AckGuestFrame = -1 };
                world.Players.Add(Player(0, PlayerX(0, frame), Casting(frame)));
                world.Players.Add(Player(1, PlayerX(1, frame)));
                if (frame >= BoltAt && frame < BoltHitAt)
                {
                    world.Projectiles.Add(new ProjectileState(
                        new Vector3(BoltX(frame), 0f, 0f), new Vector3(BoltSpeed, 0f, 0f), 10f, IceBolt, 240 - (frame - BoltAt), 1));
                }

                world.Enemies.Add(new EnemySnapshot(
                    EnemyNetId, 0, 0, false, -1, MotorState.AtRest(new Vector3(EnemyX(frame), 0f, 2f)), EnemyState.Fresh,
                    Health.FromValues(30f, 30f), -1, 0, null));

                writer.Reset();
                SnapshotCodec.Write(writer, world);
                recording.Add((frame, writer.ToArray()));
            }

            return recording;
        }

        private static PlayerSnapshot Player(int playerId, float x) => Player(playerId, x, CombatState.Ready);

        private static PlayerSnapshot Player(int playerId, float x, CombatState combat) => new PlayerSnapshot(
            playerId, MotorState.AtRest(new Vector3(x, 0f, 0f)), combat,
            new PlayerCondition(Health.FromValues(100f, 100f), 0, 0), ReviveChannel.Inactive,
            ManaPool.FromValues(50f, 50f), true, null, -1, 0, 0);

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

        private static byte[] Events(NetWriter writer, params ReplicatedEvent[] events)
        {
            writer.Reset();
            EventCodec.Write(writer, events);
            return writer.ToArray();
        }
    }
}
