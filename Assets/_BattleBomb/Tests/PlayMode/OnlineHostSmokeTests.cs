using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BattleBomb.Core.Chapters;
using BattleBomb.Core.Combat;
using BattleBomb.Core.Enemies;
using BattleBomb.Core.Items;
using BattleBomb.Core.Net;
using BattleBomb.Core.Players;
using BattleBomb.Core.Progression;
using BattleBomb.Core.Spatial;
using BattleBomb.Gameplay.Characters;
using BattleBomb.Gameplay.Data;
using BattleBomb.Gameplay.Items;
using BattleBomb.Gameplay.Loot;
using BattleBomb.Gameplay.Net;
using BattleBomb.Gameplay.Players;
using BattleBomb.Gameplay.Session;
using BattleBomb.Gameplay.Simulation;
using BattleBomb.Gameplay.World;
using BattleBomb.Gameplay.World.Markers;
using BattleBomb.Platform.Net;
using BattleBomb.UI.Chest;
using BattleBomb.UI.Frontend;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace BattleBomb.Tests.PlayMode
{
    /// <summary>
    /// D45's tripwire, online: the real Gameplay scene hosted, with Player 2 played by a
    /// headless guest over the loopback transport. It asks whether anything is completely broken —
    /// never how it feels. Paced by
    /// <see cref="SimulationDriver.Frame"/>, as its siblings are, and with a partner in it always.
    /// </summary>
    public sealed class OnlineHostSmokeTests : SmokeFixture
    {
        private const int KnifeDefinitionId = 7;

        private HeadlessGuest _guest;

        [UnitySetUp]
        public IEnumerator HostWithAGuest()
        {
            yield return OpenFrontDoor("online-smoke");

            NetSession net = HostOverLoopback(out LoopbackTransport guestSide);
            _guest = HeadlessGuest.Join(guestSide);
            yield return UntilFrames(() => net.IsConnected && _guest.IsWelcomed, "the handshake never finished");
            yield return LaunchTheHost(players: 2);
            yield return null;
        }

        [UnityTest]
        public IEnumerator The_launch_names_the_run_and_seats_the_guest_on_the_wire()
        {
            Assert.That(_guest.Launch.HasValue, Is.True, "The host never sent the guest a Launch.");
            Assert.That(_guest.Launch.Value.ChapterId, Is.EqualTo("fixture"));
            Assert.That(_guest.Launch.Value.GuestPlayerId, Is.EqualTo(1));
            Assert.That(_guest.Launch.Value.RosterPicks[1], Is.GreaterThanOrEqualTo(0),
                "The guest's seat went out with no hero in it.");
            Assert.That(_guestBody.PlayerId, Is.EqualTo(PlayerId.Two));
            Assert.That(_guestBody.gameObject.activeSelf, Is.True);
            Assert.That(_driver.Players.TryGet(PlayerId.Two, out IPlayerCommandSource source) && source is RemoteCommandSource, Is.True,
                "Player 2 is still a local device — the host's own pad would drive the guest's body.");
            Assert.That(GameSession.Find().Characters[1], Is.Null,
                "The guest's stand-in was written into the session; the front door would seat it as a local Player 2.");
            yield break;
        }

        [UnityTest]
        public IEnumerator The_guests_stick_moves_player_two_alone_until_the_guest_leaves()
        {
            Vector3 hostStart = _host.Position;
            Vector3 guestStart = _guestBody.Position;
            _guest.Move = Vector2.right;
            yield return Steps(60);
            _guest.Move = Vector2.zero;
            yield return Steps(10);
            Assert.That(_guestBody.Position.x, Is.GreaterThan(guestStart.x + 0.5f), "A second of the guest's stick moved Player 2 nowhere.");
            Assert.That(Vector3.Distance(_host.Position, hostStart), Is.LessThan(0.5f), "The guest's stick moved the host.");

            WorldSnapshot latest = LatestSnapshot();
            Assert.That(latest, Is.Not.Null, "No snapshot reached the guest.");
            Assert.That(latest.HostFrame % NetProtocol.SnapshotEverySteps, Is.Zero);
            Assert.That(latest.Players.Count, Is.EqualTo(2));
            Assert.That(latest.TryGetPlayer(1, out PlayerSnapshot two), Is.True);
            Assert.That(Mathf.Abs(two.Motor.Position.x - _guestBody.Position.x), Is.LessThan(0.5f),
                "The snapshot's Player 2 is not where the host has them.");
            Assert.That(latest.AckGuestFrame, Is.GreaterThan(0), "The host never acknowledged a guest command.");

            _guest.Move = Vector2.left;
            yield return Steps(20);
            Assert.That(_driver.CommandFor(PlayerId.Two.Value).Move, Is.Not.EqualTo(Vector2.zero), "The stick was never down, so leaving proves nothing.");
            _guest.Leave();
            yield return Steps(5);
            Assert.That(_driver.CommandFor(PlayerId.Two.Value).Move, Is.EqualTo(Vector2.zero),
                "Player 2 ran on after the guest said goodbye — only the silence cap would have stopped them.");
            yield return Steps(35);
            Assert.That(_guestBody.gameObject.activeSelf, Is.False, "The guest's body stayed in the world after they left (D61).");

            GameSession session = GameSession.Find();
            typeof(SessionBinder).GetMethod("SitDown", Hidden).Invoke(Object.FindAnyObjectByType<SessionBinder>(), new object[] { session.Roster[3], _host.Position });
            Assert.That((_driver.Players.IsLocal(PlayerId.Two), _driver.InventoryOf(1).Stash == _driver.InventoryOf(0).Stash, session.Net.IsFull),
                Is.EqualTo((true, true, true)), "A friend on the couch did not get the seat the guest left, or plays from the guest's sack.");
        }

        [UnityTest]
        public IEnumerator A_guests_buttons_reach_their_body_and_never_the_hosts_menus()
        {
            int jumps = 0;
            bool grounded = true;
            _driver.Stepped += frame =>
            {
                jumps += grounded && !_guestBody.IsGrounded ? 1 : 0;
                grounded = _guestBody.IsGrounded;
            };
            _guest.Held = CommandButtons.Jump;
            yield return Steps(4);
            _guest.Held = CommandButtons.None;
            yield return Until(() => jumps > 0, "The guest pressed Jump and Player 2 never left the ground");
            yield return Until(() => _guestBody.IsGrounded, "Player 2 never landed");
            yield return Steps(20);
            Assert.That(jumps, Is.EqualTo(1), "One press of the guest's Jump was more than one jump.");

            PauseMenu settings = Object.FindAnyObjectByType<PauseMenu>();
            Assert.That(settings, Is.Not.Null, "The gameplay scene has no PauseMenu.");
            _guest.Held = CommandButtons.Pause | CommandButtons.Confirm;
            yield return Steps(4);
            _guest.Held = CommandButtons.None;
            yield return Steps(4);
            Assert.That(settings.IsOpen, Is.False, "The guest's Start opened the host's settings.");
            Assert.That(_driver.MenuPauseHeld, Is.False, "The guest's Start opened a menu on the host.");
        }

        [UnityTest]
        public IEnumerator A_partner_shove_reaches_the_guest_as_a_hit_between_players()
        {
            float side = _host.Position.x <= _guestBody.Position.x ? -1f : 1f;
            yield return Walk(_host, move => _hostInput.Set(move, CommandButtons.None),
                _guestBody.Position + new Vector3(side * 1.4f, 0f, 0f), 0.3f, "their mark");

            // Face the partner before swinging: the walk may have ended facing away.
            _hostInput.Set(new Vector2(-side * 0.2f, 0f), CommandButtons.None);
            yield return Steps(2);
            _hostInput.Set(Vector2.zero, CommandButtons.Heavy);
            yield return Steps(3);
            _hostInput.Release();
            yield return Steps(40);

            Assert.That(AllEvents().Any(e => e.Kind == ReplicatedEventKind.Hit && e.Hit.IsPartner
                && e.Hit.Attacker.Equals(EntityRef.Player(0)) && e.Hit.Target.Equals(EntityRef.Player(1))), Is.True,
                "The host's swing shoved Player 2 and the guest never heard about it.");
        }

        /// <summary>A drop crosses with its item and the step it appeared in, and the guest is told when it goes: grabbed,
        /// swept away, or cleared by a wipe.</summary>
        [UnityTest]
        public IEnumerator The_guest_is_told_of_a_drop_and_of_every_way_one_goes()
        {
            int Drop(float x)
            {
                _driver.SpawnDebugDrop(_host.Position + new Vector3(x, 0f, 0f), _driver.RollDebugItem(KnifeDefinitionId, 1f));
                return _driver.Pickups[_driver.Pickups.Count - 1].NetId;
            }

            int spawnedAt = _driver.Frame;
            int grabbed = Drop(0f);
            int swept = Drop(5f);
            DropPickup sweptDrop = _driver.Pickups[_driver.Pickups.Count - 1];
            int wiped = Drop(8f);
            yield return Steps(40);
            ReplicatedEvent told = AllEvents().Find(e => e.Kind == ReplicatedEventKind.DropSpawned && e.Drop.NetId == swept);
            Assert.That(told.Kind, Is.EqualTo(ReplicatedEventKind.DropSpawned), "The drop never reached the guest.");
            Assert.That(told.Drop.Item.DefinitionId, Is.EqualTo(KnifeDefinitionId));
            Assert.That(told.HostFrame, Is.EqualTo(spawnedAt),
                "The drop crossed without the step it appeared in; the guest would place it against the wrong snapshot.");
            Assert.That(RemovedDropIds(), Is.Empty, "A drop still lying there was announced as gone.");

            yield return Tap(_hostInput, Vector2.zero, CommandButtons.Light);
            yield return Steps(10);
            Assert.That(PickupIds(), Has.No.Member(grabbed), "The host never grabbed the drop at its feet.");
            Assert.That(RemovedDropIds(), Is.EqualTo(new[] { grabbed }), "The drop was grabbed and the guest was never told it had gone.");

            Object.Destroy(sweptDrop.gameObject);
            yield return Steps(6);
            Assert.That(RemovedDropIds(), Is.EqualTo(new[] { grabbed, swept }), "A drop left the host's world and the guest was never told.");

            _driver.DebugDownPlayers();
            yield return Steps(140);
            Assert.That(PickupIds(), Has.No.Member(wiped), "The wipe never cleared the drop.");
            Assert.That(RemovedDropIds(), Does.Contain(wiped), "A wipe cleared a drop and the guest was never told.");
        }

        /// <summary>A beaten large is two mediums from that step on, and each of those two smalls. It is paid for once, at
        /// its own death, and the gate waits for the last piece. It is beaten against the arena's wall, where the pieces
        /// have the least room.</summary>
        [UnityTest]
        public IEnumerator A_large_slime_comes_apart_is_paid_for_once_and_holds_the_gate_to_the_last_piece()
        {
            StageRun run = CountIn(1);
            EnemyActor large = Spawn("SlimeBrute", new Vector3(_driver.Bounds.MaxX, 0f, 0f), 1, 0, 2, rollsElement: true);
            Hold(large, KnifeDefinitionId);
            ElementId element = large.Spec.Tuning.Element;
            PlayerInventory[] bags = _driver.Characters.Ordered.Select(player => player.GetComponent<PlayerInventory>()).ToArray();
            XpLedger[] paidOnce = bags.Select(bag => bag.Ledger.Earn(large.Spec.XpReward, bag.Curve)).ToArray();

            var known = new HashSet<EnemyActor> { large };
            var wrong = new List<string>();
            _driver.Stepped += frame =>
            {
                List<EnemyActor> standing = Standing();
                if (run.Alive != standing.Count || (run.Phase == StagePhase.Fighting) != (standing.Count > 0))
                {
                    wrong.Add($"step {frame}: {standing.Count} stand, the stage counts {run.Alive} and is {run.Phase}");
                }

                List<EnemyActor> pieces = standing.Where(known.Add).ToList();
                wrong.AddRange(pieces.Where((piece, i) =>
                    piece.Spec.Tuning.Element != element || piece.IsElite || piece.Health.Current < piece.Health.Max
                    || piece.Phase != EnemyPhase.Approach || !_driver.Bounds.Contains(piece.Position)
                    || Mathf.Abs(pieces[i ^ 1].Position.x - piece.Position.x) < 2f * piece.Definition.BodyRadius - 0.01f)
                    .Select(piece => $"step {frame}: {piece.name} at {piece.Position}, {piece.Phase}, element {piece.Spec.Tuning.Element.Value}"));
            };

            foreach (string sizes in new[] { "SlimeBrute", "SlimeRanged SlimeRanged", "SlimeGrunt SlimeGrunt SlimeGrunt SlimeGrunt" })
            {
                List<EnemyActor> standing = Standing();
                Assert.That(string.Join(" ", standing.Select(enemy => enemy.Definition.name)), Is.EqualTo(sizes));
                standing.ForEach(Beat);
                yield return Until(() => standing.All(enemy => enemy == null), $"the beaten {sizes} never left");
            }

            Assert.That(wrong, Is.Empty, string.Join("\n", wrong));
            Assert.That(run.Phase, Is.EqualTo(StagePhase.GateOpen), "The last piece is beaten and the gate is shut.");
            Assert.That(bags.Select(bag => bag.Ledger), Is.EqualTo(paidOnce), "Both players are paid for the whole, and for nothing it came apart into.");
            yield return Steps(4);
            Assert.That(AllEvents().Count(e => e.Kind == ReplicatedEventKind.DropSpawned), Is.EqualTo(1), "The guest should see the item it held, and no other.");

            run.OnEnemiesSpawned(StageRunner.MaxAlive);
            EnemyActor oneTooMany = Spawn("SlimeBrute", _host.Position + new Vector3(4f, 0f, 0f), 1, 0, 2);
            Beat(oneTooMany);
            yield return Until(() => oneTooMany == null, "the one past the cap never left");
            Assert.That(Standing(), Is.Empty, "It came apart past the most that may be alive.");
        }

        /// <summary>In one step the next size up takes the place of one that grew. It keeps its share of health, its item and its
        /// element, or rolls one if it had none. A hit does not stop it, and one beaten on the way dies as it was.</summary>
        [UnityTest]
        public IEnumerator A_slime_grows_into_the_next_size_with_what_it_had()
        {
            StageRun run = CountIn(3);
            EnemyActor[] slimes = Enumerable.Range(0, 3).Select(i =>
                Spawn("SlimeGrunt", new Vector3(_driver.Bounds.MaxX - 2f * i, 0f, 0f), 1, 0, 0, rollsElement: i > 0)).ToArray();
            (EnemyActor grey, EnemyActor elite, EnemyActor beaten) = (slimes[0], slimes[1], slimes[2]);
            Hold(elite, KnifeDefinitionId);
            Hurt(elite, elite.Health.Max / 2f);
            Paid.SetValue(elite, true);
            string kept = Told(elite).Replace("Grunt", "Ranged");
            var miscounted = new List<int>();
            _driver.Stepped += frame => miscounted.AddRange(run.Alive == Standing().Count ? new int[0] : new[] { frame });
            Assert.That(slimes.Select(_runner.Grow), Has.All.True);
            Strike(grey);
            yield return Steps(10);
            Beat(beaten);
            Assert.That(LatestSnapshot().Enemies.Select(enemy => enemy.Brain.Phase), Has.All.EqualTo(EnemyPhase.Growing), "The guest should see all three growing.");

            yield return Until(() => slimes.All(slime => slime == null), "a growing slime never left");
            List<EnemyActor> grown = Standing();
            Assert.That(grown.Select(slime => slime.Definition.name), Is.EqualTo(new[] { "SlimeRanged", "SlimeRanged" }));
            Assert.That(grown.Select(Told), Does.Contain(kept), "It lost its share of health, its item, its element or that it was paid for.");
            Assert.That(grown, Has.All.Matches<EnemyActor>(slime => !slime.Spec.Tuning.Element.IsNone), "A grey one that grows rolls an element.");
            Assert.That(miscounted, Is.Empty, "The stage's count and the slimes standing came apart.");
        }

        /// <summary>The nearest two small ones left alone walk together, across the arena from the fight, and one medium stands
        /// between them with what both had. A hit parts them. No elite, and none that has just been struck, joins in.</summary>
        [UnityTest]
        public IEnumerator Two_small_slimes_left_alone_merge_and_a_hit_parts_them()
        {
            StageRun run = CountIn(5);
            float[] places = { 0f, 4f, 5f, 9f, 1f };
            EnemyActor[] slimes = places.Select(place =>
                Spawn("SlimeGrunt", new Vector3(_driver.Bounds.MaxX - place, 0f, 0f), 1, 0, 0, rollsElement: true)).ToArray();
            Hold(slimes[2], KnifeDefinitionId);
            System.Array.ForEach(slimes, LeaveAlone);

            (EnemyActor one, EnemyActor two, EnemyActor far) = (slimes[0], slimes[1], slimes[3]);
            Strike(slimes[4]);
            Hurt(one, one.Health.Max / 2f);
            Paid.SetValue(one, true);
            string both = Told(one).Replace("Grunt", "Ranged").Replace("at 0.50", "at 0.75").Replace("True", "False");
            var miscounted = new List<int>();
            _driver.Stepped += frame => miscounted.AddRange(run.Alive == Standing().Count ? new int[0] : new[] { frame });
            EnemyActor[] Merging() => slimes.Where(slime => slime != null && slime.Phase == EnemyPhase.Merging).ToArray();

            yield return Until(() => Merging().Length > 0, "none left alone began to merge");
            Assert.That(Merging(), Is.EqualTo(new[] { one, two }));
            Strike(two);
            yield return Steps(2);
            Assert.That(Merging(), Is.Empty, "A hit on one did not part them.");

            LeaveAlone(one);
            LeaveAlone(two);
            LeaveAlone(far);
            _guest.Move = Vector2.left;
            yield return Until(() => Merging().Length > 0, "they never tried again");
            yield return Steps(10);
            Assert.That(LatestSnapshot().Enemies.Count(enemy => enemy.Brain.Phase == EnemyPhase.Merging), Is.EqualTo(2), "The guest should see two walk together.");
            yield return Until(() => one == null && two == null, "they never met");
            Assert.That(Standing().Select(Told), Does.Contain(both), "It lost their share of health or an element, or forgot the pay one of them owed.");
            Assert.That(miscounted, Is.Empty, "The stage's count and the slimes standing came apart.");
        }

        /// <summary>One grab takes in the nearer knight who stands, hurts them once and leaves the other. Never struggling costs them
        /// the blow once more. A partner who goes down meanwhile is no wipe; the one inside going down as they come out is.</summary>
        [UnityTest]
        public IEnumerator The_champion_swallows_the_nearer_knight_and_spits_out_hurt_one_who_never_struggles()
        {
            EnemyActor champion = Spawn("Champion", Vector3.zero);
            int wipes = 0;
            _driver.AttemptReset += () => wipes++;
            yield return Grab(champion, _host, _guestBody);
            Vector3 stood = champion.Position;
            Assert.That((_host.Condition.Health.Current, _guestBody.Condition.Health.Current, _guestBody.Condition.InControl, _runner.Grow(champion)),
                Is.EqualTo((90f, 100f, true, false)), "One grab is one blow, to one knight, and it never grows.");
            _driver.DebugDownPlayer(PlayerId.Two.Value);
            yield return Steps(champion.Spec.Tuning.Swallow.MostSteps - 5);
            Assert.That((_host.Condition.IsSwallowed, champion.Phase, wipes), Is.EqualTo((true, EnemyPhase.Full, 0)));
            Assert.That(Vector3.Distance(_host.Position, stood), Is.LessThan(2f), "They are not carried inside it, or push it along.");
            yield return Steps(10);
            Assert.That((_host.Condition.IsSwallowed, _host.Condition.Health.Current), Is.EqualTo((false, 80f)));
            Hurt(_host, 65f);
            yield return Grab(champion, _host, _guestBody);
            yield return Until(() => _host.Condition.IsDown && _host.IsGrounded, "the second blow never put them down");
            Assert.That(Mathf.Abs(_host.Position.x - champion.Position.x), Is.GreaterThan(champion.Spec.BodyRadius), "They came down inside it.");
            yield return Until(() => wipes == 1, "both are down and it is no wipe");
            Assert.That((_host.Condition.InControl, _guestBody.Condition.InControl), Is.EqualTo((true, true)));
        }

        /// <summary>Struggling and a partner's hits let a knight out with nothing left over of what they pressed. A blow that puts them
        /// down takes nobody in, one beaten drops whoever is in it, and a guest who leaves from inside leaves it empty.</summary>
        [UnityTest]
        public IEnumerator Struggle_a_partners_hits_and_beating_it_let_a_knight_out_of_the_champion()
        {
            EnemyActor champion = Spawn("Champion", Vector3.zero);
            SwallowTuning swallow = champion.Spec.Tuning.Swallow;
            yield return Grab(champion, _host, _guestBody);
            for (int i = 0; i < swallow.PressesOut; i++)
            {
                Assert.That(_host.Condition.IsSwallowed, Is.True, "They are out too soon.");
                _hostInput.Set(i / 2 % 2 == 0 ? Vector2.right : Vector2.left, i % 2 == 0 ? CommandButtons.None : CommandButtons.Heavy);
                yield return Steps(4);
            }

            yield return Tap(_hostInput, Vector2.zero, CommandButtons.None);
            bool acted = false;
            _driver.Stepped += frame => acted |= _host.CombatPhase != AttackPhase.Ready;
            _hostInput.Set(Vector2.zero, CommandButtons.Heavy);
            yield return Until(() => !_host.Condition.IsSwallowed, "they pressed enough and stayed in");
            yield return Tap(_hostInput, Vector2.zero, CommandButtons.None);
            yield return Tap(_hostInput, Vector2.zero, CommandButtons.Heavy);
            yield return Steps(60);
            Assert.That((acted, _host.Condition.Health.Current), Is.EqualTo((false, 90f)));

            yield return Until(() => champion.Phase == EnemyPhase.Approach && _host.Condition.GraceSteps == 0, "it never came for them again");
            Place(_host, champion.Position + new Vector3(-3.5f, 0f, DepthBand.Min - champion.Position.z));
            Place(_guestBody, champion.Position + new Vector3(-5f, 0f, DepthBand.Max - champion.Position.z));
            yield return Until(() => champion.TelegraphFraction > 0.7f, "it never wound up");
            yield return Tap(_hostInput, Vector2.zero, CommandButtons.Jump);
            yield return Until(() => champion.Phase == EnemyPhase.Recovery, "its blow never came");
            Assert.That((_host.Condition.Health.Current, _guestBody.Condition.Health.Current, _guestBody.Condition.IsSwallowed, LatestSnapshot().Enemies[0].Brain.Attack),
                Is.EqualTo((90f, 85f, false, 1)), "After a grab it sweeps every lane, under whoever jumps.");

            yield return Grab(champion, _guestBody, _host);
            Assert.That(LatestSnapshot().Players[1].Condition.Inside.By, Is.EqualTo(champion.NetId), "The guest is not told.");
            for (int i = 0; i * swallow.HitWorth < swallow.PressesOut; i++)
            {
                Strike(champion);
            }

            yield return Until(() => !_guestBody.Condition.IsSwallowed, "their partner's hits never let them out");
            Hurt(_guestBody, 70f);
            yield return Grab(champion, _guestBody, _host);
            Assert.That((_guestBody.Condition.IsDown, champion.Phase == EnemyPhase.Full, _host.Condition.Health.Current), Is.EqualTo((true, false, 90f)));
            typeof(CharacterActor).GetMethod("ApplyRevive", Hidden).Invoke(_guestBody, new object[] { 1f });
            yield return Grab(champion, _guestBody, _host);
            _guest.Leave();
            yield return Until(() => champion.Phase == EnemyPhase.Staggered, "it is full of a guest who left");
            yield return Grab(champion, _host, _host);
            var bar = Object.FindAnyObjectByType<BattleBomb.UI.Combat.BossBar>();
            Assert.That((bar.IsShowing, bar.Fraction), Is.EqualTo((true, champion.Health.Current / champion.Health.Max)), "Its bar is not up, or not its health.");
            Beat(champion);
            yield return Until(() => champion.Position.y < 0.01f, "it never lay still");
            Vector3 fell = champion.Position;
            yield return Until(() => _host.Condition.InControl && _host.IsGrounded, "it is beaten and they are still in it");
            Assert.That(bar.PaleFraction, Is.GreaterThan(bar.Fraction), "The bar does not show what the last hit took.");
            yield return Until(() => champion == null, "it never left");
            yield return null;
            AssertItsEnd(fell);
            Assert.That(bar.IsShowing, Is.False, "Its bar outlived it.");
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
            StageExitMarker exit = Object.FindObjectsByType<StageExitMarker>(FindObjectsInactive.Include).First(each => each.gameObject.scene == _runner.StageScene);

            yield return PushRight(() => _guest.LoadRequests.Contains(1) && _host.Position.x >= exit.X - 0.05f
                && _guestBody.Position.x >= exit.X - 0.05f, "stage one's exit with both players", move => _guest.Move = move);

            // The host's own copy of the next stage must be in, or the wait below would prove nothing.
            yield return UntilFrames(() => SceneLoaded("FixtureStage2"), "the host never streamed the next stage");
            LoadStageMessage request = _guest.LoadMessages.Find(load => load.StageIndex == 1);
            Assert.That(request.IsLaunch, Is.False);
            Assert.That(request.FirstArenaMinX, Is.EqualTo(exit.X).Within(0.01f),
                "The guest was not told to put the next stage where the host's exit line is.");

            // At the line with the guest not ready: the clamp must not reach past it, and no hand-over.
            yield return PushRight(() => false, null, move => _guest.Move = move, 240);
            Assert.That(_runner.StageIndex, Is.Zero, "The host walked through the airlock before the guest had the stage behind it.");
            Assert.That(_host.Position.x, Is.LessThanOrEqualTo(exit.X + 0.01f),
                "The clamp opened into a stage the guest had not loaded.");

            _guest.Ready(1);
            yield return PushRight(() => _runner.StageIndex == 1, "the hand-over once the guest was ready", move => _guest.Move = move);

            // The hand-over was sent this frame; the headless guest reads its inbox in its own Update,
            // which may already have run.
            yield return Steps(2);
            Assert.That(Read(_guest.Received, NetMessageKind.HandOver, StageCodec.ReadStage), Is.EqualTo(new[] { 1 }), "The guest was never told the stage was handed over.");
        }

        [UnityTest]
        public IEnumerator Every_dummy_stands_where_its_room_put_it_and_names_its_stage()
        {
            yield return Steps(4);
            float[] homes = Object.FindObjectsByType<CheckpointRoomMarker>().Select(room => room.DummyPosition.x).ToArray();
            var standing = new List<float>();
            foreach (TrainingDummy dummy in Object.FindObjectsByType<TrainingDummy>().Where(dummy => dummy.PropIndex >= 0))
            {
                float x = dummy.Position.x;
                Assert.That(dummy.StageIndex, Is.EqualTo(_runner.StageIndex), "A dummy does not carry the stage it stands in.");
                Assert.That(homes.Any(home => Mathf.Abs(home - x) < 0.05f), Is.True, $"A dummy stands at x {x:0.00}, where no room put one.");
                Assert.That(standing.Exists(other => Mathf.Abs(other - x) < 0.05f), Is.False, $"Two dummies stand on the same spot, x {x:0.00}.");
                standing.Add(x);
            }

            Assert.That(standing.Count, Is.GreaterThan(1), "The launch stage needs two dummies for this check.");
            Assert.That(LatestSnapshot().Dummies.Select(dummy => dummy.StageIndex), Is.EqualTo(standing.Select(_ => _runner.StageIndex)),
                "A snapshot left a dummy out, or named one with a stage it does not stand in.");
        }

        /// <summary>Both knights are drawn facing their way, with the head smaller than its drawing against the torso and
        /// still hung from the neck.</summary>
        [UnityTest]
        public IEnumerator Every_player_is_drawn_by_a_puppet_that_faces_their_way_with_its_head_on_its_shoulders()
        {
            const float DrawnHeadOverTorso = 1280f / 576f;
            var headPivot = new Vector3(0.534f - 0.5f, 0.142f - 0.5f, 0f);
            yield return Steps(4);
            yield return Walk(_host, move => _hostInput.Set(move, CommandButtons.None),
                _host.Position + Vector3.left * 1.5f, 0.3f, "their mark");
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

                Transform head = puppet.transform.Find("Lean/Root/Neck/head");
                Transform torso = puppet.transform.Find("Lean/Root/torso");
                Assert.That(head, Is.Not.Null, $"Player {id}'s puppet has no head card on its neck.");
                Assert.That(torso, Is.Not.Null, $"Player {id}'s puppet has no torso card.");
                Assert.That(torso.GetComponent<Renderer>().material.mainTexture, Is.EqualTo(player.Definition.Drawing(HeroDrawing.Torso)),
                    $"Player {id} is not drawn as {player.Definition.DisplayName}.");
                Assert.That(head.lossyScale.y / torso.lossyScale.y, Is.LessThan(DrawnHeadOverTorso * 0.9f),
                    $"Player {id}'s head is drawn as large against the body as in its drawing.");
                Assert.That(Vector2.Distance(head.TransformPoint(headPivot), head.parent.position), Is.LessThan(0.002f),
                    $"Player {id}'s head has slid off the neck it should sit on.");
            }
        }

        [UnityTest]
        public IEnumerator A_swing_draws_its_trail_out_to_the_reach_the_simulation_hits_with()
        {
            yield return Steps(4);
            yield return SwingAndCheckTrail(_host);
            yield return SwingAndCheckTrail(_guestBody);
        }

        private IEnumerator SwingAndCheckTrail(CharacterActor player)
        {
            int id = player.PlayerId.Value;
            var trail = player.GetComponentInChildren<BattleBomb.Presentation.Effects.SlashTrail>();
            Assert.That(trail, Is.Not.Null, $"Player {id} has no sword trail.");
            Assert.That(trail.Showing, Is.False, $"Player {id}'s trail shows before they swing.");

            Hold(player, CommandButtons.Light);
            yield return Until(() => player.CombatPhase == BattleBomb.Core.Combat.AttackPhase.Active,
                $"Player {id} never swung");
            Hold(player, CommandButtons.None);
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
        /// A light is a level sweep and a heavy an overhead chop: the light's trail is a wide,
        /// low crescent at chest height, clear of the floor, and the heavy's a tall half-moon, far taller for its width
        /// than the same player's light, for the player at the host's keyboard and the one playing over the wire alike.
        /// </summary>
        [UnityTest]
        public IEnumerator A_lights_trail_is_flat_and_a_heavys_is_tall()
        {
            var hostLight = new float[1];
            var guestLight = new float[1];
            yield return Steps(4);
            yield return SwingAndMeasureTrail(_host, CommandButtons.Light, hostLight);
            yield return SwingAndMeasureTrail(_guestBody, CommandButtons.Light, guestLight);
            yield return SwingAndMeasureTrail(_host, CommandButtons.Heavy, hostLight);
            yield return SwingAndMeasureTrail(_guestBody, CommandButtons.Heavy, guestLight);
        }

        private IEnumerator SwingAndMeasureTrail(CharacterActor player, CommandButtons button, float[] lightTrail)
        {
            int id = player.PlayerId.Value;
            bool light = button == CommandButtons.Light;
            var trail = player.GetComponentInChildren<BattleBomb.Presentation.Effects.SlashTrail>();
            yield return Until(() => !trail.Showing && player.CombatPhase == BattleBomb.Core.Combat.AttackPhase.Ready,
                $"Player {id} never settled before swinging");

            Hold(player, button);
            yield return Steps(3);
            if (!light)
            {
                Hold(player, CommandButtons.None);
            }

            yield return Until(() => player.CombatPhase == BattleBomb.Core.Combat.AttackPhase.Active,
                $"Player {id} never swung");
            Hold(player, CommandButtons.None);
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

        /// <summary>
        /// A burning flame is alive: standing where it is, it is drawn differently from one moment to the next.
        /// </summary>
        [UnityTest]
        public IEnumerator A_burning_flame_keeps_changing_where_it_stands()
        {
            yield return Steps(4);
            ParticleSystem blasts = Part(FxOf(_host), "Blasts");
            blasts.Clear();
            _hostInput.Set(Vector2.zero, CommandButtons.Magic);
            yield return Until(() => _host.ActiveCast == BattleBomb.Core.Combat.MagicCastKind.Splash,
                "The host's cast was never released");
            _hostInput.Release();
            yield return Steps(24);
            Assert.That(blasts.particleCount, Is.GreaterThanOrEqualTo(3), "The host's line is not burning.");

            Transform eye = Camera.main.transform;
            Vector3 at = eye.position;
            Quaternion facing = eye.rotation;
            Color[] before = DrawAlone(blasts, at, facing);
            float from = blasts.totalTime;
            yield return UntilFrames(() => blasts.totalTime - from >= 0.09f, "The flames stood still");
            Color[] after = DrawAlone(blasts, at, facing);

            var changes = new Color[before.Length];
            for (int i = 0; i < before.Length; i++)
            {
                Color gap = before[i] - after[i];
                changes[i] = Color.white * ((Mathf.Abs(gap.r) + Mathf.Abs(gap.g) + Mathf.Abs(gap.b)) / 3f);
            }

            Assert.That(Covered(after), Is.GreaterThan(800), "The host's flames cover almost nothing.");
            Assert.That(Covered(changes), Is.GreaterThan(Covered(after) / 4),
                $"Only {Covered(changes)} of the {Covered(after)} pixels the flames cover changed in 0.09 s: they are drawn as stills.");
            yield return Steps(60);
        }

        [UnityTest]
        public IEnumerator Ices_wave_runs_spikes_along_the_ground_to_its_hit_and_bursts_there()
        {
            yield return Steps(4);
            TrainingDummy dummy = DummyAhead();
            yield return Wearing("Ice", BothCast());

            IEnumerator BothCast()
            {
                yield return CastAndCheckIceWave(_host, _guestBody, dummy);
                yield return CastAndCheckIceWave(_guestBody, _host, dummy);
            }
        }

        private static TrainingDummy DummyAhead()
        {
            TrainingDummy dummy = null;
            foreach (TrainingDummy candidate in Object.FindObjectsByType<TrainingDummy>(FindObjectsInactive.Exclude))
            {
                if (dummy == null || Mathf.Abs(candidate.Position.x - 11f) < Mathf.Abs(dummy.Position.x - 11f))
                {
                    dummy = candidate;
                }
            }

            Assert.That(dummy, Is.Not.Null, "Stage one has no dummy for the wave to hit.");
            return dummy;
        }

        /// <summary>One player casts Ice's bolt, in its last look, at a dummy five and a half units down their lane, checked beat by beat:
        /// spikes run along the ground with the bolt, growing toward the dummy, with smaller ones fanned at the sides and no
        /// ball drawn; at the hit a cluster builds up in stages, with chunks and pale cracks that spread out from it; then
        /// it all breaks into shards, and snow lingers.</summary>
        private IEnumerator CastAndCheckIceWave(CharacterActor caster, CharacterActor other, TrainingDummy dummy)
        {
            Place(caster, dummy.Position + new Vector3(-5.5f, 0f, 0f));
            Place(other, dummy.Position + new Vector3(-7f, 0f, 3f));
            Arm(caster, 5);
            yield return Steps(2);
            Assert.That(caster.Facing, Is.EqualTo(BattleBomb.Core.Movement.Facing.Right), $"Player {caster.PlayerId.Value} is not facing the dummy.");

            var balls = Object.FindAnyObjectByType<BattleBomb.Presentation.Enemies.ProjectileVisuals>();
            ParticleSystem cracks = Part(FxOf(caster), "Cracks");
            Transform eye = Camera.main.transform;
            bool ball = false;
            int hitAt = int.MinValue;
            float hit = 0f;
            Vector3 at = default;
            Quaternion facing = default;
            int crackEarly = 0;
            int crackLate = 0;
            void Record(HitEvent landed)
            {
                if (landed.Attacker == caster && landed.Target == dummy)
                {
                    (hitAt, hit, at, facing) = (_driver.Frame, landed.Position.x - caster.Position.x, eye.position, eye.rotation);
                }
            }

            void Look(int frame)
            {
                ball |= System.Array.Exists(balls.GetComponentsInChildren<MeshRenderer>(), drawn => drawn.name.StartsWith("Bolt"));
                crackEarly = frame == hitAt + 1 ? Covered(DrawAlone(cracks, at, facing)) : crackEarly;
                crackLate = frame == hitAt + 30 ? Covered(DrawAlone(cracks, at, facing)) : crackLate;
            }

            _driver.HitLanded += Record;
            _driver.Stepped += Look;
            var cast = new Cast();
            yield return WatchSignature(cast, caster, new[] { "Spikes", "SideSpikes", "Cluster", "Cracks", "Shards" }, "Chunks", 0.8f, "Snow", "Frost");
            _driver.HitLanded -= Record;
            _driver.Stepped -= Look;

            int id = cast.Id;
            List<Piece> spikes = cast.Of("Spikes");
            List<Piece> cluster = cast.Of("Cluster");
            Assert.That(hitAt, Is.Positive, $"Player {id}'s bolt never hit the dummy.");
            Assert.That(ball, Is.False, $"Player {id}'s ice bolt was drawn as a ball as well as a wave.");
            Assert.That(spikes.Count, Is.GreaterThanOrEqualTo(5), $"Player {id}'s wave popped only {spikes.Count} spikes.");
            Assert.That(cast.Of("SideSpikes").Count, Is.GreaterThanOrEqualTo(2), $"Player {id}'s wave fanned too few side spikes.");
            foreach (Piece spike in spikes)
            {
                Assert.That(spike.Floor, Is.EqualTo(0f).Within(0.05f), $"Player {id}'s spike is not on the ground.");
                Assert.That(spike.Depth, Is.EqualTo(0f).Within(0.6f), $"Player {id}'s spike left their lane.");
                Assert.That(spike.Forward, Is.InRange(14f * (spike.Born - 0.1f) - 0.3f, 14f * (spike.Born + 0.05f) + 0.3f),
                    $"Player {id}'s spike {spike.Forward:F2} out at {spike.Born:F2} s does not run with their bolt.");
            }

            spikes.Sort((a, b) => a.Forward.CompareTo(b.Forward));
            Assert.That(spikes[0].Forward, Is.InRange(0f, 1f), $"Player {id}'s wave does not start by them.");
            Assert.That(spikes[spikes.Count - 1].Forward, Is.InRange(hit - 1.5f, hit + 0.3f), $"Player {id}'s wave does not end at its hit.");
            Assert.That(spikes[spikes.Count - 1].Most, Is.GreaterThan(1.5f * spikes[0].Most), $"Player {id}'s spikes do not grow toward the dummy.");
            Assert.That(cluster.FindAll(piece => Mathf.Abs(piece.Forward - hit) < 0.6f).Count, Is.EqualTo(3), $"Player {id}'s wave burst no cluster at its hit.");
            Assert.That(cluster.Exists(piece => piece.Born > cluster[0].Born + 0.1f), Is.True, $"Player {id}'s cluster did not build up in stages.");
            Assert.That(cast.Of("Cracks").Exists(crack => Mathf.Abs(crack.Forward - hit) < 0.8f && crack.Floor < 0.05f), Is.True,
                $"Player {id}'s wave cracked no ground at its hit.");
            Assert.That(crackLate, Is.GreaterThan(400), $"Player {id}'s crack covers almost nothing.");
            Assert.That(crackEarly, Is.InRange(1, crackLate / 5), $"Player {id}'s crack appeared rather than spreading out from the hit.");
            Assert.That(cast.Kicked, Is.GreaterThanOrEqualTo(3), $"Player {id}'s hit kicked up no chunks.");
            Assert.That(cast.Of("Shards").Count, Is.GreaterThanOrEqualTo(3), $"Player {id}'s spikes never broke into shards.");
            Assert.That(cast.Lingered && cast.MostLingering >= 3, Is.True, $"No snow lingered after Player {id}'s wave.");
            Assert.That(cast.Wrong, Is.Empty, string.Join(" ", cast.Wrong));
        }

        /// <summary>Fire's first look, and its last with all the range gear can give: each runs out to its cast's reach, as
        /// fast.</summary>
        [UnityTest]
        public IEnumerator Fires_line_erupts_out_to_the_reach_the_simulation_hits_with([Values(1, 5)] int look) =>
            CastBothWays("Fire", player =>
            {
                Arm(player, look);
                Empower(player, 0f, look == 5 ? 3f : 0f);
                return CastAndCheckLine(player, "Blasts", "Embers", 684f);
            });

        /// <summary>A better weapon brings a spell's next look: its nearest piece in another drawing, then every piece, each time
        /// nearer its full size; for Ice, more spikes instead, and for Air two bolts in the last. A cast
        /// keeps the look it left in when its weapon is changed behind it, and two players share what draws them.</summary>
        [UnityTest]
        public IEnumerator A_better_weapon_brings_a_spells_next_look_and_a_cast_keeps_the_one_it_left_in(
            [Values("Fire", "Ice", "Earth", "Air")] string element)
        {
            yield return Steps(4);
            yield return Wearing(element, EveryLook());

            float Left(ParticleSystem mark)
            {
                var piece = new ParticleSystem.Particle[1];
                mark.GetParticles(piece);
                return piece[0].remainingLifetime;
            }

            IEnumerator EveryLook()
            {
                Component fx = FxOf(_host);
                string row = element == "Earth" ? "SideRocks" : GuestReplicaSmokeTests.Standing[element][0];
                int systems = 0;
                float full = 0f;
                foreach ((CharacterActor player, int look) in new[] { (_host, 1), (_host, 3), (_host, 4), (_host, 5), (_guestBody, 5) })
                {
                    Arm(player, look);
                    Hold(player, CommandButtons.Magic);
                    yield return Until(() => player.ActiveCast == MagicCastKind.Splash, $"Look {look} was never cast");
                    Hold(player, CommandButtons.None);
                    Arm(player, 1);
                    var all = new Dictionary<uint, float>();
                    var plain = new HashSet<uint>();
                    var bolts = new HashSet<uint>();
                    float tall = 0f;
                    float feet = player.Position.x;
                    for (float released = Time.time; Time.time - released < 1f;)
                    {
                        yield return null;
                        Alive(fx, row).ForEach(piece => all.TryAdd(piece.randomSeed, Mathf.Abs(piece.position.x - feet)));
                        Alive(Part(fx, row), row).ForEach(piece => plain.Add(piece.randomSeed));
                        Alive(fx, row).ForEach(piece => tall = Mathf.Max(tall, piece.startSize3D.y));
                        Alive(fx, "Lightning").ForEach(piece => bolts.Add(piece.randomSeed));
                    }

                    var seeds = new List<uint>(all.Keys);
                    seeds.Sort((a, b) => all[a].CompareTo(all[b]));
                    Assert.That(seeds.Count, Is.GreaterThanOrEqualTo(3), $"{element} cast no {row}.");
                    Assert.That(bolts.Count, Is.EqualTo(element == "Air" && look == 5 ? 2 : 0), $"{element}'s look {look} has the wrong number of bolts.");
                    if (element == "Ice")
                    {
                        Assert.That(seeds.Count, Is.EqualTo(new[] { 4, 5, 6, 8, 10 }[look - 1]), $"Ice's look {look} has the wrong number of spikes.");
                    }
                    else
                    {
                        Assert.That(seeds.FindAll(seed => !plain.Contains(seed)).Count, Is.EqualTo(look < 3 || element == "Air" ? 0 : look == 3 ? 1 : seeds.Count),
                            $"{element}'s look {look} drew the wrong number of its {seeds.Count} {row} another way.");
                        Assert.That(look == 3 && element != "Air" && plain.Contains(seeds[0]), Is.False, $"{element}'s look 3 changed a piece other than the nearest.");
                        tall /= new[] { 0.55f, 0.66f, 0.77f, 0.88f, 1f }[look - 1];
                        full = full == 0f ? tall : full;
                        Assert.That(tall, Is.EqualTo(full).Within(0.01f), $"{element}'s look {look} drew its {row} the wrong size.");
                    }

                    int before = systems;
                    List<ParticleSystem> parts = fx.GetComponentsInChildren<ParticleSystem>().ToList();
                    List<ParticleSystem> marks = parts.FindAll(part => part.name == "Mark");
                    systems = parts.Count - marks.Count;
                    Assert.That(player == _guestBody && systems != before, Is.False, "The second player's look 5 made copies of its own.");
                    marks.RemoveAll(mark => mark.particleCount == 0);
                    Assert.That(marks.Count, Is.EqualTo(Alive(fx, "Mark").Count), "Two floor marks share a system, so neither can lie over one laid between them.");
                    Assert.That(marks.OrderBy(mark => mark.GetComponent<Renderer>().sortingOrder).Select(Left), Is.Ordered, "A newer floor mark lies under an older one.");
                }
            }
        }

        [UnityTest]
        public IEnumerator Earths_wall_erupts_out_to_the_reach_and_crumbles_into_dust() => CastBothWays("Earth", CastAndCheckEarthWall);

        [UnityTest]
        public IEnumerator Airs_whirls_run_out_to_the_reach_the_simulation_hits_with() => CastBothWays("Air", player =>
        {
            Arm(player, 5);
            return CastAndCheckLine(player, "Whirls", "Leaves", 610f);
        });

        /// <summary>Gear's spell damage shows in a signature, Ice's finish included: more pieces in its row but for Ice's, and those that
        /// stand a fifth taller, but a row that ends where it did.</summary>
        [UnityTest]
        public IEnumerator Spell_damage_from_gear_fills_a_signature_out_and_never_past_its_reach(
            [Values("Fire", "Earth", "Air", "Ice")] string element)
        {
            yield return Steps(4);
            Cast plain = new Cast(), full = new Cast();
            string[] standing = GuestReplicaSmokeTests.Standing[element];
            yield return Wearing(element, WithoutAndWith());
            Assert.That(full.Wrong, Is.Empty, string.Join(" ", full.Wrong));
            float more = (float)full.Of(standing[0]).Count / plain.Of(standing[0]).Count;
            Assert.That(element == "Ice" ? more == 1f : more > 1.2f, Is.True, $"Full power threw {more:F2} times the {standing[0]}.");
            // Each stone strays up to 0.08 either side of its spot.
            Assert.That(Most(full, standing[0], piece => piece.Furthest), Is.EqualTo(Most(plain, standing[0], piece => piece.Furthest)).Within(0.17f),
                $"Full power moved the end of {element}'s row.");
            foreach (string part in standing)
            {
                float taller = element == "Air" ? 1f : 1.2f;
                Assert.That(Gain(part, piece => piece.Size), Is.EqualTo(taller).Within(0.03f), $"Full power drew {part} the wrong height.");
            }

            float Gain(string part, System.Converter<Piece, float> of) => Most(full, part, of) / Most(plain, part, of);
            float Most(Cast cast, string part, System.Converter<Piece, float> of) => Mathf.Max(cast.Of(part).ConvertAll(of).ToArray());

            IEnumerator WithoutAndWith()
            {
                foreach (Cast cast in new[] { plain, full })
                {
                    Place(_host, DummyAhead().Position + new Vector3(-4f, 0f, 0f));
                    Place(_guestBody, _host.Position + new Vector3(-3f, 0f, 3f));
                    yield return Steps(2);
                    yield return WatchSignature(cast, _host, standing, standing[0], 0f, standing[0], element == "Ice" ? "Frost" : element == "Fire" ? null : "Burst");
                    Empower(_host, 1000f, 0f);
                }
            }
        }

        /// <summary>Puts the best knife that still brings this look in a player's hand.</summary>
        private static void Arm(CharacterActor player, int look)
        {
            var bag = player.GetComponent<BattleBomb.Gameplay.Items.PlayerInventory>();
            bag.Take(KnifeFor(player, look));
            bag.RequestEquip(bag.Inventory.Items.Count - 1);
            Assert.That(FxOf(player).LookOf(player.WeaponRank), Is.EqualTo(look), $"A {player.WeaponRank} knife brings another look.");
        }

        /// <summary>Gives a player's casts this much more damage and range, as gear would.</summary>
        private static void Empower(CharacterActor player, float damage, float range)
        {
            var magic = (MagicKit)typeof(CharacterActor).GetField("_magic", Hidden).GetValue(player);
            typeof(CharacterActor).GetField("_activeMagic", Hidden).SetValue(player, magic.ScaledByGear(damage, range));
        }

        /// <summary>The host casts wearing <paramref name="element"/> facing right, then the guest's body turns and
        /// casts it facing left; <paramref name="check"/> watches each cast.</summary>
        private IEnumerator CastBothWays(string element, System.Func<CharacterActor, IEnumerator> check)
        {
            yield return Steps(4);
            yield return Wearing(element, BothWays());

            IEnumerator BothWays()
            {
                yield return check(_host);
                _guest.Move = Vector2.left;
                yield return Steps(8);
                _guest.Move = Vector2.zero;
                yield return Steps(4);
                Assert.That(_guestBody.Facing, Is.EqualTo(BattleBomb.Core.Movement.Facing.Left),
                    "The guest's body never turned to cast the other way.");
                yield return check(_guestBody);
            }
        }

        /// <summary>Runs <paramref name="casts"/> with both players wearing <paramref name="element"/>.</summary>
        private IEnumerator Wearing(string element, IEnumerator casts)
        {
            var made = new List<CharacterDefinition> { Wear(_host, element), Wear(_guestBody, element) };
            try
            {
                yield return casts;
            }
            finally
            {
                foreach (CharacterDefinition definition in made)
                {
                    Object.Destroy(definition);
                }
            }
        }

        /// <summary>Holds these buttons, and nothing else, for either player: the host by script, the guest over the
        /// wire.</summary>
        private void Hold(CharacterActor player, CommandButtons buttons)
        {
            if (player == _host)
            {
                _hostInput.Set(Vector2.zero, buttons);
            }
            else
            {
                _guest.Held = buttons;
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
            public float Life;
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
        /// gone. Every signature must wind up in full, send its <paramref name="burst"/>, if it has one, from the hand, draw no placeholder box, mark the floor from the caster out to its end, and leave nothing else behind.</summary>
        private IEnumerator WatchSignature(Cast cast, CharacterActor player, string[] tracked, string debris, float kickedWithin, string lingers,
            string burst = "Burst")
        {
            int id = cast.Id = player.PlayerId.Value;
            var tells = Object.FindAnyObjectByType<BattleBomb.Presentation.Characters.CastTell>();
            Assert.That(tells, Is.Not.Null, "The scene has no cast tells.");
            BattleBomb.Presentation.Effects.SignatureFx fx = FxOf(player);
            foreach (ParticleSystem part in fx.GetComponentsInChildren<ParticleSystem>())
            {
                part.Clear();
            }

            Hold(player, CommandButtons.Magic);
            yield return Until(() => player.CastInHand == MagicCastKind.Splash, $"Player {id} never began their cast");
            float firstWindup = player.WindupFraction;
            float lastWindup = firstWindup;
            yield return Until(() =>
            {
                if (player.CombatPhase == AttackPhase.Startup)
                {
                    lastWindup = player.WindupFraction;
                }

                return player.ActiveCast == MagicCastKind.Splash;
            }, $"Player {id}'s cast was never released");
            Hold(player, CommandButtons.None);
            if (firstWindup >= 0.25f || lastWindup <= 0.75f)
            {
                cast.Wrong.Add($"Player {id}'s windup ran from {firstWindup:F2} to {lastWindup:F2}, not from its beginning to its release.");
            }

            float released = Time.time;
            cast.Reach = player.CurrentCastTuning.ReachX;
            Vector3 feet = player.Position;
            float facing = player.Facing == BattleBomb.Core.Movement.Facing.Left ? -1f : 1f;
            foreach (string name in tracked)
            {
                cast.Pieces[name] = new Dictionary<uint, Piece>();
            }

            bool burstInHand = burst == null;
            for (int guard = 0; guard < PatienceFrames && Time.time - released < 3.2f; guard++)
            {
                yield return null;
                float since = Time.time - released;
                int drawn = 0;
                foreach (string name in tracked)
                {
                    ParticleSystem system = Part(fx, name);
                    foreach (ParticleSystem.Particle particle in Alive(fx, name))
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
                                Size = particle.startSize3D.y,
                                Width = particle.startSize3D.x * facing,
                                First = size,
                                Life = particle.startLifetime,
                            };
                        }

                        piece.Gone = since;
                        piece.Furthest = Mathf.Max(piece.Furthest, forward);
                        piece.Height = particle.position.y - feet.y;
                        piece.Most = Mathf.Max(piece.Most, size);
                        piece.Last = size;
                    }
                }

                List<ParticleSystem.Particle> thrown = Alive(fx, debris);
                if (since < kickedWithin)
                {
                    cast.Kicked = Mathf.Max(cast.Kicked, thrown.Count);
                }

                cast.Falling = Mathf.Max(cast.Falling, thrown.FindAll(each => each.totalVelocity.y < 0f).Count);
                int left = Alive(fx, lingers).Count;
                cast.MostLingering = Mathf.Max(cast.MostLingering, left);
                cast.Lingered |= drawn == 0 && cast.Pieces[tracked[0]].Count > 0 && left > 0;
                foreach (ParticleSystem.Particle flash in burst == null ? new List<ParticleSystem.Particle>() : Alive(fx, burst))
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

            // A mark's drawing fills 952 of its 1024 pixels, and Unity draws a piece lying flat at 0.707 of its size. Ice's reaches at least as far as its wave.
            bool wave = cast.Pieces.ContainsKey("Spikes");
            float end = wave ? cast.Of("Spikes").Max(spike => spike.Forward) + 1.5f : cast.Reach;
            List<ParticleSystem.Particle> marks = Alive(fx, "Mark");
            marks.Sort((a, b) => (a.position.x * facing).CompareTo(b.position.x * facing));
            float From(ParticleSystem.Particle mark, int side) =>
                (mark.position.x - feet.x) * facing + side * Mathf.Abs(mark.startSize3D.x) * 0.707f * 952f / 2048f;
            if (marks.Count == 0 || marks[0].startSize3D.x * facing < 0f || Mathf.Abs(From(marks[0], -1)) > 0.05f || Mathf.Abs(From(marks[marks.Count - 1], 1) - end) > (wave ? 1.5f : 0.05f))
            {
                cast.Wrong.Add($"Player {id}'s {fx.name} left {marks.Count} marks on the floor, not from them out to {end:F2}.");
            }

            foreach (ParticleSystem part in fx.GetComponentsInChildren<ParticleSystem>())
            {
                if (part.particleCount > 0 && part.name != "Mark")
                {
                    cast.Wrong.Add($"Player {id}'s {fx.name} left {part.name} behind for good.");
                }
            }
        }

        /// <summary>One player casts Fire's line or Air's gust, checked beat by beat: its bursts erupt from just ahead of the caster out to
        /// the cast's reach as a wave, each living its one life, behind a rush as long as the reach, this many of whose 768 pixels are
        /// drawn. Fire's embers rise off it; Air's leaves fall and outlast it.</summary>
        private IEnumerator CastAndCheckLine(CharacterActor player, string row, string thrown, float drawn)
        {
            var cast = new Cast();
            yield return WatchSignature(cast, player, new[] { row, "Rush" }, thrown, 0.6f, thrown, row == "Blasts" ? null : "Burst");
            int id = cast.Id;
            float reach = cast.Reach;
            List<string> wrong = cast.Wrong;
            List<Piece> blasts = cast.Of(row);
            List<Piece> rush = cast.Of("Rush");
            if (blasts.Count < 3 || rush.Count != 1)
            {
                wrong.Add($"Player {id}'s line erupted {blasts.Count} bursts and {rush.Count} rushes.");
            }
            else
            {
                blasts.Sort((a, b) => a.Forward.CompareTo(b.Forward));
                float furthest = blasts[blasts.Count - 1].Furthest;
                if (blasts[0].Forward <= 0f || (row == "Whirls" && blasts.Exists(whirl => whirl.Width < 0f)))
                {
                    wrong.Add($"Player {id}'s line erupted behind them, or a whirl turns back toward them.");
                }

                if (furthest < reach - 0.5f || furthest > reach)
                {
                    wrong.Add($"Player {id}'s line ends {furthest:F2} out; their cast hits to {reach:F2}.");
                }

                // Its width is negative when it faces the wrong way.
                float half = rush[0].Width * drawn / 2f / 768f;
                if (Mathf.Abs(rush[0].Forward - half) > 0.05f || rush[0].Forward + half < reach || rush[0].Forward + half > reach + 0.3f)
                {
                    wrong.Add($"Player {id}'s rush runs from {rush[0].Forward - half:F2} to {rush[0].Forward + half:F2}; their cast hits to {reach:F2}.");
                }

                float ran = blasts[blasts.Count - 1].Born - blasts[0].Born;
                if (ran < 0.15f || ran > 0.3f)
                {
                    wrong.Add($"Player {id}'s line ran out to its end in {ran:F2} s, not as a wave over a fifth of a second.");
                }

                if (blasts.Exists(blast => Mathf.Abs(blast.Gone - blast.Born - 0.6f) > 0.1f))
                {
                    wrong.Add($"Player {id}'s bursts do not each live 0.6 s.");
                }
            }

            if (cast.Kicked < 4)
            {
                wrong.Add($"Player {id}'s line has only {cast.Kicked} {thrown} in the air.");
            }

            if (row == "Blasts" ? cast.Falling > cast.Kicked / 4 : cast.Falling < 3 || !cast.Lingered)
            {
                wrong.Add($"{cast.Falling} of the {cast.Kicked} {thrown} over Player {id}'s line fell, and {(cast.Lingered ? "some" : "none")} outlasted it.");
            }

            Assert.That(wrong, Is.Empty, string.Join(" ", wrong));
            yield return Steps(30);
        }

        /// <summary>One player casts Earth's wall, checked beat by beat: chips burst from the hand; rocks erupt out of
        /// the floor from the caster out to the cast's reach, growing toward it, up to a crest of pillars taller than
        /// any rock, with smaller rocks fanned out in front; pebbles are kicked up and fall; then every piece
        /// crumbles back into the floor, and pale dust lingers after the wall is gone.</summary>
        private IEnumerator CastAndCheckEarthWall(CharacterActor player)
        {
            var cast = new Cast();
            yield return WatchSignature(cast, player, new[] { "Rocks", "Crest", "Spire", "SideRocks" },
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
                rocks.Sort((a, b) => a.Size.CompareTo(b.Size));
                float furthest = float.MinValue;
                float firstRock = float.MaxValue;
                float lastPiece = float.MinValue;
                float tallestRock = 0f;
                foreach (Piece rock in rocks)
                {
                    tallestRock = Mathf.Max(tallestRock, rock.Most);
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

                Piece biggest = rocks[rocks.Count - 1];
                if (biggest.Size < 1.3f * rocks[0].Size || biggest.Forward <= rocks[0].Forward)
                {
                    wrong.Add($"Player {id}'s rocks do not grow toward the reach: {rocks[0].Size:F2} at {rocks[0].Forward:F2}, {biggest.Size:F2} at {biggest.Forward:F2}.");
                }

                if (crest.Exists(piece => piece.Most <= tallestRock))
                {
                    wrong.Add($"Player {id}'s crest is no taller than their tallest rock ({tallestRock:F2}).");
                }

                float line = rocks[0].Depth;
                if (sides.FindAll(side => Mathf.Abs(side.Depth - line) >= 0.2f && side.Size < rocks[0].Size).Count < 2)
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

        /// <summary>A copy of the player's character whose element is the one named, worn from now on.</summary>
        internal static CharacterDefinition Wear(CharacterActor player, string element)
        {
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

        private List<ReplicatedEvent> AllEvents() => EventsIn(_guest.Received);

        private int[] RemovedDropIds() =>
            AllEvents().Where(e => e.Kind == ReplicatedEventKind.DropRemoved).Select(e => e.Drop.NetId).ToArray();

        private WorldSnapshot LatestSnapshot() => Read(_guest.Received, NetMessageKind.Snapshot, reader =>
        {
            var snapshot = new WorldSnapshot();
            SnapshotCodec.Read(reader, snapshot);
            return snapshot;
        }).LastOrDefault();

        private static readonly PropertyInfo Paid = typeof(EnemyActor).GetProperty("IsPaid", Hidden);

        private static string Told(EnemyActor slime) =>
            $"{slime.Definition.name} at {slime.Health.Current / slime.Health.Max:0.00}, element {slime.Spec.Tuning.Element.Value}, holds {slime.CarriedDrop.DefinitionId}, elite {slime.IsElite}, paid {Paid.GetValue(slime)}";

        private IEnumerator Grab(EnemyActor champion, CharacterActor wanted, CharacterActor other)
        {
            _hostInput.Release();
            yield return Until(() => champion.Phase == EnemyPhase.Approach && wanted.Condition.GraceSteps == 0, "it never came for them again");
            LeaveAlone(champion);
            Place(other, champion.Position + Vector3.left * (other.Condition.IsDown ? 2.6f : 3.8f));
            Place(wanted, champion.Position + Vector3.left * 3f);
            yield return Until(() => champion.Phase == EnemyPhase.Full || champion.Phase == EnemyPhase.Recovery, "its blow never came");
            yield return Steps(2);
            Assert.That(wanted.Condition.IsSwallowed || wanted.Condition.IsDown, Is.True, "It did not grab the nearer one who stands.");
        }

        private static void Strike(EnemyActor slime) =>
            typeof(EnemyActor).GetMethod("ApplyHit", Hidden).Invoke(slime, new object[] { default(HitResult), false });

        private List<EnemyActor> Standing() => _driver.Targets.Ordered.OfType<EnemyActor>().ToList();

        /// <summary>Counts this many into an arena whose own waves are all out, and has every roll come up with an element.</summary>
        private StageRun CountIn(int slimes)
        {
            StageRun run = _runner.Run;
            typeof(StageRun).GetField("_nextWave", Hidden).SetValue(run, run.Spec.Arenas[0].WaveCount);
            run.OnEnemiesSpawned(slimes);
            typeof(SimulationDriver).GetField("_noElementShare", Hidden).SetValue(_driver, 0f);
            return run;
        }
    }

    /// <summary>The host's first step waits for the guest.</summary>
    public sealed class OnlineLaunchHoldSmokeTests : SmokeFixture
    {
        [UnityTest]
        public IEnumerator The_host_holds_its_first_step_until_the_guest_has_loaded()
        {
            yield return OpenFrontDoor("online-hold");
            NetSession net = HostOverLoopback(out LoopbackTransport guestSide);
            HeadlessGuest guest = HeadlessGuest.Join(guestSide);
            guest.AutoReady = false;
            yield return UntilFrames(() => net.IsConnected && guest.IsWelcomed, "the handshake never finished");

            FrontendFlow flow = Object.FindAnyObjectByType<FrontendFlow>();
            yield return UntilFrames(() => flow.State.IsReady(1), "the guest never readied in the lobby");
            flow.State.Confirm(0);
            flow.State.Confirm(0);
            yield return Launch(flow);

            var driver = Object.FindAnyObjectByType<SimulationDriver>();
            var runner = Object.FindAnyObjectByType<StageRunner>();
            yield return UntilFrames(() => runner.IsStageLoaded, "the stage never streamed in");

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
            Assert.That(Object.FindAnyObjectByType<UI.Combat.NetBanner>().Line, Does.Contain("load"), "The host stands still and is not told why.");

            guest.Ready(0);
            yield return UntilFrames(() => driver.Frame > 10, "The guest reported ready and the host never started");

            RemoteCommandSource remote = Object.FindAnyObjectByType<RemoteCommandSource>();
            Assert.That(remote, Is.Not.Null);
            Assert.That(remote.Stream.Buffered, Is.LessThanOrEqualTo(NetProtocol.InputBufferMax),
                "What the guest sent during the hold is being replayed at double speed.");
        }
    }
}
