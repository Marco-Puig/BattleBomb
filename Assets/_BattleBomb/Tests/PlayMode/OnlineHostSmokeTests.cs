using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using BattleBomb.Core.Chapters;
using BattleBomb.Core.Combat;
using BattleBomb.Core.Items;
using BattleBomb.Core.Net;
using BattleBomb.Core.Players;
using BattleBomb.Gameplay.Characters;
using BattleBomb.Gameplay.Data;
using BattleBomb.Gameplay.Loot;
using BattleBomb.Gameplay.Net;
using BattleBomb.Gameplay.Players;
using BattleBomb.Gameplay.Session;
using BattleBomb.Gameplay.Simulation;
using BattleBomb.Gameplay.World;
using BattleBomb.Gameplay.World.Markers;
using BattleBomb.Platform;
using BattleBomb.Platform.Net;
using BattleBomb.UI.Chest;
using BattleBomb.UI.Frontend;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace BattleBomb.Tests.PlayMode
{
    /// <summary>
    /// D45's tripwire, online (HANDOFF-M8): the real Gameplay scene hosted, with Player 2 played by a
    /// headless guest over the loopback transport. It asks whether anything is completely broken —
    /// never how it feels; that is Michael's, with two editors (Task 96). Paced by
    /// <see cref="SimulationDriver.Frame"/>, as its siblings are, and with a partner in it always.
    /// </summary>
    public sealed class OnlineHostSmokeTests
    {
        private const int PatienceSteps = 1200;
        private const int FrameCeiling = 30000;
        private const int LoadFrameCeiling = 1500;
        private const string MachineScene = "Gameplay";
        private const int KnifeDefinitionId = 7;

        private SimulationDriver _driver;
        private StageRunner _runner;
        private CharacterActor _host;
        private CharacterActor _guestBody;
        private ScriptedCommandSource _hostInput;
        private HeadlessGuest _guest;

        [UnitySetUp]
        public IEnumerator HostWithAGuest()
        {
            GameSession stale = GameSession.Find();
            if (stale != null)
            {
                Object.Destroy(stale.gameObject);
                yield return null;
            }

            GameSession session = GameSession.FindOrCreate();
            session.Store = new MemorySaveStore();
            session.SaveName = "online-smoke";

            SceneManager.LoadScene("Frontend", LoadSceneMode.Single);
            yield return null;
            yield return null;
            foreach (InputSystemCommandSource device in
                Object.FindObjectsByType<InputSystemCommandSource>(FindObjectsInactive.Include))
            {
                device.enabled = false;
            }

            LoopbackTransport.CreatePair(out LoopbackTransport hostSide, out LoopbackTransport guestSide);
            NetSession net = NetSession.FindOrCreate();
            net.Host(hostSide);
            _guest = HeadlessGuest.Join(guestSide);
            yield return UntilFrames(() => net.IsConnected && _guest.IsWelcomed, "the handshake never finished");

            FrontendFlow flow = Object.FindAnyObjectByType<FrontendFlow>();
            yield return UntilFrames(() => flow.State.IsReady(1), "the guest never readied in the lobby");
            flow.State.Confirm(0);
            flow.State.Confirm(0);
            flow.State.Launch(flow.Selection.CanLaunch);
            yield return UntilFrames(() => SceneManager.GetActiveScene().name == MachineScene, "the machine never loaded");
            yield return null;
            yield return null;

            _driver = Object.FindAnyObjectByType<SimulationDriver>();
            _runner = Object.FindAnyObjectByType<StageRunner>();
            _runner.SpawnsEnabled = false;
            foreach (EnemyActor enemy in Object.FindObjectsByType<EnemyActor>(FindObjectsInactive.Include))
            {
                Object.Destroy(enemy.gameObject);
            }

            yield return UntilFrames(() => _runner.IsStageLoaded, "the stage never streamed in");
            yield return UntilFrames(() => _driver.Frame > 5, "the launch hold never released — the host is still waiting for its guest");

            IReadOnlyList<CharacterActor> actors = _driver.Characters.Ordered;
            Assert.That(actors.Count, Is.EqualTo(2), "A connected guest must wake the second seat (D59).");
            _host = actors[0];
            _guestBody = actors[1];

            // The host's own devices come out of the loop, as in every smoke suite; the guest's seat
            // already answers only to the wire.
            foreach (InputSystemCommandSource device in
                Object.FindObjectsByType<InputSystemCommandSource>(FindObjectsInactive.Include))
            {
                device.enabled = false;
            }

            _driver.Players.Unregister(_host.PlayerId);
            _hostInput = _host.gameObject.AddComponent<ScriptedCommandSource>();
            _hostInput.Bind(_host.PlayerId.Value);
            _driver.Players.Register(_hostInput);
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator Close()
        {
            if (_guest != null)
            {
                Object.Destroy(_guest.gameObject);
            }

            GameSession session = GameSession.Find();
            if (session != null)
            {
                Object.Destroy(session.gameObject);
            }

            yield return null;
        }

        [UnityTest]
        public IEnumerator The_guest_is_told_which_run_to_load()
        {
            Assert.That(_guest.Launch.HasValue, Is.True, "The host never sent the guest a Launch.");
            Assert.That(_guest.Launch.Value.ChapterId, Is.EqualTo("fixture"));
            Assert.That(_guest.Launch.Value.GuestPlayerId, Is.EqualTo(1));
            Assert.That(_guest.Launch.Value.RosterPicks[1], Is.GreaterThanOrEqualTo(0),
                "The guest's seat went out with no hero in it.");
            yield break;
        }

        [UnityTest]
        public IEnumerator The_second_seat_answers_to_the_wire_not_to_a_device()
        {
            Assert.That(_driver.Players.TryGet(PlayerId.Two, out IPlayerCommandSource source), Is.True,
                "Nothing is registered for Player 2.");
            Assert.That(source, Is.InstanceOf<RemoteCommandSource>(),
                "Player 2 is still a local device — the host's own pad would drive the guest's body.");
            Assert.That(_guestBody.PlayerId, Is.EqualTo(PlayerId.Two));
            yield break;
        }

        [UnityTest]
        public IEnumerator The_guests_stick_moves_player_two_and_nobody_else()
        {
            Vector3 hostStart = _host.Position;
            Vector3 guestStart = _guestBody.Position;

            _guest.Move = Vector2.right;
            yield return Steps(60);
            _guest.Move = Vector2.zero;
            yield return Steps(10);

            Assert.That(_guestBody.Position.x, Is.GreaterThan(guestStart.x + 0.5f),
                "A second of the guest's stick moved Player 2 nowhere.");
            Assert.That(Vector3.Distance(_host.Position, hostStart), Is.LessThan(0.5f),
                "The guest's stick moved the host.");
        }

        [UnityTest]
        public IEnumerator A_guests_jump_is_one_jump()
        {
            _guest.Held = CommandButtons.Jump;
            yield return Steps(4);
            _guest.Held = CommandButtons.None;

            bool leftTheGround = false;
            for (int i = 0; i < 60 && !leftTheGround; i++)
            {
                yield return Steps(1);
                leftTheGround |= !_guestBody.IsGrounded;
            }

            Assert.That(leftTheGround, Is.True, "The guest pressed Jump and Player 2 never left the ground.");
            yield return Until(() => _guestBody.IsGrounded, "Player 2 never landed");
        }

        [UnityTest]
        public IEnumerator The_guests_start_and_confirm_never_reach_the_hosts_menus()
        {
            SettingsMenu settings = Object.FindAnyObjectByType<SettingsMenu>();
            Assert.That(settings, Is.Not.Null, "The gameplay scene has no SettingsMenu.");

            _guest.Held = CommandButtons.Pause | CommandButtons.Confirm;
            yield return Steps(4);
            _guest.Held = CommandButtons.None;
            yield return Steps(4);

            Assert.That(settings.IsOpen, Is.False, "The guest's Start opened the host's settings.");
            Assert.That(_driver.MenuPauseHeld, Is.False, "The guest's Start opened a menu on the host.");
        }

        [UnityTest]
        public IEnumerator A_guest_who_leaves_stops_driving_their_body()
        {
            _guest.Move = Vector2.left;
            yield return Steps(20);
            _guest.Leave();
            yield return Steps(40);

            Vector3 settled = _guestBody.Position;
            yield return Steps(30);
            Assert.That(Vector3.Distance(_guestBody.Position, settled), Is.LessThan(0.05f),
                "Player 2 kept running on the last stick heard after the guest left.");
            Assert.That(_guestBody.gameObject.activeSelf, Is.False, "The guest's body stayed in the world after they left (D61).");
        }

        [UnityTest]
        public IEnumerator A_guest_who_leaves_is_let_go_at_once_not_after_the_silence_cap()
        {
            _guest.Move = Vector2.left;
            yield return Steps(20);
            _guest.Leave();
            yield return Steps(5);

            Assert.That(_driver.CommandFor(PlayerId.Two.Value).Move, Is.EqualTo(Vector2.zero),
                "Player 2 ran on after the guest said goodbye — only the silence cap would have stopped them.");
        }

        [UnityTest]
        public IEnumerator The_stand_in_hero_never_enters_the_session_that_outlives_the_match()
        {
            Assert.That(_guestBody.gameObject.activeSelf, Is.True);
            Assert.That(GameSession.Find().Characters[1], Is.Null,
                "The guest's stand-in was written into the session; the front door would seat it as a local Player 2.");
            yield break;
        }

        [UnityTest]
        public IEnumerator Snapshots_carry_both_players_as_the_host_sees_them()
        {
            _guest.Move = Vector2.right;
            yield return Steps(40);
            _guest.Move = Vector2.zero;
            yield return Steps(6);

            WorldSnapshot latest = LatestSnapshot();
            Assert.That(latest, Is.Not.Null, "No snapshot reached the guest.");
            Assert.That(latest.HostFrame % NetProtocol.SnapshotEverySteps, Is.Zero);
            Assert.That(latest.Players.Count, Is.EqualTo(2));
            Assert.That(latest.TryGetPlayer(1, out PlayerSnapshot two), Is.True);
            Assert.That(Mathf.Abs(two.Motor.Position.x - _guestBody.Position.x), Is.LessThan(0.5f),
                "The snapshot's Player 2 is not where the host has them.");
            Assert.That(latest.AckGuestFrame, Is.GreaterThan(0), "The host never acknowledged a guest command.");
        }

        [UnityTest]
        public IEnumerator A_partner_shove_reaches_the_guest_as_a_hit_between_players()
        {
            float side = _host.Position.x <= _guestBody.Position.x ? -1f : 1f;
            yield return WalkHostTo(_guestBody.Position + new Vector3(side * 1.4f, 0f, 0f));

            // Face the partner before swinging: the walk may have ended facing away.
            _hostInput.Set(new Vector2(-side * 0.2f, 0f), CommandButtons.None);
            yield return Steps(2);
            _hostInput.Set(Vector2.zero, CommandButtons.Heavy);
            yield return Steps(3);
            _hostInput.Release();
            yield return Steps(40);

            bool found = false;
            foreach (ReplicatedEvent e in AllEvents())
            {
                found |= e.Kind == ReplicatedEventKind.Hit && e.Hit.IsPartner
                    && e.Hit.Attacker.Equals(EntityRef.Player(0)) && e.Hit.Target.Equals(EntityRef.Player(1));
            }

            Assert.That(found, Is.True, "The host's swing shoved Player 2 and the guest never heard about it.");
        }

        [UnityTest]
        public IEnumerator A_drop_reaches_the_guest_with_its_item()
        {
            ItemInstance knife = _driver.RollDebugItem(KnifeDefinitionId, 1f);
            int spawnedAt = _driver.Frame;
            _driver.SpawnDebugDrop(_host.Position + new Vector3(3f, 0f, 0f), knife);
            yield return Steps(6);

            ReplicatedEvent drop = default;
            foreach (ReplicatedEvent e in AllEvents())
            {
                if (e.Kind == ReplicatedEventKind.DropSpawned)
                {
                    drop = e;
                }
            }

            Assert.That(drop.Kind, Is.EqualTo(ReplicatedEventKind.DropSpawned), "The drop never reached the guest.");
            Assert.That(drop.Drop.Item.DefinitionId, Is.EqualTo(KnifeDefinitionId));
            Assert.That(drop.Drop.NetId, Is.GreaterThan(0));
            Assert.That(drop.HostFrame, Is.EqualTo(spawnedAt),
                "The drop crossed without the step it appeared in; the guest would place it against the wrong snapshot.");
        }

        [UnityTest]
        public IEnumerator A_grabbed_drop_reaches_the_guest_as_gone()
        {
            ItemInstance knife = _driver.RollDebugItem(KnifeDefinitionId, 1f);
            _driver.SpawnDebugDrop(_host.Position, knife);
            int netId = _driver.Pickups[_driver.Pickups.Count - 1].NetId;
            yield return Steps(40);

            _hostInput.Set(Vector2.zero, CommandButtons.Light);
            yield return Steps(3);
            _hostInput.Release();
            yield return Steps(10);

            Assert.That(PickupIdsOnTheHost(), Has.No.Member(netId), "The host never grabbed the drop at its feet.");
            Assert.That(RemovedDropIds(), Does.Contain(netId), "The drop was grabbed and the guest was never told it had gone.");
        }

        [UnityTest]
        public IEnumerator A_drop_swept_away_reaches_the_guest_as_gone()
        {
            ItemInstance knife = _driver.RollDebugItem(KnifeDefinitionId, 1f);
            _driver.SpawnDebugDrop(_host.Position + new Vector3(5f, 0f, 0f), knife);
            DropPickup drop = _driver.Pickups[_driver.Pickups.Count - 1];
            int netId = drop.NetId;
            Object.Destroy(drop.gameObject);
            yield return Steps(6);

            Assert.That(RemovedDropIds(), Does.Contain(netId), "A drop left the host's world and the guest was never told.");
        }

        [UnityTest]
        public IEnumerator A_wipe_announces_every_drop_it_clears_as_gone()
        {
            ItemInstance knife = _driver.RollDebugItem(KnifeDefinitionId, 1f);
            _driver.SpawnDebugDrop(_host.Position + new Vector3(5f, 0f, 0f), knife);
            int netId = _driver.Pickups[_driver.Pickups.Count - 1].NetId;
            yield return Steps(2);

            _driver.DebugDownPlayers();
            yield return Steps(140);

            Assert.That(PickupIdsOnTheHost(), Has.No.Member(netId), "The wipe never cleared the drop.");
            Assert.That(RemovedDropIds(), Does.Contain(netId), "A wipe cleared a drop and the guest was never told.");
        }

        [UnityTest]
        public IEnumerator Hundreds_of_drops_keep_the_host_sending_and_none_is_announced_gone()
        {
            ItemInstance knife = _driver.RollDebugItem(KnifeDefinitionId, 1f);
            for (int i = 0; i < NetProtocol.MaxEntities + 20; i++)
            {
                _driver.SpawnDebugDrop(_host.Position + new Vector3(8f, 0f, (i % 5) * 0.2f), knife);
            }

            int spawnedAt = _driver.Frame;
            yield return Steps(10);

            Assert.That(LatestSnapshot().HostFrame, Is.GreaterThan(spawnedAt),
                "The host stopped sending snapshots past hundreds of drops: a Stepped subscriber threw.");
            Assert.That(RemovedDropIds(), Is.Empty, "A drop never removed was announced as gone.");
        }

        [UnityTest]
        public IEnumerator The_airlock_waits_for_the_guest_to_have_the_next_stage()
        {
            _guest.AutoReady = false;
            StageExitMarker exit = Object.FindObjectsByType<StageExitMarker>(FindObjectsInactive.Include)[0];
            foreach (StageExitMarker candidate in Object.FindObjectsByType<StageExitMarker>(FindObjectsInactive.Include))
            {
                if (candidate.gameObject.scene == _runner.StageScene)
                {
                    exit = candidate;
                }
            }

            yield return PushBothRight(() => _guest.LoadRequests.Contains(1) && _host.Position.x >= exit.X - 0.05f
                && _guestBody.Position.x >= exit.X - 0.05f, 4000, "both players to stage one's exit");

            // The host's own copy of the next stage must be in, or the wait below would prove nothing.
            yield return UntilFrames(() => SceneIsLoaded("FixtureStage2"), "the host never streamed the next stage");
            LoadStageMessage request = _guest.LoadMessages.Find(load => load.StageIndex == 1);
            Assert.That(request.IsLaunch, Is.False);
            Assert.That(request.FirstArenaMinX, Is.EqualTo(exit.X).Within(0.01f),
                "The guest was not told to put the next stage where the host's exit line is.");

            // At the line with the guest not ready: the clamp must not reach past it, and no hand-over.
            yield return PushBothRight(() => false, 240, null);
            Assert.That(_runner.StageIndex, Is.Zero, "The host walked through the airlock before the guest had the stage behind it.");
            Assert.That(_host.Position.x, Is.LessThanOrEqualTo(exit.X + 0.01f),
                "The clamp opened into a stage the guest had not loaded.");

            _guest.Ready(1);
            yield return PushBothRight(() => _runner.StageIndex == 1, 1200, "the hand-over once the guest was ready");

            // The hand-over was sent this frame; the headless guest reads its inbox in its own Update,
            // which may already have run.
            yield return Steps(2);
            bool handedOver = false;
            foreach (byte[] message in _guest.Received)
            {
                var reader = new NetReader(message);
                handedOver |= (NetMessageKind)reader.ReadByte() == NetMessageKind.HandOver && StageCodec.ReadStage(reader) == 1;
            }

            Assert.That(handedOver, Is.True, "The guest was never told the stage was handed over.");
        }

        [UnityTest]
        public IEnumerator Every_dummy_names_the_stage_it_was_placed_in()
        {
            yield return Steps(4);
            int dummies = 0;
            foreach (TrainingDummy dummy in Object.FindObjectsByType<TrainingDummy>(FindObjectsInactive.Exclude))
            {
                if (dummy.PropIndex >= 0)
                {
                    dummies++;
                    Assert.That(dummy.StageIndex, Is.EqualTo(_runner.StageIndex), "A dummy does not carry the stage it stands in.");
                }
            }

            Assert.That(dummies, Is.GreaterThan(0), "The launch stage has no dummy to check.");
            WorldSnapshot latest = LatestSnapshot();
            Assert.That(latest.Dummies.Count, Is.EqualTo(dummies));
            foreach (DummySnapshot dummy in latest.Dummies)
            {
                Assert.That(dummy.StageIndex, Is.EqualTo(_runner.StageIndex), "A snapshot named a dummy with a stage it does not stand in.");
            }
        }

        [UnityTest]
        public IEnumerator Every_placed_dummy_stands_where_its_room_put_it()
        {
            yield return Steps(4);
            var homes = new List<float>();
            foreach (CheckpointRoomMarker room in Object.FindObjectsByType<CheckpointRoomMarker>(FindObjectsInactive.Exclude))
            {
                homes.Add(room.DummyPosition.x);
            }

            var standing = new List<float>();
            foreach (TrainingDummy dummy in Object.FindObjectsByType<TrainingDummy>(FindObjectsInactive.Exclude))
            {
                if (dummy.PropIndex < 0)
                {
                    continue;
                }

                float x = dummy.Position.x;
                Assert.That(homes.Exists(home => Mathf.Abs(home - x) < 0.05f), Is.True,
                    $"A dummy stands at x {x:0.00}, where no room put one.");
                Assert.That(standing.Exists(other => Mathf.Abs(other - x) < 0.05f), Is.False,
                    $"Two dummies stand on the same spot, x {x:0.00}.");
                standing.Add(x);
            }

            Assert.That(standing.Count, Is.GreaterThan(1), "The launch stage needs two dummies for this check.");
        }

        [UnityTest]
        public IEnumerator Every_player_is_drawn_by_a_puppet_that_faces_their_way()
        {
            yield return Steps(4);
            yield return WalkHostTo(_host.Position + Vector3.left * 1.5f);
            IReadOnlyList<CharacterActor> players = _driver.Characters.Ordered;
            Assert.That(players.Count, Is.EqualTo(2), "This check needs both players.");
            Assert.That(_host.Facing, Is.EqualTo(BattleBomb.Core.Movement.Facing.Left),
                "The host never turned left, so no left-facing puppet was looked at.");
            Vector3 view = Camera.main.transform.forward;
            foreach (CharacterActor player in players)
            {
                int id = player.PlayerId.Value;
                var puppet = player.GetComponentInChildren<BattleBomb.Presentation.Characters.HeroPuppet>();
                Assert.That(puppet, Is.Not.Null, $"Player {id} has no puppet.");
                Assert.That(puppet.WeaponTip, Is.Not.Null, "The puppet does not expose its weapon tip.");
                float facing = player.Facing == BattleBomb.Core.Movement.Facing.Left ? -1f : 1f;
                Assert.That((puppet.WeaponTip.position.x - player.Position.x) * facing, Is.GreaterThan(0f),
                    $"Player {id}'s sword is drawn behind them.");
                foreach (Renderer card in puppet.GetComponentsInChildren<Renderer>())
                {
                    Assert.That(Vector3.Dot(card.transform.forward, view), Is.GreaterThan(0f),
                        $"Player {id}'s {card.name} is turned away from the camera.");
                }
            }
        }

        /// <summary>
        /// The knight's head was drawn too big for his body (Michael, 2026-12-11). It is drawn smaller than its
        /// drawing, against the torso, and shrunk about the neck it hangs from, so it still sits on the shoulders.
        /// Drawn only: the body the simulation hits is not touched.
        /// </summary>
        [UnityTest]
        public IEnumerator Every_knights_head_is_drawn_smaller_and_still_sits_on_the_shoulders()
        {
            const float DrawnHeadOverTorso = 1280f / 576f;
            const float HeadPivotX = 0.534f;
            const float HeadPivotY = 0.142f;
            yield return Steps(4);
            IReadOnlyList<CharacterActor> players = _driver.Characters.Ordered;
            Assert.That(players.Count, Is.EqualTo(2), "This check needs both players.");
            foreach (CharacterActor player in players)
            {
                int id = player.PlayerId.Value;
                var puppet = player.GetComponentInChildren<BattleBomb.Presentation.Characters.HeroPuppet>();
                Assert.That(puppet, Is.Not.Null, $"Player {id} has no puppet.");
                Transform head = puppet.transform.Find("Lean/Root/Neck/hero-head-neutral");
                Transform torso = puppet.transform.Find("Lean/Root/hero-torso-default");
                Assert.That(head, Is.Not.Null, $"Player {id}'s puppet has no head card on its neck.");
                Assert.That(torso, Is.Not.Null, $"Player {id}'s puppet has no torso card.");

                float headOverTorso = head.lossyScale.y / torso.lossyScale.y;
                Assert.That(headOverTorso, Is.LessThan(DrawnHeadOverTorso * 0.9f),
                    $"Player {id}'s head is drawn {headOverTorso / DrawnHeadOverTorso:P0} of its drawing's size against the body.");

                Vector3 pivot = head.TransformPoint(new Vector3(HeadPivotX - 0.5f, HeadPivotY - 0.5f, 0f));
                Vector3 neck = head.parent.position;
                Assert.That(Vector2.Distance(new Vector2(pivot.x, pivot.y), new Vector2(neck.x, neck.y)), Is.LessThan(0.002f),
                    $"Player {id}'s head has slid off the neck it should sit on.");
            }
        }

        [UnityTest]
        public IEnumerator A_swing_draws_its_trail_out_to_the_reach_the_simulation_hits_with()
        {
            yield return Steps(4);
            yield return SwingAndCheckTrail(_host, () => _hostInput.Set(Vector2.zero, CommandButtons.Light),
                () => _hostInput.Release());
            yield return SwingAndCheckTrail(_guestBody, () => _guest.Held = CommandButtons.Light,
                () => _guest.Held = CommandButtons.None);
        }

        private IEnumerator SwingAndCheckTrail(CharacterActor player, System.Action press, System.Action release)
        {
            int id = player.PlayerId.Value;
            var trail = player.GetComponentInChildren<BattleBomb.Presentation.Effects.SlashTrail>();
            Assert.That(trail, Is.Not.Null, $"Player {id} has no sword trail.");
            Assert.That(trail.Showing, Is.False, $"Player {id}'s trail shows before they swing.");

            press();
            yield return Until(() => player.CombatPhase == BattleBomb.Core.Combat.AttackPhase.Active,
                $"Player {id} never swung");
            release();
            float reach = player.CurrentAttack.ReachX;
            yield return Until(() => player.CombatPhase != BattleBomb.Core.Combat.AttackPhase.Active,
                $"Player {id}'s swing never ended");

            Assert.That(trail.Showing, Is.True, $"Player {id} swung and no trail was drawn.");
            Assert.That(trail.ShownReach, Is.EqualTo(reach).Within(0.05f),
                $"Player {id}'s trail does not reach where their hit does.");
            Bounds drawn = trail.GetComponent<Renderer>().bounds;
            float drawnReach = player.Facing == BattleBomb.Core.Movement.Facing.Left
                ? player.Position.x - drawn.min.x
                : drawn.max.x - player.Position.x;
            Assert.That(drawnReach, Is.EqualTo(reach).Within(0.1f),
                $"Player {id}'s trail is culled by bounds that stop short of its reach.");
            yield return Steps(30);
            Assert.That(trail.Showing, Is.False, $"Player {id}'s trail never faded.");
        }

        /// <summary>
        /// A light is a level sweep and a heavy an overhead chop (Michael, 2026-12-11): the light's trail is a wide,
        /// low crescent at chest height, clear of the floor, and the heavy's a tall half-moon, far taller for its width
        /// than the same player's light, for the player at the host's keyboard and the one playing over the wire alike.
        /// </summary>
        [UnityTest]
        public IEnumerator A_lights_trail_is_flat_and_a_heavys_is_tall()
        {
            var hostLight = new float[1];
            var guestLight = new float[1];
            yield return Steps(4);
            yield return SwingAndMeasureTrail(_host, b => _hostInput.Set(Vector2.zero, b), () => _hostInput.Release(),
                CommandButtons.Light, hostLight);
            yield return SwingAndMeasureTrail(_guestBody, b => _guest.Held = b, () => _guest.Held = CommandButtons.None,
                CommandButtons.Light, guestLight);
            yield return SwingAndMeasureTrail(_host, b => _hostInput.Set(Vector2.zero, b), () => _hostInput.Release(),
                CommandButtons.Heavy, hostLight);
            yield return SwingAndMeasureTrail(_guestBody, b => _guest.Held = b, () => _guest.Held = CommandButtons.None,
                CommandButtons.Heavy, guestLight);
        }

        private IEnumerator SwingAndMeasureTrail(CharacterActor player, System.Action<CommandButtons> hold,
            System.Action release, CommandButtons button, float[] lightTrail)
        {
            int id = player.PlayerId.Value;
            bool light = button == CommandButtons.Light;
            var trail = player.GetComponentInChildren<BattleBomb.Presentation.Effects.SlashTrail>();
            yield return Until(() => !trail.Showing && player.CombatPhase == BattleBomb.Core.Combat.AttackPhase.Ready,
                $"Player {id} never settled before swinging");

            hold(button);
            yield return Steps(3);
            if (!light)
            {
                release();
            }

            yield return Until(() => player.CombatPhase == BattleBomb.Core.Combat.AttackPhase.Active,
                $"Player {id} never swung");
            release();
            yield return Until(() => player.CombatPhase != BattleBomb.Core.Combat.AttackPhase.Active,
                $"Player {id}'s swing never ended");
            yield return Steps(2);

            Assert.That(trail.Showing, Is.True, $"Player {id} swung and no trail was drawn.");
            Bounds drawn = trail.GetComponent<Renderer>().bounds;
            float tallOverWide = drawn.size.y / drawn.size.x;
            if (light)
            {
                Assert.That(tallOverWide, Is.LessThan(0.35f),
                    $"Player {id}'s light drew a trail {tallOverWide:F2} as tall as it is wide, not a flat sweep.");
                Assert.That(drawn.min.y, Is.GreaterThan(player.Position.y + 0.1f),
                    $"Player {id}'s light sweeps down to the floor, not at chest height.");
                lightTrail[0] = tallOverWide;
            }
            else
            {
                Assert.That(tallOverWide, Is.GreaterThan(0.6f),
                    $"Player {id}'s heavy drew a trail only {tallOverWide:F2} as tall as it is wide, not a tall chop.");
                Assert.That(tallOverWide, Is.GreaterThan(3f * lightTrail[0]),
                    $"Player {id}'s heavy drew a trail {tallOverWide:F2} as tall as it is wide against the light's "
                    + $"{lightTrail[0]:F2}: the same stroke as the light, only slower.");
            }
        }

        [UnityTest]
        public IEnumerator Fires_line_erupts_out_to_the_reach_the_simulation_hits_with()
        {
            yield return Steps(4);
            yield return CastAndCheckFireLine(_host, () => _hostInput.Set(Vector2.zero, CommandButtons.Magic),
                () => _hostInput.Release());
            yield return CastAndCheckFireLine(_guestBody, () => _guest.Held = CommandButtons.Magic,
                () => _guest.Held = CommandButtons.None);
        }

        private IEnumerator CastAndCheckFireLine(CharacterActor player, System.Action press, System.Action release)
        {
            int id = player.PlayerId.Value;
            var tells = Object.FindAnyObjectByType<BattleBomb.Presentation.Characters.CastTell>();
            Assert.That(tells, Is.Not.Null, "The scene has no cast tells.");
            var line = tells.GetComponentInChildren<BattleBomb.Presentation.Effects.LineEruptionFx>();
            Assert.That(line != null && line.Draws(player.Element), Is.True, $"Nothing draws Player {id}'s fire line.");
            ParticleSystem tongues = line.transform.Find("Tongues").GetComponent<ParticleSystem>();
            tongues.Clear();

            press();
            yield return Until(() => player.CastInHand == BattleBomb.Core.Combat.MagicCastKind.Splash,
                $"Player {id} never began their cast");
            float firstWindup = player.WindupFraction;
            float lastWindup = firstWindup;
            yield return Until(() =>
            {
                if (player.CombatPhase == BattleBomb.Core.Combat.AttackPhase.Startup)
                {
                    lastWindup = player.WindupFraction;
                }

                return player.ActiveCast == BattleBomb.Core.Combat.MagicCastKind.Splash;
            }, $"Player {id}'s cast was never released");
            release();
            float reach = player.CurrentCastTuning.ReachX;
            float from = player.Position.x;
            float facing = player.Facing == BattleBomb.Core.Movement.Facing.Left ? -1f : 1f;
            Assert.That(firstWindup, Is.LessThan(0.25f), $"Player {id}'s windup did not start at its beginning.");
            Assert.That(lastWindup, Is.GreaterThan(0.75f), $"Player {id}'s windup never neared its release.");

            float released = Time.time;
            Vector3 feet = player.Position;
            ParticleSystem burst = line.transform.Find("Burst")?.GetComponent<ParticleSystem>();
            ParticleSystem embers = line.transform.Find("Embers").GetComponent<ParticleSystem>();
            var drawn = new ParticleSystem.Particle[tongues.main.maxParticles];
            int most = 0;
            float nearest = float.MaxValue;
            float furthest = float.MinValue;
            float firstFlame = -1f;
            float lastFlame = -1f;
            float shortest = float.MaxValue;
            float longest = 0f;
            bool burstInHand = false;
            for (int guard = 0; guard < LoadFrameCeiling && Time.time - released < 0.6f; guard++)
            {
                yield return null;
                float since = Time.time - released;
                int alive = tongues.GetParticles(drawn);
                most = Mathf.Max(most, alive);
                for (int i = 0; i < alive; i++)
                {
                    float forward = (drawn[i].position.x - from) * facing;
                    nearest = Mathf.Min(nearest, forward);
                    furthest = Mathf.Max(furthest, forward);
                    shortest = Mathf.Min(shortest, drawn[i].startLifetime);
                    longest = Mathf.Max(longest, drawn[i].startLifetime);
                }

                if (alive > 0 && firstFlame < 0f)
                {
                    firstFlame = since;
                }

                if (lastFlame < 0f && furthest >= reach - 0.5f)
                {
                    lastFlame = since;
                }

                foreach (ParticleSystem.Particle flash in burst != null ? Alive(burst) : new List<ParticleSystem.Particle>())
                {
                    float up = flash.position.y - feet.y;
                    float ahead = (flash.position.x - feet.x) * facing;
                    burstInHand |= since < 0.2f && up > 0.4f && up < 1.4f && ahead > -0.1f && ahead < 1f;
                }
            }

            List<ParticleSystem.Particle> sparks = Alive(embers);
            int rising = sparks.FindAll(spark => spark.totalVelocity.y > 0f).Count;
            var wrong = new List<string>();
            if (tells.GetComponentsInChildren<MeshRenderer>().Length > 0)
            {
                wrong.Add($"Player {id}'s fire line was drawn as the placeholder box as well.");
            }

            if (most < 5)
            {
                wrong.Add($"Player {id}'s line erupted only {most} tongues.");
            }

            if (nearest <= 0f)
            {
                wrong.Add($"Player {id}'s line erupted behind them.");
            }

            if (furthest < reach - 0.5f || furthest > reach)
            {
                wrong.Add($"Player {id}'s line ends {furthest:F2} out; their cast hits to {reach:F2}.");
            }

            if (lastFlame - firstFlame < 0.2f || lastFlame - firstFlame > 0.4f)
            {
                wrong.Add($"Player {id}'s line ran out to its end in {lastFlame - firstFlame:F2} s, not as a wave over a quarter second.");
            }

            if (shortest < 0.599f || longest > 0.801f)
            {
                wrong.Add($"Player {id}'s flames each live {shortest:F2}–{longest:F2} s, not 0.6–0.8.");
            }

            if (sparks.Count < 4)
            {
                wrong.Add($"Player {id}'s line has only {sparks.Count} embers in the air while it burns.");
            }

            if (rising < Mathf.CeilToInt(0.75f * sparks.Count))
            {
                wrong.Add($"Only {rising} of the {sparks.Count} embers over Player {id}'s burning line are rising.");
            }

            if (!burstInHand)
            {
                wrong.Add($"Nothing burst from Player {id}'s hand as the fire left it.");
            }

            Assert.That(wrong, Is.Empty, string.Join(" ", wrong));
            yield return Steps(90);
        }

        /// <summary>
        /// A burning flame is alive (Michael, 2026-12-11): with the line held still, its flames are
        /// drawn differently from one moment to the next, cycling their drawings and swaying.
        /// </summary>
        [UnityTest]
        public IEnumerator A_burning_flame_keeps_changing_while_the_line_holds_still()
        {
            yield return Steps(4);
            var tells = Object.FindAnyObjectByType<BattleBomb.Presentation.Characters.CastTell>();
            var line = tells.GetComponentInChildren<BattleBomb.Presentation.Effects.LineEruptionFx>();
            ParticleSystem tongues = line.transform.Find("Tongues").GetComponent<ParticleSystem>();
            tongues.Clear();
            _hostInput.Set(Vector2.zero, CommandButtons.Magic);
            yield return Until(() => _host.ActiveCast == BattleBomb.Core.Combat.MagicCastKind.Splash,
                "The host's cast was never released");
            _hostInput.Release();
            yield return Steps(24);
            Assert.That(tongues.particleCount, Is.GreaterThanOrEqualTo(5), "The host's line is not burning.");

            tongues.Pause();
            try
            {
                Transform eye = Camera.main.transform;
                Vector3 at = eye.position;
                Quaternion facing = eye.rotation;
                Color[] before = DrawAlone(tongues, at, facing);
                float from = Time.time;
                yield return UntilFrames(() => Time.time - from >= 0.09f, "Time stood still");
                Color[] after = DrawAlone(tongues, at, facing);

                int drawn = 0;
                int changed = 0;
                for (int i = 0; i < before.Length; i++)
                {
                    if (Mathf.Max(before[i].maxColorComponent, after[i].maxColorComponent) < 0.1f)
                    {
                        continue;
                    }

                    drawn++;
                    Color gap = before[i] - after[i];
                    if (Mathf.Abs(gap.r) + Mathf.Abs(gap.g) + Mathf.Abs(gap.b) > 0.3f)
                    {
                        changed++;
                    }
                }

                Assert.That(drawn, Is.GreaterThan(800), "The host's flames cover almost nothing.");
                Assert.That(changed, Is.GreaterThan(drawn / 4),
                    $"Only {changed} of the {drawn} pixels the flames cover changed in 0.09 s: they are drawn as stills.");
            }
            finally
            {
                tongues.Play();
            }

            yield return Steps(60);
        }

        [UnityTest]
        public IEnumerator Ices_wave_runs_spikes_along_the_ground_to_its_hit_and_bursts_there()
        {
            yield return Steps(4);
            TrainingDummy dummy = null;
            foreach (TrainingDummy candidate in Object.FindObjectsByType<TrainingDummy>(FindObjectsInactive.Exclude))
            {
                if (dummy == null || Mathf.Abs(candidate.Position.x - 11f) < Mathf.Abs(dummy.Position.x - 11f))
                {
                    dummy = candidate;
                }
            }

            Assert.That(dummy, Is.Not.Null, "Stage one has no dummy for the wave to hit.");
            var made = new List<CharacterDefinition> { Wear(_host, "Ice"), Wear(_guestBody, "Ice") };
            try
            {
                yield return CastAndCheckIceWave(_host, _guestBody, dummy,
                    () => _hostInput.Set(Vector2.zero, CommandButtons.Magic), () => _hostInput.Release(), true);
                yield return CastAndCheckIceWave(_guestBody, _host, dummy,
                    () => _guest.Held = CommandButtons.Magic, () => _guest.Held = CommandButtons.None, false);
            }
            finally
            {
                foreach (CharacterDefinition definition in made)
                {
                    Object.Destroy(definition);
                }
            }
        }

        /// <summary>One player casts Ice's bolt at a dummy five and a half units down their lane, and the
        /// wave is checked beat by beat: spikes behind the edge, growing toward the dummy, with smaller
        /// ones fanned at the sides and no ball drawn; at the hit a cluster that builds up in stages, pale
        /// cracks that spread out from the hit, and chunks; then the melt into shards and the snow that
        /// lingers.</summary>
        private IEnumerator CastAndCheckIceWave(CharacterActor caster, CharacterActor other, TrainingDummy dummy,
            System.Action press, System.Action release, bool lookAtCrack)
        {
            int id = caster.PlayerId.Value;
            var wave = Object.FindAnyObjectByType<BattleBomb.Presentation.Effects.SpikeWaveFx>();
            Assert.That(wave, Is.Not.Null, "The scene has nothing to draw Ice's wave with.");
            Assert.That(wave.Draws(caster.Element), Is.True, $"Nothing draws Player {id}'s ice wave.");
            var tells = Object.FindAnyObjectByType<BattleBomb.Presentation.Characters.CastTell>();
            var balls = Object.FindAnyObjectByType<BattleBomb.Presentation.Enemies.ProjectileVisuals>();
            foreach (ParticleSystem part in wave.GetComponentsInChildren<ParticleSystem>())
            {
                part.Clear();
            }

            float lane = dummy.Position.z;
            Place(caster, new Vector3(dummy.Position.x - 5.5f, 0f, lane));
            Place(other, new Vector3(dummy.Position.x - 7f, 0f, lane + 3f));
            yield return Steps(2);
            Assert.That(caster.Facing, Is.EqualTo(BattleBomb.Core.Movement.Facing.Right), $"Player {id} is not facing the dummy.");

            HitEvent? landed = null;
            void Record(HitEvent hit)
            {
                if (hit.Attacker == caster && hit.Target == dummy)
                {
                    landed = hit;
                }
            }

            _driver.HitLanded += Record;
            try
            {
                press();
                yield return Until(() => BoltOf(caster) != null, $"Player {id}'s cast never loosed its bolt");
                release();
                float from = caster.Position.x;
                Assert.That(tells.GetComponentsInChildren<MeshRenderer>(), Is.Empty,
                    $"Player {id}'s ice cast was drawn as the placeholder box as well.");

                var spikes = new List<ParticleSystem.Particle>();
                int mostSides = 0;
                for (int guard = 0; guard < FrameCeiling && landed == null && BoltOf(caster) != null; guard++)
                {
                    Assert.That(System.Array.Exists(balls.GetComponentsInChildren<MeshRenderer>(), drawn => drawn.name.StartsWith("Bolt")),
                        Is.False, $"Player {id}'s ice bolt was drawn as a ball as well as a wave.");
                    ProjectileState bolt = BoltOf(caster).Value;
                    float edge = bolt.Position.x + bolt.Velocity.x * _driver.Alpha * _driver.StepDuration;
                    spikes = Alive(Part(wave, "Spikes"));
                    foreach (ParticleSystem.Particle spike in spikes)
                    {
                        Assert.That(spike.position.y, Is.EqualTo(0f).Within(0.05f), $"Player {id}'s spike is not on the ground.");
                        Assert.That(spike.position.z, Is.EqualTo(lane).Within(0.6f), $"Player {id}'s spike left their lane.");
                        Assert.That(spike.position.x, Is.InRange(from - 0.1f, edge + 0.3f),
                            $"Player {id}'s spike at {spike.position.x:F2} is not between them ({from:F2}) and the edge ({edge:F2}).");
                    }

                    mostSides = Mathf.Max(mostSides, Alive(Part(wave, "SideSpikes")).Count);
                    yield return null;
                }

                yield return Until(() => landed != null, $"Player {id}'s bolt never hit the dummy");
                Assert.That(spikes.Count, Is.GreaterThanOrEqualTo(5), $"Player {id}'s wave popped only {spikes.Count} spikes.");
                Assert.That(mostSides, Is.GreaterThanOrEqualTo(2), $"Player {id}'s wave fanned only {mostSides} side spikes.");
                spikes.Sort((a, b) => a.position.x.CompareTo(b.position.x));
                Assert.That(spikes[spikes.Count - 1].startSize3D.y, Is.GreaterThan(1.5f * spikes[0].startSize3D.y),
                    $"Player {id}'s spikes do not grow toward the dummy: {spikes[0].startSize3D.y:F2} by them, {spikes[spikes.Count - 1].startSize3D.y:F2} by the dummy.");

                float hitX = landed.Value.Position.x;
                yield return Steps(3);
                Assert.That(Alive(Part(wave, "Cluster")).Exists(c => Mathf.Abs(c.position.x - hitX) < 0.6f), Is.True,
                    $"Player {id}'s wave burst no cluster at its hit.");
                Assert.That(Alive(Part(wave, "Cracks")).Exists(c => Mathf.Abs(c.position.x - hitX) < 0.8f && c.position.y < 0.05f), Is.True,
                    $"Player {id}'s wave cracked no ground at its hit.");
                Assert.That(Alive(Part(wave, "Chunks")).Count, Is.GreaterThanOrEqualTo(3), $"Player {id}'s hit kicked up no chunks.");

                ParticleSystem cracks = Part(wave, "Cracks");
                Transform eye = Camera.main.transform;
                Vector3 at = eye.position;
                Quaternion facing = eye.rotation;
                int crackEarly = lookAtCrack ? Covered(DrawAlone(cracks, at, facing)) : 0;
                int crackLate = -1;
                int firstClusters = Alive(Part(wave, "Cluster")).Count;
                int mostClusters = firstClusters;
                int mostShards = 0;
                int mostSnow = 0;
                for (int step = 0; step < 90; step += 3)
                {
                    yield return Steps(3);
                    mostClusters = Mathf.Max(mostClusters, Alive(Part(wave, "Cluster")).Count);
                    mostShards = Mathf.Max(mostShards, Alive(Part(wave, "Shards")).Count);
                    mostSnow = Mathf.Max(mostSnow, Alive(Part(wave, "Snow")).Count);
                    if (lookAtCrack && crackLate < 0 && step >= 27)
                    {
                        crackLate = Covered(DrawAlone(cracks, at, facing));
                    }
                }

                var wrong = new List<string>();
                if (mostShards < 3)
                {
                    wrong.Add($"Player {id}'s spikes never broke into shards.");
                }

                if (mostSnow < 3)
                {
                    wrong.Add($"No snow lingered after Player {id}'s wave.");
                }

                if (firstClusters >= mostClusters || mostClusters < 3)
                {
                    wrong.Add($"Player {id}'s cluster stood {firstClusters} piece(s) just after the hit and {mostClusters} at most: it did not build up in stages.");
                }

                if (lookAtCrack && crackLate <= 400)
                {
                    wrong.Add($"Player {id}'s crack covers almost nothing.");
                }

                if (lookAtCrack && crackEarly >= crackLate / 5)
                {
                    wrong.Add($"Player {id}'s crack covered {crackEarly} pixels just after the hit and {crackLate} later: it appeared rather than spreading out from the hit.");
                }

                Assert.That(wrong, Is.Empty, string.Join(" ", wrong));
                yield return Steps(150);
                foreach (ParticleSystem part in wave.GetComponentsInChildren<ParticleSystem>())
                {
                    Assert.That(part.particleCount, Is.Zero, $"Player {id}'s wave left {part.name} behind for good.");
                }
            }
            finally
            {
                _driver.HitLanded -= Record;
            }
        }

        [UnityTest]
        public IEnumerator Earths_wall_erupts_out_to_the_reach_and_crumbles_into_dust() => CastBothWays("Earth", CastAndCheckEarthWall);

        [UnityTest]
        public IEnumerator Airs_gust_sweeps_out_to_the_reach_and_lifts_skyward() => CastBothWays("Air", CastAndCheckAirGust);

        /// <summary>The host casts wearing <paramref name="element"/> facing right, then the guest's body turns and
        /// casts it facing left; <paramref name="check"/> watches each cast.</summary>
        private IEnumerator CastBothWays(string element, System.Func<CharacterActor, System.Action, System.Action, IEnumerator> check)
        {
            yield return Steps(4);
            var made = new List<CharacterDefinition> { Wear(_host, element), Wear(_guestBody, element) };
            try
            {
                yield return check(_host, () => _hostInput.Set(Vector2.zero, CommandButtons.Magic), () => _hostInput.Release());
                _guest.Move = Vector2.left;
                yield return Steps(8);
                _guest.Move = Vector2.zero;
                yield return Steps(4);
                Assert.That(_guestBody.Facing, Is.EqualTo(BattleBomb.Core.Movement.Facing.Left),
                    "The guest's body never turned to cast the other way.");
                yield return check(_guestBody, () => _guest.Held = CommandButtons.Magic, () => _guest.Held = CommandButtons.None);
            }
            finally
            {
                foreach (CharacterDefinition definition in made)
                {
                    Object.Destroy(definition);
                }
            }
        }

        /// <summary>One drawn piece of a signature, from the frame it appears to the frame it goes: where it first is
        /// along the caster's way, across the lane and above their feet, and its drawn height first, at most and last.</summary>
        private sealed class Piece
        {
            public float Born;
            public float Gone;
            public float Forward;
            public float Furthest;
            public float Depth;
            public float Floor;
            public float Height;
            public float Size;
            public float Width;
            public float First;
            public float Most;
            public float Last;
        }

        /// <summary>What one signature cast drew.</summary>
        private sealed class Cast
        {
            public int Id;
            public float Reach;
            public int Kicked;
            public int Falling;
            public int MostLingering;
            public bool Lingered;
            public readonly Dictionary<string, Dictionary<uint, Piece>> Pieces = new Dictionary<string, Dictionary<uint, Piece>>();
            public readonly List<string> Wrong = new List<string>();

            public List<Piece> Of(params string[] names)
            {
                var all = new List<Piece>();
                foreach (string name in names)
                {
                    all.AddRange(Pieces[name].Values);
                }

                return all;
            }
        }

        /// <summary>One player casts their signature, watched until all of it has gone: every <paramref name="tracked"/>
        /// piece as it moves and grows; the <paramref name="debris"/> kicked up within <paramref name="kickedWithin"/>
        /// seconds and how much of it ever falls; whether <paramref name="lingers"/> stays after the tracked pieces have
        /// gone. Every signature must burst from the hand, draw no placeholder box and leave nothing behind.</summary>
        private IEnumerator WatchSignature(Cast cast, CharacterActor player, System.Action press, System.Action release,
            string[] tracked, string debris, float kickedWithin, string lingers)
        {
            int id = cast.Id = player.PlayerId.Value;
            var tells = Object.FindAnyObjectByType<BattleBomb.Presentation.Characters.CastTell>();
            Assert.That(tells, Is.Not.Null, "The scene has no cast tells.");
            var fx = System.Array.Find(tells.GetComponentsInChildren<BattleBomb.Presentation.Effects.SignatureFx>(),
                each => each.Draws(player.Element));
            Assert.That(fx, Is.Not.Null, $"Nothing draws Player {id}'s signature cast.");
            foreach (ParticleSystem part in fx.GetComponentsInChildren<ParticleSystem>())
            {
                part.Clear();
            }

            press();
            yield return Until(() => player.ActiveCast == BattleBomb.Core.Combat.MagicCastKind.Splash,
                $"Player {id}'s cast was never released");
            release();
            float released = Time.time;
            cast.Reach = player.CurrentCastTuning.ReachX;
            Vector3 feet = player.Position;
            float facing = player.Facing == BattleBomb.Core.Movement.Facing.Left ? -1f : 1f;
            foreach (string name in tracked)
            {
                cast.Pieces[name] = new Dictionary<uint, Piece>();
            }

            bool burstInHand = false;
            for (int guard = 0; guard < LoadFrameCeiling && Time.time - released < 2.5f; guard++)
            {
                yield return null;
                float since = Time.time - released;
                int drawn = 0;
                foreach (string name in tracked)
                {
                    ParticleSystem system = Part(fx, name);
                    foreach (ParticleSystem.Particle particle in Alive(system))
                    {
                        drawn++;
                        float forward = (particle.position.x - feet.x) * facing;
                        float size = particle.GetCurrentSize3D(system).y;
                        if (!cast.Pieces[name].TryGetValue(particle.randomSeed, out Piece piece))
                        {
                            piece = cast.Pieces[name][particle.randomSeed] = new Piece
                            {
                                Born = since,
                                Forward = forward,
                                Furthest = forward,
                                Depth = particle.position.z - feet.z,
                                Floor = particle.position.y - feet.y,
                                Size = particle.startSize,
                                Width = particle.startSize3D.x * facing,
                                First = size,
                            };
                        }

                        piece.Gone = since;
                        piece.Furthest = Mathf.Max(piece.Furthest, forward);
                        piece.Height = particle.position.y - feet.y;
                        piece.Most = Mathf.Max(piece.Most, size);
                        piece.Last = size;
                    }
                }

                List<ParticleSystem.Particle> thrown = Alive(Part(fx, debris));
                if (since < kickedWithin)
                {
                    cast.Kicked = Mathf.Max(cast.Kicked, thrown.Count);
                }

                cast.Falling = Mathf.Max(cast.Falling, thrown.FindAll(each => each.totalVelocity.y < 0f).Count);
                int left = Part(fx, lingers).particleCount;
                cast.MostLingering = Mathf.Max(cast.MostLingering, left);
                cast.Lingered |= drawn == 0 && cast.Pieces[tracked[0]].Count > 0 && left > 0;
                foreach (ParticleSystem.Particle flash in Alive(Part(fx, "Burst")))
                {
                    float above = flash.position.y - feet.y;
                    float ahead = (flash.position.x - feet.x) * facing;
                    burstInHand |= since < 0.2f && above > 0.4f && above < 1.4f && ahead > -0.1f && ahead < 1f;
                }
            }

            if (tells.GetComponentsInChildren<MeshRenderer>().Length > 0)
            {
                cast.Wrong.Add($"Player {id}'s {fx.name} was drawn as the placeholder box as well.");
            }

            if (!burstInHand)
            {
                cast.Wrong.Add($"Nothing burst from Player {id}'s hand as their {fx.name} left it.");
            }

            foreach (ParticleSystem part in fx.GetComponentsInChildren<ParticleSystem>())
            {
                if (part.particleCount > 0)
                {
                    cast.Wrong.Add($"Player {id}'s {fx.name} left {part.name} behind for good.");
                }
            }
        }

        /// <summary>One player casts Earth's wall, checked beat by beat: chips burst from the hand; rocks erupt out of
        /// the floor from the caster out to the cast's reach, growing toward it, up to a crest of pillars taller than
        /// any rock, with smaller rocks fanned out in front; pebbles are kicked up and fall; then every piece
        /// crumbles back into the floor, and pale dust lingers after the wall is gone.</summary>
        private IEnumerator CastAndCheckEarthWall(CharacterActor player, System.Action press, System.Action release)
        {
            var cast = new Cast();
            yield return WatchSignature(cast, player, press, release, new[] { "Rocks", "Crest", "Spire", "SideRocks" },
                "Pebbles", 0.35f, "Dust");
            int id = cast.Id;
            float reach = cast.Reach;
            List<string> wrong = cast.Wrong;
            List<Piece> rocks = cast.Of("Rocks");
            List<Piece> crest = cast.Of("Crest", "Spire");
            List<Piece> sides = cast.Of("SideRocks");
            List<Piece> wallPieces = cast.Of("Rocks", "Crest", "Spire");
            int crests = cast.Pieces["Crest"].Count;
            int spires = cast.Pieces["Spire"].Count;
            if (rocks.Count < 4 || crests < 1 || spires < 1 || sides.Count < 2)
            {
                wrong.Add($"Player {id}'s wall stood {rocks.Count} rocks, {crests} crest, {spires} spire and {sides.Count} side rocks.");
            }
            else
            {
                rocks.Sort((a, b) => a.Forward.CompareTo(b.Forward));
                float furthest = float.MinValue;
                float firstRock = float.MaxValue;
                float lastPiece = float.MinValue;
                float tallestRock = 0f;
                float smallestRock = float.MaxValue;
                foreach (Piece rock in rocks)
                {
                    tallestRock = Mathf.Max(tallestRock, rock.Most);
                    smallestRock = Mathf.Min(smallestRock, rock.Size);
                    firstRock = Mathf.Min(firstRock, rock.Born);
                }

                foreach (Piece piece in wallPieces)
                {
                    furthest = Mathf.Max(furthest, piece.Forward);
                    lastPiece = Mathf.Max(lastPiece, piece.Born);
                    if (piece.Forward <= 0f)
                    {
                        wrong.Add($"Player {id}'s wall stood a piece behind them.");
                    }

                    if (Mathf.Abs(piece.Floor) > 0.05f)
                    {
                        wrong.Add($"Player {id}'s wall stood a piece {piece.Floor:F2} off the floor.");
                    }

                    if (piece.First > 0.6f * piece.Most)
                    {
                        wrong.Add($"Player {id}'s wall piece appeared {piece.First:F2} tall of its {piece.Most:F2}: it did not erupt from the floor.");
                    }

                    if (piece.Last > 0.5f * piece.Most)
                    {
                        wrong.Add($"Player {id}'s wall piece was still {piece.Last:F2} tall of its {piece.Most:F2} when it went: it did not crumble.");
                    }

                    if (piece.Gone - piece.Born < 0.5f || piece.Gone - piece.Born > 1f)
                    {
                        wrong.Add($"Player {id}'s wall piece stood {piece.Gone - piece.Born:F2} s, not 0.5-1.");
                    }
                }

                if (furthest < reach - 0.6f || furthest > reach)
                {
                    wrong.Add($"Player {id}'s wall ends {furthest:F2} out; their cast hits to {reach:F2}.");
                }

                if (lastPiece - firstRock > 0.2f || rocks[0].Born > crest[0].Born)
                {
                    wrong.Add($"Player {id}'s wall rose from {firstRock:F2} s to {lastPiece:F2} s, not out from them at once.");
                }

                if (rocks[rocks.Count - 1].Size < 1.3f * rocks[0].Size)
                {
                    wrong.Add($"Player {id}'s rocks do not grow toward the reach: {rocks[0].Size:F2} by them, {rocks[rocks.Count - 1].Size:F2} out there.");
                }

                if (crest.Exists(piece => piece.Most <= tallestRock))
                {
                    wrong.Add($"Player {id}'s crest is no taller than their tallest rock ({tallestRock:F2}).");
                }

                float line = rocks[0].Depth;
                if (sides.FindAll(side => Mathf.Abs(side.Depth - line) >= 0.2f && side.Size < smallestRock).Count < 2)
                {
                    wrong.Add($"Player {id}'s side rocks are not smaller rocks fanned out in front of the wall.");
                }
            }

            if (cast.Kicked < 4)
            {
                wrong.Add($"Player {id}'s wall kicked up only {cast.Kicked} pebbles as it rose.");
            }

            if (cast.Falling < 3)
            {
                wrong.Add($"At most {cast.Falling} of Player {id}'s pebbles were ever falling.");
            }

            if (cast.MostLingering < 4 || !cast.Lingered)
            {
                wrong.Add($"Player {id}'s wall raised {cast.MostLingering} dust puffs at most, and {(cast.Lingered ? "some" : "none")} lingered after it.");
            }

            Assert.That(wrong, Is.Empty, string.Join(" ", wrong));
            yield return Steps(30);
        }

        /// <summary>One player casts Air's gust, checked beat by beat: wind bursts from the hand; swooshes set off from
        /// the caster within a beat and sweep out along the lane to the cast's reach, each later one bigger, curling up
        /// as they go; speed lines streak past in front; at the reach a spiral and a crescent rise skyward; leaves are
        /// kicked up and flutter down after the gust has gone. Every piece is drawn facing the caster's way.</summary>
        private IEnumerator CastAndCheckAirGust(CharacterActor player, System.Action press, System.Action release)
        {
            var cast = new Cast();
            string[] tracked = { "Swooshes", "Lines", "Spiral", "Crescent" };
            yield return WatchSignature(cast, player, press, release, tracked, "Leaves", 0.4f, "Leaves");
            int id = cast.Id;
            float reach = cast.Reach;
            List<string> wrong = cast.Wrong;
            foreach (string name in tracked)
            {
                if (cast.Of(name).Exists(piece => piece.Width < 0f))
                {
                    wrong.Add($"Player {id}'s {name} were drawn facing away from their cast.");
                }
            }

            List<Piece> swooshes = cast.Of("Swooshes");
            List<Piece> lift = cast.Of("Spiral", "Crescent");
            List<Piece> lines = cast.Of("Lines");
            int spirals = cast.Pieces["Spiral"].Count;
            int crescents = cast.Pieces["Crescent"].Count;
            if (swooshes.Count < 4 || spirals < 1 || crescents < 1 || lines.Count < 2)
            {
                wrong.Add($"Player {id}'s gust blew {swooshes.Count} swooshes, {lines.Count} speed lines, {spirals} spiral and {crescents} crescent.");
            }
            else
            {
                swooshes.Sort((a, b) => a.Born.CompareTo(b.Born));
                float nearest = float.MaxValue;
                float furthest = float.MinValue;
                foreach (Piece swoosh in swooshes)
                {
                    nearest = Mathf.Min(nearest, swoosh.Forward);
                    furthest = Mathf.Max(furthest, swoosh.Furthest);
                    if (swoosh.Furthest - swoosh.Forward < 0.5f)
                    {
                        wrong.Add($"Player {id}'s swoosh moved {swoosh.Furthest - swoosh.Forward:F2} forward: it did not sweep.");
                    }

                    if (swoosh.Height < swoosh.Floor + 0.1f)
                    {
                        wrong.Add($"Player {id}'s swoosh went from {swoosh.Floor:F2} to {swoosh.Height:F2} high: it did not curl up.");
                    }
                }

                if (nearest < 0f || nearest > 1f)
                {
                    wrong.Add($"Player {id}'s gust set off {nearest:F2} ahead of them, not from their hand.");
                }

                if (swooshes[swooshes.Count - 1].Born > 0.15f)
                {
                    wrong.Add($"Player {id}'s last swoosh set off {swooshes[swooshes.Count - 1].Born:F2} s after the cast, not at once.");
                }

                if (furthest < reach - 0.6f || furthest > reach + 0.3f)
                {
                    wrong.Add($"Player {id}'s gust sweeps {furthest:F2} out; their cast hits to {reach:F2}.");
                }

                if (Mathf.Abs(swooshes[swooshes.Count - 1].Width) < 1.3f * Mathf.Abs(swooshes[0].Width))
                {
                    wrong.Add($"Player {id}'s swooshes do not grow: {Mathf.Abs(swooshes[0].Width):F2} first, "
                        + $"{Mathf.Abs(swooshes[swooshes.Count - 1].Width):F2} last.");
                }

                foreach (Piece rising in lift)
                {
                    if (rising.Forward < reach - 0.8f || rising.Forward > reach + 0.3f)
                    {
                        wrong.Add($"Player {id}'s lift rose {rising.Forward:F2} out; their cast hits to {reach:F2}.");
                    }

                    if (rising.Height < rising.Floor + 0.4f)
                    {
                        wrong.Add($"Player {id}'s lift went from {rising.Floor:F2} to {rising.Height:F2} high: it did not rise skyward.");
                    }
                }

                float lane = swooshes[0].Depth;
                if (lines.FindAll(line => line.Depth < lane - 0.1f && line.Furthest - line.Forward > 0.8f).Count < 2)
                {
                    wrong.Add($"Player {id}'s speed lines did not streak past in front of the gust.");
                }
            }

            if (cast.Kicked < 4)
            {
                wrong.Add($"Player {id}'s gust kicked up only {cast.Kicked} leaves.");
            }

            if (cast.Falling < 3)
            {
                wrong.Add($"At most {cast.Falling} of Player {id}'s leaves were ever falling.");
            }

            if (!cast.Lingered)
            {
                wrong.Add($"No leaves of Player {id}'s gust lingered after it.");
            }

            Assert.That(wrong, Is.Empty, string.Join(" ", wrong));
            yield return Steps(30);
        }

        /// <summary>A copy of the player's character whose element is the one named, worn from now on.</summary>
        internal static CharacterDefinition Wear(CharacterActor player, string element)
        {
            const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
            var worn = (CharacterDefinition)typeof(CharacterActor).GetField("_definition", Hidden).GetValue(player);
            ElementDefinition wanted = System.Array.Find(
                Resources.FindObjectsOfTypeAll<ElementDefinition>(), candidate => candidate.name == element);
            Assert.That(wanted, Is.Not.Null, $"{element}'s element is not loaded.");
            CharacterDefinition copy = Object.Instantiate(worn);
            typeof(CharacterDefinition).GetField("_element", Hidden).SetValue(copy, wanted);
            typeof(CharacterActor).GetMethod("SetDefinition", Hidden).Invoke(player, new object[] { copy });
            Assert.That(player.Element, Is.EqualTo(wanted.Id), $"The player did not take {element} on.");
            return copy;
        }

        private static void Place(CharacterActor player, Vector3 at) =>
            typeof(CharacterActor).GetMethod("PlaceAt", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(player, new object[] { at });

        private ProjectileState? BoltOf(CharacterActor caster)
        {
            foreach (ProjectileState projectile in _driver.Projectiles)
            {
                if (projectile.OwnerPlayerId == caster.PlayerId.Value && projectile.Element == caster.Element)
                {
                    return projectile;
                }
            }

            return null;
        }

        private const int Alone = 31;

        /// <summary>One effect drawn alone, against black, from a view held fixed, so only the effect can change.</summary>
        private static Color[] DrawAlone(Component part, Vector3 at, Quaternion facing)
        {
            const int Width = 960;
            const int Height = 540;
            int layer = part.gameObject.layer;
            var eye = new GameObject("Drawn alone");
            RenderTexture target = RenderTexture.GetTemporary(Width, Height, 24);
            RenderTexture before = RenderTexture.active;
            var read = new Texture2D(Width, Height, TextureFormat.RGBA32, false);
            try
            {
                part.gameObject.layer = Alone;
                Camera view = eye.AddComponent<Camera>();
                view.CopyFrom(Camera.main);
                view.transform.SetPositionAndRotation(at, facing);
                view.cullingMask = 1 << Alone;
                view.clearFlags = CameraClearFlags.SolidColor;
                view.backgroundColor = Color.black;
                view.targetTexture = target;
                view.Render();
                view.targetTexture = null;
                RenderTexture.active = target;
                read.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
                read.Apply();
                return read.GetPixels();
            }
            finally
            {
                part.gameObject.layer = layer;
                RenderTexture.active = before;
                RenderTexture.ReleaseTemporary(target);
                Object.Destroy(read);
                Object.Destroy(eye);
            }
        }

        private static int Covered(Color[] pixels)
        {
            int covered = 0;
            foreach (Color pixel in pixels)
            {
                if (pixel.maxColorComponent > 0.1f)
                {
                    covered++;
                }
            }

            return covered;
        }

        private static ParticleSystem Part(Component wave, string name)
        {
            Transform part = wave.transform.Find(name);
            Assert.That(part, Is.Not.Null, $"{wave.name} has no {name}.");
            return part.GetComponent<ParticleSystem>();
        }

        private static List<ParticleSystem.Particle> Alive(ParticleSystem system)
        {
            var buffer = new ParticleSystem.Particle[system.main.maxParticles];
            int alive = system.GetParticles(buffer);
            var particles = new List<ParticleSystem.Particle>(alive);
            for (int i = 0; i < alive; i++)
            {
                particles.Add(buffer[i]);
            }

            return particles;
        }

        [UnityTest]
        public IEnumerator A_remote_player_two_walks_the_fixture_chapter_to_its_end()
        {
            yield return PushBothRight(() => _runner.StageIndex == 1, 5000, "stage two, through the airlock");
            yield return PushBothRight(() => _runner.Phase == StagePhase.Complete, 5000, "the end of the chapter");

            Assert.That(_guest.LoadRequests, Is.EqualTo(new[] { 0, 1 }),
                "The guest was not asked to stream exactly the chapter's two stages.");
            Assert.That(_guest.Received.Exists(m => new NetReader(m).ReadByte() == (byte)NetMessageKind.HandOver), Is.True,
                "The guest was never told about the hand-over.");
            Assert.That(_driver.Characters.Ordered.Count, Is.EqualTo(2), "Player 2 did not finish the chapter with the host.");
        }

        private static bool SceneIsLoaded(string name)
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene scene = SceneManager.GetSceneAt(i);
                if (scene.name == name && scene.isLoaded)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Both players push right — the host by script, the guest over the wire — until done,
        /// or the step budget runs out (null <paramref name="what"/> means running out is the point).</summary>
        private IEnumerator PushBothRight(System.Func<bool> done, int steps, string what)
        {
            _guest.Move = Vector2.right;
            _hostInput.Set(Vector2.right, CommandButtons.None);
            int deadline = _driver.Frame + steps;
            for (int guard = 0; guard < FrameCeiling && _driver.Frame < deadline; guard++)
            {
                if (done())
                {
                    break;
                }

                yield return null;
            }

            _guest.Move = Vector2.zero;
            _hostInput.Release();
            if (what != null && !done())
            {
                Assert.Fail($"Pushing right never reached {what} (host x={_host.Position.x:F2}, guest x={_guestBody.Position.x:F2}).");
            }
        }

        private List<int> PickupIdsOnTheHost()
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

        private List<int> RemovedDropIds()
        {
            var ids = new List<int>();
            foreach (ReplicatedEvent e in AllEvents())
            {
                if (e.Kind == ReplicatedEventKind.DropRemoved)
                {
                    ids.Add(e.Drop.NetId);
                }
            }

            return ids;
        }

        private WorldSnapshot LatestSnapshot()
        {
            for (int i = _guest.Received.Count - 1; i >= 0; i--)
            {
                var reader = new NetReader(_guest.Received[i]);
                if ((NetMessageKind)reader.ReadByte() == NetMessageKind.Snapshot)
                {
                    var snapshot = new WorldSnapshot();
                    SnapshotCodec.Read(reader, snapshot);
                    return snapshot;
                }
            }

            return null;
        }

        private List<ReplicatedEvent> AllEvents()
        {
            var all = new List<ReplicatedEvent>();
            var batch = new List<ReplicatedEvent>();
            foreach (byte[] message in _guest.Received)
            {
                var reader = new NetReader(message);
                if ((NetMessageKind)reader.ReadByte() == NetMessageKind.Events)
                {
                    EventCodec.Read(reader, _driver.ItemSpecs, batch);
                    all.AddRange(batch);
                }
            }

            return all;
        }

        private IEnumerator WalkHostTo(Vector3 target)
        {
            int deadline = _driver.Frame + PatienceSteps;
            for (int guard = 0; guard < FrameCeiling && _driver.Frame < deadline; guard++)
            {
                Vector3 to = target - _host.Position;
                to.y = 0f;
                if (to.magnitude <= 0.3f)
                {
                    _hostInput.Release();
                    yield return Steps(2);
                    yield break;
                }

                _hostInput.Set(new Vector2(Mathf.Clamp(to.x, -1f, 1f), Mathf.Clamp(to.z, -1f, 1f)), CommandButtons.None);
                yield return null;
            }

            _hostInput.Release();
            Assert.Fail($"The host never reached {target} — stopped {Vector3.Distance(target, _host.Position):F2} away.");
        }

        private IEnumerator Steps(int steps)
        {
            int target = _driver.Frame + steps;
            for (int guard = 0; guard < FrameCeiling && _driver.Frame < target; guard++)
            {
                yield return null;
            }
        }

        private IEnumerator Until(System.Func<bool> condition, string failure)
        {
            int deadline = _driver.Frame + PatienceSteps;
            for (int guard = 0; guard < FrameCeiling && _driver.Frame < deadline; guard++)
            {
                if (condition())
                {
                    yield break;
                }

                yield return null;
            }

            Assert.Fail($"{failure} (waited {PatienceSteps} steps).");
        }

        private static IEnumerator UntilFrames(System.Func<bool> condition, string failure)
        {
            for (int guard = 0; guard < LoadFrameCeiling; guard++)
            {
                if (condition())
                {
                    yield break;
                }

                yield return null;
            }

            Assert.Fail($"{failure} (waited {LoadFrameCeiling} frames).");
        }
    }

    /// <summary>The host's first step waits for the guest (HANDOFF-M8 planning decision 10).</summary>
    public sealed class OnlineLaunchHoldSmokeTests
    {
        [UnityTest]
        public IEnumerator The_host_holds_its_first_step_until_the_guest_has_loaded()
        {
            GameSession stale = GameSession.Find();
            if (stale != null)
            {
                Object.Destroy(stale.gameObject);
                yield return null;
            }

            GameSession session = GameSession.FindOrCreate();
            session.Store = new MemorySaveStore();
            session.SaveName = "online-hold";
            SceneManager.LoadScene("Frontend", LoadSceneMode.Single);
            yield return null;
            yield return null;

            LoopbackTransport.CreatePair(out LoopbackTransport hostSide, out LoopbackTransport guestSide);
            NetSession net = NetSession.FindOrCreate();
            net.Host(hostSide);
            HeadlessGuest guest = HeadlessGuest.Join(guestSide);
            guest.AutoReady = false;
            try
            {
                for (int i = 0; i < 300 && !(net.IsConnected && guest.IsWelcomed); i++)
                {
                    yield return null;
                }

                FrontendFlow flow = Object.FindAnyObjectByType<FrontendFlow>();
                for (int i = 0; i < 300 && !flow.State.IsReady(1); i++)
                {
                    yield return null;
                }

                flow.State.Confirm(0);
                flow.State.Confirm(0);
                flow.State.Launch(flow.Selection.CanLaunch);
                for (int i = 0; i < 1500 && SceneManager.GetActiveScene().name != "Gameplay"; i++)
                {
                    yield return null;
                }

                var driver = Object.FindAnyObjectByType<SimulationDriver>();
                var runner = Object.FindAnyObjectByType<StageRunner>();
                for (int i = 0; i < 1500 && !runner.IsStageLoaded; i++)
                {
                    yield return null;
                }

                int menuSteps = 0;
                void CountMenuStep() => menuSteps++;
                driver.MenuStepped += CountMenuStep;
                for (int i = 0; i < 120; i++)
                {
                    yield return null;
                }

                driver.MenuStepped -= CountMenuStep;
                Assert.That(driver.Frame, Is.Zero, "The host started the run without its guest.");
                Assert.That(menuSteps, Is.GreaterThan(0),
                    "The hold froze the host's menus too: a guest that never loads would leave no way out.");
                Assert.That(guest.LoadRequests, Does.Contain(0), "The guest was never asked to load the launch stage.");

                guest.Ready(0);
                for (int i = 0; i < 600 && driver.Frame <= 10; i++)
                {
                    yield return null;
                }

                Assert.That(driver.Frame, Is.GreaterThan(10), "The guest reported ready and the host never started.");

                RemoteCommandSource remote = Object.FindAnyObjectByType<RemoteCommandSource>();
                Assert.That(remote, Is.Not.Null);
                Assert.That(remote.Stream.Buffered, Is.LessThanOrEqualTo(NetProtocol.InputBufferMax),
                    "What the guest sent during the hold is being replayed at double speed.");
            }
            finally
            {
                Object.Destroy(guest.gameObject);
                Object.Destroy(GameSession.FindOrCreate().gameObject);
            }
        }
    }
}
