using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BattleBomb.Core.Chapters;
using BattleBomb.Core.Combat;
using BattleBomb.Core.Items;
using BattleBomb.Core.Movement;
using BattleBomb.Core.Net;
using BattleBomb.Core.Players;
using BattleBomb.Core.Progression;
using BattleBomb.Core.Saves;
using BattleBomb.Core.Stats;
using BattleBomb.Gameplay.Characters;
using BattleBomb.Gameplay.Items;
using BattleBomb.Gameplay.Net;
using BattleBomb.Gameplay.Players;
using BattleBomb.Gameplay.Session;
using BattleBomb.Gameplay.Simulation;
using BattleBomb.Gameplay.World;
using BattleBomb.Platform.Net;
using BattleBomb.UI.Combat;
using BattleBomb.UI.Frontend;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace BattleBomb.Tests.PlayMode
{
    /// <summary>
    /// D59's joins and D61's leaving: the lobby at character select from both sides, a couch
    /// pair turning a guest away with a reason, and dropping in at a checkpoint room and
    /// leaving. Host sides use the headless guest over the loopback; guest sides a recording.
    /// </summary>
    public sealed class OnlineJoinSmokeTests : SmokeFixture
    {
        private HeadlessGuest _guest;

        [UnitySetUp]
        public IEnumerator OpenTheFrontDoor()
        {
            NetSession.FriendsTransport = null;
            yield return OpenFrontDoor("online-join");
        }

        [TearDown]
        public void ForgetTheFriends() => NetSession.FriendsTransport = null;

        [UnityTest]
        public IEnumerator The_host_launches_only_once_its_guest_is_ready_and_the_guest_plays_their_own_pick()
        {
            NetSession net = HostOverLoopback(out LoopbackTransport guestSide);
            _guest = HeadlessGuest.Join(guestSide);
            _guest.AutoPick = false;
            FrontendFlow flow = Object.FindAnyObjectByType<FrontendFlow>();
            yield return UntilFrames(() => flow.State.IsRemote(1), "the guest never took Player 2's slot");

            flow.State.Confirm(0);
            flow.State.Confirm(0);
            yield return null;
            yield return null;
            Assert.That(flow.State.Screen, Is.EqualTo(FrontendScreen.Characters), "The host moved on without its guest.");
            yield return UntilFrames(() => _guest.HostLobby.HasValue && _guest.HostLobby.Value.HostReady,
                "the guest never heard the host was ready");

            _guest.SendPick(0, true, null);
            yield return UntilFrames(() => net.GuestPick == 1 && flow.State.PickOf(1) == 1, "the guest who asked for the host's hero was not moved on");
            yield return RealSeconds(0.1f);
            Assert.That((net.GuestReady, flow.State.Screen), Is.EqualTo((false, FrontendScreen.Characters)), "A guest readied on the host's hero.");

            ScriptedCommandSource hands = new GameObject("Hands").AddComponent<ScriptedCommandSource>();
            hands.Bind(0);
            Object.FindAnyObjectByType<CommandSampler>().Players.Register(hands);
            _guest.SendPick(3, true, null);
            for (int i = 0; i < 24; i++)
            {
                hands.Set(Vector2.zero, i % 2 == 0 ? CommandButtons.Confirm : CommandButtons.None);
                yield return null;
            }

            hands.Release();
            Assert.That(flow.State.Screen, Is.EqualTo(FrontendScreen.Chapters), "The guest's ready never moved the host on, or a mashed A launched whatever chapter was there.");
            yield return Launch(flow);

            yield return UntilFrames(() => _guest.Launch.HasValue, "the guest was never told which run to load");
            Assert.That(_guest.Launch.Value.RosterPicks[1], Is.EqualTo(3), "The launch did not seat the guest's own pick.");
            Assert.That(GameSession.Find().Characters[1], Is.Null, "The guest's hero entered the host's session.");
            Assert.That(net.GuestReady, Is.True);
            yield return UntilFrames(() => Object.FindAnyObjectByType<SimulationDriver>().Characters.Ordered.Count == 2, "the guest's knight never stood up");
            Assert.That(Object.FindAnyObjectByType<SimulationDriver>().Characters.Ordered[1].Definition, Is.EqualTo(GameSession.Find().Roster[3]),
                "The host draws the guest as somebody else.");
        }

        [UnityTest]
        public IEnumerator A_couch_pair_turns_a_guest_away_and_both_sides_keep_the_reason()
        {
            FrontendFlow flow = Object.FindAnyObjectByType<FrontendFlow>();
            flow.State.Confirm(0);
            flow.State.Confirm(1);
            Assert.That(flow.State.IsJoined(1), Is.True);

            NetSession net = HostOverLoopback(out LoopbackTransport guestSide);
            yield return null;
            yield return null;
            _guest = HeadlessGuest.Join(guestSide);
            yield return UntilFrames(() => _guest.Refusal != null, "the full game never turned the guest away");

            Assert.That(_guest.Refusal, Does.Contain("full"));
            yield return UntilFrames(() => net.Peer.IsNone, "the refused guest's connection never closed");
            yield return null;
            Assert.That(net.Status, Does.Contain("Refused"), "The host's reason was overwritten when the guest closed.");
            Assert.That(net.IsConnected, Is.False);
            Assert.That(Object.FindAnyObjectByType<NetBanner>().Line, Does.Contain("could not join").And.Contain("full"), "The host never saw that a friend was turned away.");
        }

        [UnityTest]
        public IEnumerator The_guests_front_door_is_a_lobby_that_sends_its_pick_and_can_leave()
        {
            var playback = new PlaybackTransport(new System.Collections.Generic.List<(int Frame, byte[] Payload)>());
            NetSession net = NetSession.FindOrCreate();
            SeatAssignment seats = GameSession.Find().Seats;
            seats.Follow(FrontendScreen.Characters, false, 5, SeatAssignment.NoDevice);
            net.Join(playback, "playback");

            // A click in the frame the join lands, before the front door has looked at the role, is the lobby's too.
            foreach (UnityEngine.UI.Button button in Object.FindObjectsByType<UnityEngine.UI.Button>(FindObjectsInactive.Exclude))
            {
                button.onClick.Invoke();
            }

            FrontendFlow flow = Object.FindAnyObjectByType<FrontendFlow>();
            yield return UntilFrames(() => flow.Lobby != null && net.IsConnected, "the guest's front door never became a lobby");
            yield return null;
            PhoneSizes.AssertOn("Frontend Canvas");
            Assert.That(seats.Owns(0, 9), Is.True, "The lobby hears only the device its player came to character select on.");

            flow.Lobby.Confirm();
            yield return null;
            yield return null;
            List<LobbyPick> picks = Read(playback.Sent, NetMessageKind.LobbyPick, LobbyCodec.ReadPick);
            Assert.That(picks, Is.Not.Empty, "The guest's lobby sent the host nothing.");
            LobbyPick sent = picks.Last();
            Assert.That(sent.Ready, Is.True);
            Assert.That(sent.Brought, Is.Not.Null, "A ready guest brought nothing of its own save.");
            Assert.That(flow.State.Screen, Is.EqualTo(FrontendScreen.Title), "The guest's own front door moved while it was a guest.");

            var host = new NetWriter();
            LobbyCodec.WriteLobby(host, new LobbyState(FrontendScreen.Characters, sent.RosterIndex, false, false));
            playback.Deliver(host.ToArray());
            yield return null;
            yield return null;
            LobbyPick moved = Read(playback.Sent, NetMessageKind.LobbyPick, LobbyCodec.ReadPick).Last();
            Assert.That((moved.RosterIndex, moved.Ready), Is.EqualTo((sent.RosterIndex + 1, false)), "The host had that hero, and the guest kept it.");
            Assert.That(GameObject.Find("Taken"), Is.Not.Null);
            PhoneSizes.AssertOn("Frontend Canvas");

            ScriptedCommandSource hands = new GameObject("Hands").AddComponent<ScriptedCommandSource>();
            hands.Bind(0);
            Object.FindAnyObjectByType<CommandSampler>().Players.Register(hands);
            foreach (bool isReady in new[] { false, true })
            {
                host = new NetWriter();
                LobbyCodec.WriteLobby(host, new LobbyState(FrontendScreen.Launching, sent.RosterIndex, true, true));
                playback.Deliver(host.ToArray());
                yield return null;
                yield return null;
                Assert.That(HudSays("Frontend Canvas", isReady ? "The host is playing. You will join at the next checkpoint room." : "The host is playing. Press Ready to join at the next checkpoint room."), Is.True,
                    "The guest is not told what they wait for.");
                flow.Lobby.Confirm();
            }

            yield return RealSeconds(0.8f);
            foreach (FrontendScreen screen in new[] { FrontendScreen.Crawl, FrontendScreen.Launching })
            {
                host = new NetWriter();
                LobbyCodec.WriteLobby(host, new LobbyState(screen, sent.RosterIndex, true, false));
                playback.Deliver(host.ToArray());
                yield return null;
                yield return null;
                Assert.That((GameObject.Find("Crawl") != null, GameObject.Find("Back") != null), Is.EqualTo((screen == FrontendScreen.Crawl, screen != FrontendScreen.Crawl)),
                    "The guest did not read along with the host, or could skip it for them.");
                if (GameObject.Find("Passage") is { } words)
                {
                    var room = new Vector3[4];
                    var skip = new Vector3[4];
                    ((RectTransform)words.transform).GetWorldCorners(room);
                    GameObject.Find("Frontend Canvas").GetComponentsInChildren<RectTransform>(true).First(each => each.name == "Back" && each.parent.Find("Primary") != null).GetWorldCorners(skip);
                    Assert.That(room[0].x, Is.GreaterThan(skip[3].x), "The words run into the button that skips them.");
                }

                hands.Set(Vector2.zero, CommandButtons.Back);
                yield return null;
                yield return null;
                hands.Release();
                yield return null;
                Assert.That(flow.Lobby.Ready, Is.EqualTo(screen == FrontendScreen.Crawl), "Back while the host reads threw both out of the start, or it does nothing after.");
                PhoneSizes.AssertOn("Frontend Canvas");
            }

            // A second game taken while this lobby is open starts one of its own.
            var second = new PlaybackTransport(new List<(int Frame, byte[] Payload)>());
            net.Join(second, "second");
            yield return UntilFrames(() => Read(second.Sent, NetMessageKind.LobbyPick, LobbyCodec.ReadPick).Count > 0, "the second host was never told who came");
            hands.Set(Vector2.zero, CommandButtons.Back);
            yield return null;
            yield return null;
            hands.Release();
            Assert.That(net.Role, Is.EqualTo(NetRole.Guest), "A Back pressed as they came in took them out again.");

            flow.Lobby.Back();
            yield return UntilFrames(() => net.Role == NetRole.Offline, "Back from not-ready never left the game");
            yield return null;
            Assert.That(flow.Lobby, Is.Null, "The lobby outlived the connection.");
        }

        /// <summary>Leaving, or losing the host, in the frame the host's launch lands: the guest's own front door, never the host's
        /// run played alone.</summary>
        [UnityTest]
        public IEnumerator A_guest_gone_as_the_launch_lands_is_back_at_its_own_front_door([Values] bool leaves)
        {
            GameSession session = GameSession.Find();
            var couch = (Gameplay.Data.CharacterDefinition[])session.Characters.Clone();
            var playback = new PlaybackTransport(new List<(int Frame, byte[] Payload)>());
            NetSession net = NetSession.FindOrCreate();
            net.Join(playback, "playback");
            FrontendFlow flow = Object.FindAnyObjectByType<FrontendFlow>();
            yield return UntilFrames(() => flow.Lobby != null && net.IsConnected, "the guest's front door never became a lobby");
            yield return null;

            bool isLaunched = false;
            void Go()
            {
                isLaunched = true;
                if (leaves)
                {
                    flow.Lobby.Back();
                }
                else
                {
                    playback.Disconnect(default);
                }
            }

            session.Entering += Go;
            playback.Deliver(Recording(new (int, byte[])[0])[0].Payload);
            yield return UntilFrames(() => isLaunched, "the launch never landed");
            session.Entering -= Go;
            for (int i = 0; i < 10; i++)
            {
                yield return null;
            }

            Assert.That((SceneManager.GetActiveScene().name, net.Role), Is.EqualTo((NetSession.FrontendScene, NetRole.Offline)));
            Assert.That(session.Characters, Is.EqualTo(couch), "The host's heroes sat down on this machine's couch.");
            Assert.That(GameObject.Find("Loading Screen"), Is.Null, "The loading screen never went.");
        }

        [UnityTest]
        public IEnumerator A_second_match_waits_for_the_guests_fresh_pick()
        {
            // D61: after a match the guest's front door sends its pick again, from the save that match wrote. A launch
            // before it arrives would restore the guest from what it brought into the match before — and its next
            // autosave would write that over everything it earned since.
            NetSession net = HostOverLoopback(out LoopbackTransport guestSide);
            _guest = HeadlessGuest.Join(guestSide);
            FrontendFlow flow = Object.FindAnyObjectByType<FrontendFlow>();
            yield return UntilFrames(() => flow.State.IsReady(1), "the guest never readied in the lobby");
            flow.State.Confirm(0);
            flow.State.Confirm(0);
            yield return UntilFrames(() => flow.State.Screen == FrontendScreen.Chapters, "the host never reached its chapters");
            flow.State.Launch(flow.Selection.CanLaunch);
            yield return UntilFrames(() => _guest.Launch.HasValue, "the guest was never told which run to load");
            yield return UntilFrames(() => SceneManager.GetActiveScene().name == "Gameplay", "the machine never loaded");
            yield return null;

            // The host goes back to its chapters mid-run: the match ends for both.
            SceneManager.LoadScene("Frontend", LoadSceneMode.Single);
            yield return UntilFrames(() => _guest.SessionEnded, "the guest was never told the match ended");
            yield return UntilFrames(() => (flow = Object.FindAnyObjectByType<FrontendFlow>()) != null
                && flow.State.Screen == FrontendScreen.Chapters, "the host never came back to its chapters");
            yield return null;
            yield return null;

            Assert.That(flow.State.IsReady(1), Is.False, "The guest still stood ready with the save it brought into the last match.");
            flow.State.Launch(flow.Selection.CanLaunch);
            Assert.That(flow.State.Screen, Is.EqualTo(FrontendScreen.Chapters), "The host launched again before the guest's fresh pick arrived.");

            _guest.SendPick(1, true, SaveMapper.Participant(new Inventory().Sack, new Wallet(250),
                new CharacterState(ElementId.None, XpLedger.Fresh, new Inventory()), withSack: true));
            yield return UntilFrames(() => flow.State.IsReady(1), "the guest's fresh pick never readied it");
            Assert.That(net.GuestBrought.Coins, Is.EqualTo(250), "The next match would restore the guest from an old save.");
        }

        [UnityTest]
        public IEnumerator A_guest_who_readies_mid_run_waits_for_a_checkpoint_room_and_stands_up_there()
        {
            NetSession net = HostOverLoopback(out LoopbackTransport guestSide);
            yield return LaunchTheHost(players: 1);
            ItemInstance knife = _driver.RollDebugItem(7, 2.2f);
            _driver.SpawnDebugDrop(_host.Position + new Vector3(2f, 0f, 0f), knife);
            int dropId = _driver.Pickups[_driver.Pickups.Count - 1].NetId;

            _guest = HeadlessGuest.Join(guestSide);
            yield return UntilFrames(() => net.GuestReady, "the guest never readied");
            yield return Steps(60);
            Assert.That(_guest.Launch.HasValue, Is.False, "The guest was sent the run mid-fight; it must wait for a checkpoint room.");
            Assert.That(_driver.Characters.Ordered.Count, Is.EqualTo(1));

            yield return PushRight(() => _runner.Phase == StagePhase.AtCheckpoint, "the first checkpoint room");
            yield return Until(() => _driver.Characters.Ordered.Count == 2, "the guest never stood up in the room");

            Assert.That(_guest.Launch.HasValue, Is.True);
            Assert.That(_guest.Launch.Value.DropIn, Is.True, "The guest was not told it is dropping into a run already going.");
            LoadStageMessage launchStage = _guest.LoadMessages.Find(load => load.IsLaunch);
            Assert.That(launchStage.Placed, Is.True, "The late guest's launch stage was not placed where the host's is.");

            CharacterActor guestBody = _driver.Characters.Ordered[1];
            Assert.That(guestBody.PlayerId, Is.EqualTo(PlayerId.Two));
            Assert.That(_driver.Players.TryGet(PlayerId.Two, out IPlayerCommandSource source) && source is RemoteCommandSource, Is.True,
                "The late guest's body answers to something other than the wire.");
            Assert.That(Mathf.Abs(guestBody.Position.x - _host.Position.x), Is.LessThan(8f), "The guest stood up somewhere other than the host's room.");
            Assert.That(_driver.IsOnline, Is.True);

            yield return Steps(4);
            Assert.That(EventsIn(_guest.Received).Any(e => e.Kind == ReplicatedEventKind.DropSpawned && e.Drop.NetId == dropId), Is.True, "The drop already on the ground was never announced to the late guest.");
        }

        /// <summary>A guest who drops in past the pit was not there to see its gate fall, and is told that it lies there.</summary>
        [UnityTest]
        public IEnumerator A_guest_dropping_in_past_the_pit_is_told_its_gate_lies_flat()
        {
            HostOverLoopback(out LoopbackTransport guestSide);
            GameSession.Find().Progress.SetResume("chapter-1", 2, 1);
            yield return LaunchTheHost(players: 1, ChapterOne);
            yield return Steps(10);
            WorldInteractable shop = Object.FindObjectsByType<WorldInteractable>().Where(each => each.Kind == InteractionKind.Shopkeeper)
                .OrderBy(each => Vector3.Distance(each.Position, _host.Position)).First();
            Place(_host, shop.Position);
            yield return Steps(2);
            _guest = HeadlessGuest.Join(guestSide);
            yield return Until(() => _driver.Characters.Ordered.Count == 2, "the guest never stood up in the room past the pit");
            yield return Steps(4);
            Assert.That(string.Join(", ", EventsIn(_guest.Received).Where(each => each.Kind == ReplicatedEventKind.BeatCue).Select(each => $"{each.Cue.Who} {each.Cue.Kind} {each.Cue.Value}")),
                Is.EqualTo("1 Appear 100, 1 Pose 1"));
            Assert.That(EventsIn(_guest.Received).Where(each => each.Kind == ReplicatedEventKind.Spoke).Select(each => ShopkeeperLines[each.Cue.Value]),
                Is.EqualTo(new[] { shop.Says }), "The late guest does not hear what the shopkeeper is saying.");
        }

        /// <summary>The king's scene in the castle: the guest is told every part of it, the ground shakes, the king leaves twice the knight he
        /// was, the crown is lost behind him, and only then do the minions come. The way out stays shut until they are beaten.</summary>
        [UnityTest]
        public IEnumerator The_king_leaves_the_minions_come_and_the_guest_is_told_it_all()
        {
            HostOverLoopback(out LoopbackTransport guestSide);
            _guest = HeadlessGuest.Join(guestSide);
            GameSession.Find().Progress.SetResume("chapter-1", 0, 1);
            yield return LaunchTheHost(players: 2, ChapterOne);
            Place(_host, new Vector3(51f, 0f, 0f));
            Place(_driver.Characters.Ordered[1], new Vector3(50f, 0f, 1f));
            yield return Until(() => _runner.Run.ArenaIndex == 2, "the hall never began");
            _runner.SpawnsEnabled = true;

            var seen = new HashSet<string>();
            int soonest = int.MaxValue;
            void Look(int frame)
            {
                foreach (StagePerformer one in _runner.Performers)
                {
                    seen.Add($"{one.name.Replace("StandIn", string.Empty).Replace("(Clone)", string.Empty)} {one.Pose}{(one.IsQuaking ? " quake" : string.Empty)}");
                }

                soonest = _runner.Run.Alive > 0 ? Mathf.Min(soonest, _runner.Performers.Count(each => each.name.Contains("King"))) : soonest;
            }

            _driver.Stepped += Look;
            yield return Until(() => _runner.Run.Alive > 0, "the minions never came");
            yield return Steps(120);
            _driver.Stepped -= Look;
            Assert.That(seen, Is.SupersetOf(new[] { "King 0", "King 1", "FrontWall 0 quake", "FrontWall 1", "King 2", "Butler 0", "Butler 1", "Butler 2", "AlienThief 3" }));
            Assert.That(soonest, Is.Zero, "The minions came while the king was still there.");
            Assert.That(EventsIn(_guest.Received).Count(each => each.Kind == ReplicatedEventKind.BeatCue), Is.EqualTo(_runner.Run.Spec.Arenas[2].Beats.Sum(beat => beat.Cues.Length)));
            Assert.That(_runner.Phase, Is.EqualTo((StagePhase?)StagePhase.Fighting));
            yield return Until(() =>
            {
                foreach (EnemyActor minion in Object.FindObjectsByType<EnemyActor>())
                {
                    Beat(minion);
                }

                return _runner.Phase == StagePhase.GateOpen;
            }, "beating the minions did not open the way out");
        }

        /// <summary>Once the champion is beaten the alien comes back, slips, and runs behind a wall of swollen slimes. Neither knight ever
        /// gets near it, the camera shows it, the guest is told all of it, and the chapter ends there: but not over Balon's Sword.</summary>
        [UnityTest]
        public IEnumerator The_alien_gets_away_behind_a_purple_wall_and_the_chapter_ends_on_that_but_waits_for_the_sword()
        {
            HostOverLoopback(out LoopbackTransport guestSide);
            _guest = HeadlessGuest.Join(guestSide);
            GameSession.Find().Progress.SetResume("chapter-1", 3, 0);
            yield return LaunchTheHost(players: 2, ChapterOne);
            _runner.SpawnsEnabled = true;
            CharacterActor guestBody = _driver.Characters.Ordered[1];
            Place(_host, new Vector3(14f, 0f, 0f));
            Place(guestBody, new Vector3(12f, 0f, 1f));
            yield return Until(() => Object.FindAnyObjectByType<EnemyActor>() != null, "the champion never came");
            yield return Steps(200);
            Assert.That((_runner.Performers.Count, _runner.Performers.Count(each => each.name.StartsWith("CrowdBe"))), Is.EqualTo((12, 12)), "The crowd made no ring, or the alien came before he was beaten.");
            Beat(Object.FindAnyObjectByType<EnemyActor>());

            float nearest = float.PositiveInfinity;
            string poses = string.Empty;
            bool isSeen = true;
            void Look(int frame)
            {
                StagePerformer alien = _runner.Performers.FirstOrDefault(each => each.name.StartsWith("StandInAlien"));
                if (alien != null && _runner.Performers.Any(each => each.IsWatched))
                {
                    nearest = Mathf.Min(nearest, alien.Position.x - _host.Position.x);
                    poses += poses.EndsWith($"{alien.Pose}") ? "" : $"{alien.Pose}";
                    isSeen &= alien.Position.x > 60f || alien.Pose == 0 || Mathf.Abs(Camera.main.WorldToViewportPoint(alien.Position).x - 0.5f) < 0.5f;
                }
            }

            _driver.Stepped += Look;
            yield return PushRight(() => _runner.Run.Beats.IsOver, "the end of the escape");
            _driver.Stepped -= Look;
            Assert.That((poses, isSeen), Is.EqualTo(("0243", true)), "It did not stand, start, slip and run where the camera shows it.");
            Assert.That(nearest, Is.GreaterThan(8f), "A knight came near it.");
            Assert.That(_runner.Performers.Count(each => each.name.StartsWith("CrowdSneaker") && each.Pose == 1 && each.Size > 1.2f), Is.EqualTo(6), "The wall has a gap.");

            yield return Steps(30);
            Assert.That(EventsIn(_guest.Received).Count(each => each.Kind == ReplicatedEventKind.BeatCue), Is.EqualTo(_runner.Run.Spec.Arenas[1].Beats.Sum(beat => beat.Cues.Length)));
            Assert.That((_runner.Phase, _driver.Pickups.Count), Is.EqualTo(((StagePhase?)StagePhase.GateOpen, 1)), "The chapter ended with the sword still on the ground.");
            Place(guestBody, _driver.Pickups[0].Position);
            Place(_host, _driver.Pickups[0].Position);
            yield return Tap(_hostInput, Vector2.zero, CommandButtons.Light);
            yield return Until(() => _runner.Phase == StagePhase.Complete, "the chapter never ended");
            yield return null;
            Assert.That(Read(_guest.Received, NetMessageKind.Moment, SessionCodec.ReadMoment), Has.Member(MomentKind.ChapterCompleted));
        }

        [UnityTest]
        public IEnumerator A_guest_still_in_their_lobby_never_holds_the_airlock_shut()
        {
            NetSession net = HostOverLoopback(out LoopbackTransport guestSide);
            yield return LaunchTheHost(players: 1);
            _guest = HeadlessGuest.Join(guestSide);
            _guest.AutoPick = false;
            yield return UntilFrames(() => net.IsConnected, "the guest never connected");

            yield return PushRight(() => _runner.StageIndex == 1, "stage two, through the airlock");
            Assert.That(_driver.Characters.Ordered.Count, Is.EqualTo(1));
        }

        /// <summary>A guest dropping in is unseen until the host's world has them (D59). The host sends their whole bag once, as
        /// it binds them, while their own body is still hidden here: it must land in that hidden bag.</summary>
        [UnityTest]
        public IEnumerator A_guest_dropping_in_stays_unseen_until_the_hosts_world_has_them_and_keeps_its_bag()
        {
            const int Appear = Start + 80;
            yield return JoinRecording(Recording(new[]
            {
                (Appear - 1, GuestBag(1, 100, 5, level: 5)),
                (Appear + 20, GuestBag(1, 100, 6, level: 12)),
                (Appear + 30, Moment(MomentKind.CheckpointReached)),
            }, appears: Appear, dropIn: true));
            yield return UntilFrames(() => _replica.RenderFrame >= Start + 10, "the guest never started drawing");
            Assert.That(_driver.Characters.Ordered.Count, Is.EqualTo(1), "The guest's own body stood in the world before the host had it.");
            Assert.That(_replica.WaitingToAppear, Is.True);
            Assert.That(Object.FindAnyObjectByType<NetBanner>().Line, Does.Contain("checkpoint"));

            yield return UntilFrames(() => _replica.RenderFrame >= Appear + 4, "the picture never reached the guest's arrival");
            Assert.That(_driver.Characters.Ordered.Count, Is.EqualTo(2), "The guest never appeared once the host's world had them.");
            Assert.That(_driver.Characters.Ordered[1].Position.x, Is.EqualTo(2f).Within(0.05f), "The guest appeared somewhere other than where the host put them.");
            Assert.That(_replica.WaitingToAppear, Is.False);

            Assert.That(GameObject.Find("Level Up"), Is.Null, "The level they came with was cheered as a new one.");

            yield return UntilFrames(() => _replica.RenderFrame >= Appear + 50, "the picture never passed the host's checkpoint");
            Assert.That(GameObject.Find("Level Up")?.GetComponentInChildren<TextMesh>().text, Is.EqualTo("Level 12"), "The guest rose seven levels and saw nothing.");
            Assert.That(_driver.InventoryOf(1).Wallet.Balance, Is.EqualTo(100),
                "The whole copy the host sent as it bound the guest was dropped while the guest was hidden: its bag is empty.");
            Assert.That(_store.TryRead("online-join", out string text), Is.True, "The host's checkpoint never wrote the guest's save.");
            Assert.That(SaveCodec.Decode(text).Save.Coins, Is.EqualTo(100));
        }

        /// <summary>A guest dropping in loads while the host walks on (D59), so the host can hand over to a stage the guest has
        /// only just been asked to load, and may ask for it twice. It is loaded once, and the hand-over waits for it.</summary>
        [UnityTest]
        public IEnumerator A_stage_asked_for_twice_is_loaded_once_and_a_hand_over_that_lands_first_waits_for_it()
        {
            byte[] next = LoadStage(new LoadStageMessage(1, false, 200f, -1));
            yield return JoinRecording(Recording(new[]
            {
                (Start - LoadMargin, LoadStage(new LoadStageMessage(0, true, 0f, -1))),
                (Start + 20, next),
                (Start + 20, next),
                (Start + 20, Message(writer => StageCodec.WriteHandOver(writer, 1, Start + 2))),
            }, appears: int.MaxValue, dropIn: true));
            yield return UntilFrames(() => _replica.RenderFrame >= Start + 150, "the guest never drew the recording");
            Assert.That(_runner.StageIndex, Is.EqualTo(1),
                "A hand-over that landed before its stage had loaded was lost: the guest stayed on the stage behind.");
            int copies = Enumerable.Range(0, SceneManager.sceneCount).Count(i => SceneManager.GetSceneAt(i).name == "FixtureStage2");
            Assert.That(copies, Is.EqualTo(1), "A stage asked for twice stood in the world twice.");
        }

        [UnityTest]
        public IEnumerator A_couch_pair_hosting_has_no_seat_to_offer_mid_run()
        {
            // A couch Player 2 has the second seat for the whole run (D59): no friend may drop in over them, whatever the
            // front door last said.
            NetSession net = HostOverLoopback(out LoopbackTransport guestSide);
            FrontendFlow flow = Object.FindAnyObjectByType<FrontendFlow>();
            flow.State.Confirm(0);
            flow.State.Confirm(1);
            flow.State.Confirm(0);
            flow.State.Confirm(1);
            yield return UntilFrames(() => flow.State.Screen == FrontendScreen.Chapters, "the couch pair never reached the chapters");
            yield return Launch(flow);
            yield return null;
            yield return null;

            Assert.That(Object.FindAnyObjectByType<SimulationDriver>().Characters.Ordered.Count, Is.EqualTo(2),
                "The couch pair did not both launch, so the case proves nothing.");
            Assert.That(Object.FindAnyObjectByType<NetHost>(), Is.Null, "The host's half came up to bind a friend over a couch Player 2.");
            Assert.That(net.IsFull, Is.True, "A couch pair's run offered a friend a seat.");
        }

        [UnityTest]
        public IEnumerator A_guest_still_in_their_lobby_stays_ready_when_the_hosts_run_ends()
        {
            // Only a guest who played spent what they brought (D61): one still waiting in their lobby when the host's run
            // ends is still ready with it, and their front door has nothing new to send.
            NetSession net = HostOverLoopback(out LoopbackTransport guestSide);
            yield return LaunchTheHost(players: 1);
            _guest = HeadlessGuest.Join(guestSide);
            yield return UntilFrames(() => net.GuestReady, "the guest never readied");
            yield return Steps(4);

            SceneManager.LoadScene("Frontend", LoadSceneMode.Single);
            FrontendFlow flow = null;
            yield return UntilFrames(() => (flow = Object.FindAnyObjectByType<FrontendFlow>()) != null
                && flow.State.Screen == FrontendScreen.Chapters, "the host never came back to its chapters");
            yield return null;
            yield return null;

            Assert.That(net.GuestReady, Is.True, "The host un-readied a guest who never played, and their lobby will never send again.");
            Assert.That(flow.State.IsReady(1), Is.True);
        }

        [UnityTest]
        public IEnumerator A_guest_who_never_appeared_hears_nothing_of_the_chapters_end()
        {
            // A guest sent the run who has not yet stood up in it (D59) is not in the chapter the host finishes: its end must
            // not open their results, nor put the chapter's credit in their save.
            NetSession net = HostOverLoopback(out LoopbackTransport guestSide);
            yield return LaunchTheHost(players: 1);
            _guest = HeadlessGuest.Join(guestSide);
            _guest.AutoReady = false;
            yield return UntilFrames(() => net.GuestReady, "the guest never readied");

            yield return PushRight(() => _runner.StageIndex == 1, "stage two, through the airlock");
            yield return PushRight(() => _runner.Phase == StagePhase.Complete, "the end of the chapter");
            for (int i = 0; i < 10; i++)
            {
                yield return null;
            }

            Assert.That(_guest.Launch.HasValue, Is.True, "The guest was never sent the run, so the case proves nothing.");
            Assert.That(_driver.Characters.Ordered.Count, Is.EqualTo(1), "The guest was bound, so the case proves nothing.");
            Assert.That(Read(_guest.Received, NetMessageKind.Moment, SessionCodec.ReadMoment), Has.No.Member(MomentKind.ChapterCompleted),
                "A guest who never appeared was told the host finished the chapter, and would keep its credit.");
        }

        [UnityTest]
        public IEnumerator A_guest_who_changes_their_mind_as_the_run_goes_out_is_sent_back_to_their_lobby([Values] bool unreadies)
        {
            // The guest takes their ready back as the host sends them the run (D59): with nothing brought they cannot be
            // bound, so they go back to their lobby to ready again rather than wait unseen for the rest of the run.
            NetSession net = HostOverLoopback(out LoopbackTransport guestSide);
            yield return LaunchTheHost(players: 1);
            _guest = HeadlessGuest.Join(guestSide);
            _guest.AutoReady = false;
            yield return UntilFrames(() => net.GuestReady, "the guest never readied");
            yield return PushRight(() => _guest.Launch.HasValue, "the first checkpoint room");

            // Another hero, readied, counts too: their machine is loading the one the run was sent out with.
            _guest.SendPick(unreadies ? 1 : 2, !unreadies, null);
            yield return UntilFrames(() => net.GuestReady != unreadies && net.GuestPick == (unreadies ? 1 : 2), "the guest's change never reached the host");
            foreach (int stage in _guest.LoadRequests)
            {
                _guest.Ready(stage);
            }

            yield return Steps(120);
            Assert.That(_driver.Characters.Ordered.Count, Is.EqualTo(1), "A guest who took back what they brought was bound with nothing.");
            Assert.That(_guest.SessionEnded, Is.True,
                "A guest who un-readied as the run went out was left waiting unseen for a bind that cannot come.");
        }

        /// <summary>A guest who leaves takes their body and any request still queued, which must never run on whoever takes the
        /// seat next (D61); the host plays on by the solo rules, still open to a friend.</summary>
        [UnityTest]
        public IEnumerator A_guest_who_leaves_takes_everything_of_theirs_and_the_solo_rules_come_back()
        {
            NetSession net = HostOverLoopback(out LoopbackTransport guestSide);
            _guest = HeadlessGuest.Join(guestSide);
            yield return LaunchTheHost(players: 2);

            _driver.DebugDownPlayer(_driver.Characters.Ordered[1].PlayerId.Value);
            yield return UntilFrames(() => HeartsShown() == 1, "nothing showed the guest is down");
            _driver.HoldMenuPause(true);
            try
            {
                _guest.SendRequest(PlayerRequest.SetAutoSell(true).WithSequence(9));
                _guest.Leave();
                yield return UntilFrames(() => _driver.Characters.Ordered.Count == 1, "the guest's body stayed in the world after they left");
                var queue = (System.Collections.ICollection)typeof(SimulationDriver).GetField("_remoteRequests", Hidden).GetValue(_driver);
                Assert.That(queue.Count, Is.Zero, "The departed guest's request stayed queued for whoever takes the seat next.");
                Assert.That(_driver.IsOnline, Is.False);
                Assert.That(net.Role, Is.EqualTo(NetRole.Host), "The host stopped listening; a friend could not drop in again.");
                Assert.That(Object.FindAnyObjectByType<NetBanner>().Line, Does.Contain("left"), "The host was not told its guest left.");
                Assert.That(_driver.PausedForScreen, Is.True, "Alone again, a menu must pause the world as it always has (D42).");
            }
            finally
            {
                _driver.HoldMenuPause(false);
            }

            yield return Steps(5);
            Assert.That(HeartsShown(), Is.Zero, "The heart of a guest who left still beats.");
        }

        private static int HeartsShown()
        {
            GameObject hearts = GameObject.Find("Revive Canvas");
            return hearts == null ? 0 : hearts.transform.Cast<Transform>().Count(each => each.gameObject.activeSelf);
        }

        [UnityTest]
        public IEnumerator After_a_guest_leaves_another_can_drop_in()
        {
            var hostSocket = new LocalSocketTransport(0);
            NetSession net = NetSession.FindOrCreate();
            net.Host(hostSocket);
            Assert.That(net.Role, Is.EqualTo(NetRole.Host));
            string address = $"127.0.0.1:{hostSocket.BoundPort}";
            yield return LaunchTheHost(players: 1);

            _guest = HeadlessGuest.Join(new LocalSocketTransport(0), address);
            _guest.Bring = SaveMapper.Participant(new Inventory().Sack, new Wallet(0),
                new CharacterState(GameSession.Find().Roster[_guest.Pick].Element, new XpLedger(5, 0f, 0, BaseStats.Zero, 0), new Inventory()),
                withSack: true);
            yield return UntilFrames(() => net.GuestReady, "the first guest never readied");
            yield return PushRight(() => _runner.Phase == StagePhase.AtCheckpoint, "the first checkpoint room");
            yield return Until(() => _driver.Characters.Ordered.Count == 2, "the first guest never dropped in");
            Assert.That(_driver.InventoryOf(1).Level, Is.EqualTo(5), "The first guest's hero did not come back at the level they brought, so the case proves nothing.");

            _guest.Leave();
            yield return Until(() => _driver.Characters.Ordered.Count == 1, "the first guest's body stayed");
            Object.Destroy(_guest.gameObject);
            yield return null;

            _guest = HeadlessGuest.Join(new LocalSocketTransport(0), address);
            yield return UntilFrames(() => net.GuestReady, "the second guest never readied");
            yield return Until(() => _driver.Characters.Ordered.Count == 2,
                "a second guest could not drop in where the first had left (the rejoin item)");
            Assert.That(_driver.InventoryOf(1).Level, Is.EqualTo(1), "The second guest stood up at the first guest's level.");
        }

        [UnityTest]
        public IEnumerator Silence_raises_the_banner_and_a_voice_clears_it()
        {
            HostOverLoopback(out LoopbackTransport guestSide);
            _guest = HeadlessGuest.Join(guestSide);
            yield return LaunchTheHost(players: 2);
            NetBanner banner = Object.FindAnyObjectByType<NetBanner>();

            _guest.Sending = false;
            yield return Until(() => banner.Line != null && banner.Line.Contains("Connection"), "a second of silence never raised the banner");
            _guest.Sending = true;
            yield return Until(() => banner.Line == null, "the banner stayed up once the guest spoke again");
        }

        [UnityTest]
        public IEnumerator A_solo_game_opens_to_friends_by_default_and_closes_when_told()
        {
            LoopbackTransport.CreatePair(out LoopbackTransport hostSide, out LoopbackTransport unused);
            NetSession.FriendsTransport = () => hostSide;
            yield return LaunchTheHost(players: 1);

            NetSession net = GameSession.Find().Net;
            Assert.That(net, Is.Not.Null);
            Assert.That(net.Role, Is.EqualTo(NetRole.Host), "A solo game did not open to friends (D59).");

            net.OpenToFriends(false);
            Assert.That(net.Role, Is.EqualTo(NetRole.Offline), "Closing a game with nobody in it left it listening.");
            unused.Dispose();
        }

        [UnityTest]
        public IEnumerator A_couch_game_never_opens()
        {
            LoopbackTransport.CreatePair(out LoopbackTransport hostSide, out LoopbackTransport unused);
            NetSession.FriendsTransport = () => hostSide;
            FrontendFlow flow = Object.FindAnyObjectByType<FrontendFlow>();
            flow.State.Confirm(0);
            flow.State.Confirm(1);
            flow.State.Confirm(0);
            flow.State.Confirm(1);
            Assert.That(flow.State.Screen, Is.EqualTo(FrontendScreen.Chapters));
            yield return Launch(flow);

            NetSession net = GameSession.Find().Net;
            Assert.That(net == null || net.Role == NetRole.Offline, Is.True, "A couch game opened to friends; it is full (D59).");
            hostSide.Dispose();
            unused.Dispose();
        }

        [UnityTest]
        public IEnumerator A_launch_of_a_chapter_this_machine_does_not_have_says_so_on_the_title()
        {
            var playback = new PlaybackTransport(new List<(int Frame, byte[] Payload)>());
            NetSession net = NetSession.FindOrCreate();
            net.Join(playback, "playback");
            FrontendFlow flow = Object.FindAnyObjectByType<FrontendFlow>();
            yield return UntilFrames(() => flow.Lobby != null && net.IsConnected, "the guest's front door never became a lobby");
            LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("does not have"));
            playback.Deliver(Message(writer => HandshakeCodec.WriteLaunch(writer, new LaunchMessage("chapter-9", 0, 0, -1, new[] { 0, 1 }, 1, false))));
            yield return UntilFrames(() => net.Role == NetRole.Offline, "the guest stayed for a run it cannot load");
            yield return null;
            Assert.That((flow.State.Screen, flow.Ending), Is.EqualTo((FrontendScreen.Title, "Could not join your friend. This version does not have the chapter they are playing.")));
        }

        [UnityTest]
        public IEnumerator When_the_host_drops_the_guest_lands_on_its_title_told_why_and_writes_nothing()
        {
            yield return JoinRecording(Recording(new[] { (Start - LoadMargin, GuestBag(1, 40, 5)) }));
            yield return UntilFrames(() => _driver.InventoryOf(1).Inventory.Items.Count > 0, "the guest's copy of itself never arrived");

            _playback.Disconnect(default);
            yield return UntilFrames(() => SceneManager.GetActiveScene().name == "Frontend", "the guest never went home");
            yield return null;

            FrontendFlow flow = Object.FindAnyObjectByType<FrontendFlow>();
            Assert.That(flow.State.Screen, Is.EqualTo(FrontendScreen.Title));
            Assert.That(flow.Ending, Does.Contain("host"), "The guest's title never said why the game ended.");
            Assert.That(_store.Names(), Is.Empty, "The guest wrote a save on the way out; D61 says a drop costs what a crash does.");
        }

        [UnityTest]
        public IEnumerator A_guest_turned_away_or_dropped_at_its_own_front_door_reads_why_on_the_title_until_it_moves_on([Values] bool isOldVersion)
        {
            FrontendFlow flow = Object.FindAnyObjectByType<FrontendFlow>();
            flow.State.Confirm(0);
            Assert.That(flow.State.Screen, Is.Not.EqualTo(FrontendScreen.Title));
            NetSession net = NetSession.FindOrCreate();
            LoopbackTransport.CreatePair(out LoopbackTransport hostSide, out LoopbackTransport guestSide);
            hostSide.Listen();
            var playback = new PlaybackTransport(new List<(int Frame, byte[] Payload)>());
            net.Join(isOldVersion ? guestSide : (INetTransport)playback, "76561190000000002");
            Assert.That(net.Status, Does.Not.Contain("7656"), "The friend's Steam ID was put on the screen.");
            yield return UntilFrames(() => flow.Lobby != null, "the guest's front door never became a lobby");

            if (isOldVersion)
            {
                var writer = new NetWriter(256);
                HandshakeCodec.WriteRefuse(writer, HandshakeCodec.CheckHello(new HelloMessage(NetProtocol.Version, "0.1.547-old"), "0.1.549-new"));
                hostSide.Send(LoopbackTransport.GuestPeer, NetChannel.Reliable, writer.Buffer, writer.Length);
            }
            else
            {
                playback.Disconnect(default);
            }

            yield return UntilFrames(() => net.Role == NetRole.Offline, "the guest never heard");
            yield return RealSeconds(0.5f);
            Assert.That(flow.State.Screen, Is.EqualTo(FrontendScreen.Title));
            Assert.That(flow.Ending, isOldVersion ? Does.Contain("0.1.547-old").And.Contain("0.1.549-new") : Does.Contain("The host left"));

            Object.FindObjectsByType<UnityEngine.UI.Button>(FindObjectsInactive.Exclude).OrderByDescending(each => each.transform.position.y).First().onClick.Invoke();
            yield return null;
            Assert.That(flow.Ending, Is.Null, "A reason kept would turn an ordinary return from a later game into this title.");
            hostSide.Dispose();
        }

        [UnityTest]
        public IEnumerator Hosting_by_hand_opens_a_game_that_closed_left_behind()
        {
            // A couch run, or a save closed to friends, leaves "closed" behind (D59): hosting by hand from the development
            // panel opens the game rather than turning every friend away.
            NetSession net = NetSession.FindOrCreate();
            net.OpenToFriends(false);
            Assert.That(net.ClosedToFriends, Is.True, "The game never closed, so the case proves nothing.");

            net = HostOverLoopback(out LoopbackTransport guestSide);
            _guest = HeadlessGuest.Join(guestSide);
            yield return UntilFrames(() => _guest.IsWelcomed || _guest.Refusal != null, "the host never answered the guest");
            Assert.That(_guest.Refusal, Is.Null, "Hosting by hand still turned a friend away as closed.");
        }

        /// <summary>A session switched off (the development panel's "go quiet") is a pulled cable: the other side hears nothing,
        /// which its banner and its ten-second drop depend on, and what a reliable channel carries goes once it is back.</summary>
        [UnityTest]
        public IEnumerator A_session_gone_quiet_says_nothing_until_it_speaks_again()
        {
            NetSession net = HostOverLoopback(out LoopbackTransport guestSide);
            _guest = HeadlessGuest.Join(guestSide);
            yield return LaunchTheHost(players: 2);

            net.enabled = false;
            int before = _guest.Received.Count;
            try
            {
                yield return null;
                yield return null;
                before = _guest.Received.Count;
                _driver.OpenScreen(PlayerId.Two.Value, InteractionKind.Chest);
                yield return Steps(60);
                Assert.That(_guest.Received.Count, Is.EqualTo(before), "A session switched off went on sending: the other side never hears silence.");
            }
            finally
            {
                net.enabled = true;
            }

            yield return UntilFrames(() => EventsIn(_guest.Received, before).Any(e => e.Kind == ReplicatedEventKind.ScreenOpened && e.Screen.PlayerId == PlayerId.Two.Value),
                "the chest that opened in the quiet was never told once the session spoke again");
        }

        [UnityTest]
        public IEnumerator Join_local_mid_run_leaves_the_runs_save_where_it_was()
        {
            // Two editors share one save folder: a window that joins plays from a save of its own, swapped in at
            // its front door. Mid-run the save in use is this run's, and swapping it would land the run's autosaves in the
            // other window's file.
            GameSession session = GameSession.Find();
            string name = session.SaveName;
            NetSession net = NetSession.FindOrCreate();
            net.JoinLocal(0, "nowhere");
            Assert.That(session.SaveName, Is.EqualTo(NetSession.LocalGuestSave), "It joined with the save the other window is using.");
            yield return UntilFrames(() => net.Role == NetRole.Offline, "nobody answers there");
            yield return null;
            Assert.That(session.SaveName, Is.EqualTo(name), "Its own game went on in the guest's save.");

            yield return LaunchTheHost(players: 1);
            net.JoinLocal(0, NetSession.ThisMachine);
            Assert.That(session.SaveName, Is.EqualTo(name), "Join local mid-run swapped the run's save for the other window's.");
            Assert.That(net.Role, Is.EqualTo(NetRole.Offline), "Join local mid-run joined without a save of its own.");
        }

        [UnityTest]
        public IEnumerator A_game_launched_closed_and_opened_mid_run_takes_a_friend([Values] bool byHand)
        {
            // The settings row reopens a solo game at once (D59), even one launched closed: the host's half is there to take a
            // friend at the next checkpoint room.
            LoopbackTransport.CreatePair(out LoopbackTransport hostSide, out LoopbackTransport guestSide);
            NetSession.FriendsTransport = byHand ? null : () => hostSide;
            GameSession.Find().ClosedToFriends = true;
            yield return LaunchTheHost(players: 1);
            Assert.That(NetSession.RoleOf(GameSession.Find()), Is.EqualTo(NetRole.Offline), "The closed game opened anyway, so the case proves nothing.");

            // By hand, from the development panel, where nothing could have opened it at the launch.
            NetSession net = NetSession.FindOrCreate();
            if (byHand)
            {
                net.Host(hostSide);
            }
            else
            {
                net.OpenToFriends(true);
            }

            _guest = HeadlessGuest.Join(guestSide);
            _guest.AutoPick = false;
            NetBanner banner = Object.FindAnyObjectByType<NetBanner>();
            yield return UntilFrames(() => banner.Line == "A friend is here and picks a hero.", "the host is not told that a friend is choosing");
            _guest.SendPick(1, true, null);
            yield return UntilFrames(() => net.GuestReady, "the guest never readied");
            Assert.That(banner.Line, Is.EqualTo("Your friend comes in at the next checkpoint room."));
            yield return PushRight(() => _runner.Phase == StagePhase.AtCheckpoint, "the first checkpoint room");
            yield return Until(() => _driver.Characters.Ordered.Count == 2, "A game reopened mid-run never took the friend in.");
        }

        [UnityTest]
        public IEnumerator A_host_who_stops_hosting_lets_its_guests_body_go()
        {
            // The host leaves the game it is hosting (the development panel's Leave, the sitting's D5): the guest's body
            // leaves with them, so the host plays on alone and nothing holds the next airlock shut for a guest who is gone.
            NetSession net = HostOverLoopback(out LoopbackTransport guestSide);
            _guest = HeadlessGuest.Join(guestSide);
            yield return LaunchTheHost(players: 2);

            net.Leave();
            yield return UntilFrames(() => _driver.Characters.Ordered.Count == 1, "The host stopped hosting and its guest's body stayed in its world.");
            Assert.That(_driver.IsOnline, Is.False);
        }

        [UnityTest]
        public IEnumerator A_guest_waiting_to_appear_can_leave_for_its_own_front_door()
        {
            // The development panel's Leave (D61): a guest still waiting unseen, or held at the host's results, goes home,
            // never left standing in a picture it has left.
            yield return JoinRecording(Recording(new (int, byte[])[0], appears: int.MaxValue, dropIn: true));
            NetSession net = GameSession.Find().Net;
            Assert.That(_replica.WaitingToAppear, Is.True, "The guest was not waiting to appear, so the case proves nothing.");

            net.LeaveToFrontDoor();
            yield return UntilFrames(() => SceneManager.GetActiveScene().name == "Frontend", "the guest was left standing in a picture it had left");
            Assert.That(net.Role, Is.EqualTo(NetRole.Offline));
            Assert.That(_playback.Sent.Exists(message => message[0] == (byte)NetMessageKind.Bye), Is.True, "The host was never told the guest left.");
        }
    }
}
