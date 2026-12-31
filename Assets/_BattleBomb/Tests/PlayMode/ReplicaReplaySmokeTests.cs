using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BattleBomb.Core.Chapters;
using BattleBomb.Core.Combat;
using BattleBomb.Core.Enemies;
using BattleBomb.Core.Feel;
using BattleBomb.Core.Items;
using BattleBomb.Core.Movement;
using BattleBomb.Core.Net;
using BattleBomb.Core.Players;
using BattleBomb.Gameplay.Characters;
using BattleBomb.Gameplay.Net;
using BattleBomb.Gameplay.Session;
using BattleBomb.Gameplay.Simulation;
using BattleBomb.Gameplay.World;
using BattleBomb.Platform.Net;
using BattleBomb.UI.Frontend;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace BattleBomb.Tests.PlayMode
{
    /// <summary>
    /// D45's tripwire for the mirror: a hosted fight is recorded — what the host
    /// sent and where everything truly was — then replayed into a guest machine, whose picture must
    /// match the truth at the frame it is drawing. Tolerances allow for drawing between snapshots two
    /// steps apart; a forgotten field, a wrong id, or a stuck replica is far outside them.
    /// </summary>
    public sealed class ReplicaReplaySmokeTests : SmokeFixture
    {
        /// <summary>Shorter than it takes a slime to be left alone, so only the two the case sets walking can merge.</summary>
        private const int RecordSteps = EnemyBrain.LeftAloneSteps - 10;
        private const float PlayerTolerance = 0.3f;
        private const float EnemyTolerance = 0.5f;

        /// <summary>The <c>Stepped</c> subscribers a guest is known to carry, each vetted: it either
        /// only reads, or returns early on a replica (the runner). A new one fails this until someone
        /// decides which it is.</summary>
        private static readonly string[] VettedGuestSubscribers =
        {
            "StageRunner", "ChestScreenHost", "PauseMenu", "ResultsScreen", "CastTell", "FightSounds", "WorldInteractable", "LessonHud",
        };

        private readonly Dictionary<int, Truth> _truth = new Dictionary<int, Truth>();
        private readonly HashSet<int> _jumps = new HashSet<int>();
        private readonly List<SoundId> _heard = new List<SoundId>();
        private readonly Dictionary<int, (string Size, ElementId Element, int Item)> _rolled = new Dictionary<int, (string Size, ElementId Element, int Item)>();

        [UnityTest]
        public IEnumerator A_replayed_host_run_draws_what_the_host_simulated()
        {
            List<(int Frame, byte[] Payload)> recording = null;
            yield return Record(r => recording = r);
            Assert.That(recording.Count, Is.GreaterThan(RecordSteps / 4), "Almost nothing was recorded.");

            yield return OpenFrontDoor("replay-guest");

            var playback = new PlaybackTransport(recording);
            NetSession.FindOrCreate().Join(playback, "playback");
            GameSession.Find().Net.PredictsOwnKnight = false;

            NetGuest guest = null;
            yield return UntilFrames(() => (guest = Object.FindAnyObjectByType<NetGuest>()) != null, "the guest never loaded the host's run");
            var driver = Object.FindAnyObjectByType<SimulationDriver>();

            AssertSteppedSubscribersAreVetted(driver);

            var heard = new List<SoundId>();
            System.Action<SoundId> hear = heard.Add;
            SoundBoard.Asked += hear;
            int compared = 0;
            int enemiesCompared = 0;
            bool sawAnElement = false;
            bool sawAnItem = false;
            bool sawItWhole = false;
            bool sawItComeApart = false;
            bool sawTwoWalk = false;
            bool sawAShotGrowOne = false;
            bool sawTheBigOneGrow = false;
            Vector3? champion = null;
            var bar = Object.FindAnyObjectByType<BattleBomb.UI.Combat.BossBar>();
            bool sawItsBar = false;
            var growth = new HashSet<(string Size, bool IsSwelling)>();
            var drawn = new HashSet<int>();
            float worstPlayer = 0f;
            float worstEnemy = 0f;
            for (int guard = 0; guard < 6000 && !playback.DrawnBy(guest); guard++)
            {
                yield return null;
                float render = guest.RenderFrame;
                if (render < 1f || NearAJump(render) || !TryTruthAt(render, out Vector3 one, out Vector3 two, out Dictionary<int, Vector3> enemies))
                {
                    continue;
                }

                foreach (CharacterActor actor in driver.Characters.Ordered)
                {
                    Vector3 expected = actor.PlayerId.Value == 0 ? one : two;
                    worstPlayer = Mathf.Max(worstPlayer, Planar(actor.Position - expected));
                }

                EnemyActor[] shown = Object.FindObjectsByType<EnemyActor>();
                int Shown(string size) => System.Array.FindAll(shown, enemy => enemy.Definition.name == size && !enemy.IsElite).Length;
                sawItWhole |= Shown("SlimeBrute") == 1;
                sawItComeApart |= sawItWhole && (Shown("SlimeBrute"), Shown("SlimeRanged")) == (0, 2);
                var cast = Cast();
                sawTheBigOneGrow |= cast.Any(one => one.Size == 0.75f);
                bool HostHad(System.Func<Truth, bool> it) =>
                    Enumerable.Range(Mathf.FloorToInt(render) - 2, 5).Any(step => _truth.TryGetValue(step, out Truth then) && it(then));
                int[] ids = shown.Select(enemy => enemy.NetId).OrderBy(id => id).ToArray();
                Assert.That(HostHad(then => then.Enemies.Keys.OrderBy(id => id).SequenceEqual(ids)), Is.True, $"At {render} the host never had {string.Join(" ", ids)} and no other.");
                Assert.That(HostHad(then => then.Cast.Select(one => one.Who).SequenceEqual(cast.Select(one => one.Who)))
                    && cast.All(here => HostHad(then => then.Cast.Any(host => (host.Who, host.Facing, host.Pose) == (here.Who, here.Facing, here.Pose)
                        && Planar(host.At - here.At) < PlayerTolerance && Mathf.Abs(host.Size - here.Size) < 0.02f))),
                    Is.True, $"At {render} the host did not have {string.Join(" ", cast)} on its stage.");

                foreach (EnemyActor enemy in shown)
                {
                    if (enemy.NetId > 0 && enemies.TryGetValue(enemy.NetId, out Vector3 at))
                    {
                        worstEnemy = Mathf.Max(worstEnemy, Planar(enemy.Position - at));
                        enemiesCompared++;
                        Assert.That(Rolled(enemy), Is.EqualTo(_rolled[enemy.NetId]),
                            "The guest has an enemy of another size or element, or with another item in it, than the host.");
                        growth.Add((enemy.IsElite ? enemy.Definition.name : "ordinary", enemy.SwellFraction > 0.5f));
                        sawTwoWalk |= enemy.Phase == EnemyPhase.Merging;
                        sawAShotGrowOne |= enemy.Phase == EnemyPhase.Growing && !enemy.IsElite;
                        sawAnElement |= !enemy.Spec.Tuning.Element.IsNone;
                        sawAnItem |= PictureIn(enemy) != null && PictureIn(enemy) == driver.ItemIcons.For(_rolled[enemy.NetId].Item, QualityRank.Clean).Drawing;
                    }
                }

                champion = shown.FirstOrDefault(enemy => enemy.Definition.name == "Champion")?.Position ?? champion;
                sawItsBar |= bar.IsShowing;
                drawn.Add(Mathf.FloorToInt(render));
                compared++;
            }

            SoundBoard.Asked -= hear;
            foreach (SoundId sound in _heard.Concat(heard).Distinct())
            {
                int host = _heard.Count(one => one == sound);
                Assert.That(heard.Count(one => one == sound), Is.EqualTo(host).Within(1 + host / 10), $"The host asked for {sound} {host} times.");
            }

            Assert.That(_heard, Is.SupersetOf(new[] { SoundId.SlimeTell, SoundId.SlimeBlow, SoundId.Hurt, SoundId.DropPop, SoundId.AlienShot }), "The host's fight was too quiet to prove anything.");
            Assert.That(playback.DrawnBy(guest), Is.True,
                "The replica never drew the end of the recording: a picture stuck on one step compares only with itself.");
            Assert.That(drawn.Count, Is.GreaterThan(RecordSteps / 4), "The replica drew too few of the host's steps to prove it follows them.");
            Assert.That(driver.Characters.Ordered.Count, Is.EqualTo(2), "The replica does not hold both players.");
            Assert.That(enemiesCompared, Is.GreaterThan(0), "No replica enemy was ever matched to the truth by its id.");
            Assert.That(sawAnElement, Is.True, "No enemy rolled an element, so nothing proves one crosses.");
            Assert.That(sawAnItem, Is.True, "The guest never saw the item inside an elite.");
            Assert.That(sawItWhole && sawItComeApart, Is.True, "The guest never saw the large slime come apart.");
            Assert.That((sawTwoWalk, sawAShotGrowOne, sawTheBigOneGrow), Is.EqualTo((true, true, true)), "The guest never saw two small ones walk together, or the alien's shot grow one, or its last the big one.");
            Assert.That(growth, Is.SupersetOf(new[] { ("SlimeGrunt", true), ("SlimeRanged", false) }), "The guest never saw the elite grow into the next size.");
            Assert.That(champion.HasValue && sawItsBar && !bar.IsShowing, Is.True, "The guest never saw the champion and its bar come and go.");
            AssertItsEnd(champion.Value);
            AssertSteppedSubscribersAreVetted(driver);
            Assert.That(compared, Is.GreaterThan(100), "The replica drew almost nothing worth comparing.");
            Assert.That(worstPlayer, Is.LessThan(PlayerTolerance), $"A replica player was {worstPlayer:F2} from the truth.");
            Assert.That(worstEnemy, Is.LessThan(EnemyTolerance), $"A replica enemy was {worstEnemy:F2} from the truth.");
        }

        /// <summary>The way out of the big slime, as the host had it: the guest sees both swim, the squeeze before anyone flies, and
        /// both on the host's own arc down to where they land.</summary>
        [UnityTest]
        public IEnumerator A_replayed_launch_shows_the_squeeze_and_flies_both_along_the_hosts_arc()
        {
            yield return OpenFrontDoor("launch-host");
            HostOverLoopback(out LoopbackTransport guestSide);
            HeadlessGuest guest = HeadlessGuest.Join(guestSide);
            guest.Clock = () => _driver != null ? _driver.Frame : 0;
            guest.Held = CommandButtons.Jump;
            GameSession.Find().Progress.SetResume("chapter-1", 2, 0);
            yield return LaunchTheHost(players: 2, ChapterOne);
            _hostInput.Set(Vector2.zero, CommandButtons.Jump);
            Place(_host, new Vector3(9f, 0f, 2f));
            Place(_guestBody, new Vector3(9f, 0f, -2f));
            yield return Steps(4);
            int first = _driver.Frame;
            _driver.Stepped += frame => _truth[frame] = Truth.Of(_driver, _rolled);
            yield return Until(() => _runner.Run.ArenaIndex == 1 && _host.IsGrounded && _guestBody.IsGrounded, "the slime never threw them both out");
            yield return Steps(10);
            Object.Destroy(guest.gameObject);
            Object.Destroy(GameSession.Find().gameObject);
            yield return null;

            yield return OpenFrontDoor("launch-guest");
            // The first picture and who stands in it reach the guest while its stage still loads, as on a slow PC.
            int launch = guest.Recorded.FindIndex(each => each.Payload[0] == (byte)NetMessageKind.Launch);
            byte[] picture = guest.Recorded.First(each => each.Payload[0] == (byte)NetMessageKind.Snapshot).Payload;
            guest.Recorded.Insert(launch + 1, (guest.Recorded[launch].Frame, Events(ReplicatedEvent.OfCue(new BeatCue { Kind = BeatCueKind.Appear, Who = 0, Value = 100 }))));
            guest.Recorded.Insert(launch + 1, (guest.Recorded[launch].Frame, picture));
            yield return JoinRecording(guest.Recorded, first);
            IReadOnlyList<CharacterActor> both = _driver.Characters.Ordered;
            var seen = new List<string>();
            float worst = 0f;
            for (int guard = 0; guard < PatienceFrames && !_playback.DrawnBy(_replica); guard++)
            {
                yield return null;
                seen.Add(both.All(knight => knight.IsGrounded) ? "standing" : !both.All(knight => knight.IsSwimming) ? "flying" : Cast().Any(one => one.Pose == 1) ? "squeezed" : "swimming");
                worst = TryTruthAt(_replica.RenderFrame, out Vector3 host, out Vector3 partner, out _)
                    ? Mathf.Max(worst, Vector3.Distance(both[0].Position, host), Vector3.Distance(both[1].Position, partner)) : worst;
            }

            Assert.That(string.Join(" ", seen.Distinct()), Does.EndWith("squeezed flying standing"), "The guest did not see them squeezed, thrown and down, in that order.");
            Assert.That(worst, Is.LessThan(PlayerTolerance), $"A replica knight was {worst:F2} from the host's.");
        }

        /// <summary>The first picture of the road the guest sees has both of them aboard, as on the host's screen.</summary>
        [UnityTest]
        public IEnumerator A_replayed_ride_is_under_the_loading_screen_until_both_are_aboard()
        {
            yield return OpenFrontDoor("ride-host");
            HostOverLoopback(out LoopbackTransport guestSide);
            HeadlessGuest guest = HeadlessGuest.Join(guestSide);
            guest.Clock = () => _driver != null ? _driver.Frame : 0;
            GameSession.Find().Progress.SetResume("chapter-1", 0, -1);
            FrontendFlow flow = Object.FindAnyObjectByType<FrontendFlow>();
            yield return UntilFrames(() => flow.State.IsReady(1), "the guest never readied in the lobby");
            flow.State.Confirm(0);
            flow.State.Confirm(0);
            yield return Launch(flow, ChapterOne);
            _driver = Object.FindAnyObjectByType<SimulationDriver>();
            _runner = Object.FindAnyObjectByType<StageRunner>();
            yield return UntilFrames(() => _driver.Frame > 60, "the run never started");
            Assert.That((_runner.StageIndex, _runner.Run.Beats != null, Cast().Length), Is.EqualTo((0, true, 1)), "No carriage came for the host.");
            Object.Destroy(guest.gameObject);
            Object.Destroy(GameSession.Find().gameObject);
            yield return null;

            yield return OpenFrontDoor("ride-guest");
            // Its stage is there before the first picture of the host's reaches it.
            int first = guest.Recorded.FindIndex(each => each.Payload[0] == (byte)NetMessageKind.Snapshot);
            List<(int Frame, byte[] Payload)> arrived = guest.Recorded.GetRange(0, first);
            NetSession.FindOrCreate().Join(new PlaybackTransport(arrived), "playback");
            GameSession.Find().Net.PredictsOwnKnight = false;
            yield return UntilFrames(() => (_runner = Object.FindAnyObjectByType<StageRunner>()) != null && _runner.IsStageLoaded, "the guest never loaded the host's stage");
            yield return null;
            yield return null;
            Assert.That(GameObject.Find("Loading Screen"), Is.Not.Null, "The guest sees the road with nobody aboard.");
            arrived.AddRange(guest.Recorded.Skip(first));
            yield return UntilFrames(() => GameObject.Find("Loading Screen") == null, "the loading screen never went");
            float ride = Object.FindAnyObjectByType<StagePerformer>().Position.x;
            Assert.That(Object.FindAnyObjectByType<SimulationDriver>().Characters.Ordered.Max(knight => Mathf.Abs(knight.Position.x - ride)), Is.LessThan(1.5f), "Somebody was not aboard.");
        }

        /// <summary>A hosted fight with spawns on and nobody pressing anything but the guest's stick:
        /// enemies walk, swing, stagger players, maybe wipe them — everything a snapshot must carry.</summary>
        private IEnumerator Record(System.Action<List<(int Frame, byte[] Payload)>> done)
        {
            yield return OpenFrontDoor("replay-host");

            HostOverLoopback(out LoopbackTransport guestSide);
            HeadlessGuest guest = HeadlessGuest.Join(guestSide);
            yield return UntilFrames(() => guest.IsWelcomed, "the handshake never finished");

            SimulationDriver driver = null;
            guest.Clock = () => driver != null ? driver.Frame : 0;

            FrontendFlow flow = Object.FindAnyObjectByType<FrontendFlow>();
            yield return UntilFrames(() => flow.State.IsReady(1), "the guest never readied in the lobby");
            flow.State.Confirm(0);
            flow.State.Confirm(0);
            yield return Launch(flow, ChapterOne);
            driver = Object.FindAnyObjectByType<SimulationDriver>();
            DisableDevices();

            driver.Stepped += frame =>
            {
                Truth now = Truth.Of(driver, _rolled);
                if (_truth.TryGetValue(frame - 1, out Truth before))
                {
                    if (now.JumpedFrom(before))
                    {
                        _jumps.Add(frame);
                    }

                    // One taken out in a step still stands until the step is over: from then on it is not there.
                    before.Enemies.Keys.Except(now.Enemies.Keys).ToList().ForEach(id => before.Enemies.Remove(id));
                }

                _truth[frame] = now;
            };
            guest.Move = new Vector2(0.4f, 0.2f);
            System.Action<SoundId> hear = _heard.Add;
            SoundBoard.Asked += hear;

            int stop = 0;
            EnemyActor[] pair = null;
            for (int i = 0; i < 20000 && (stop == 0 || driver.Frame < stop); i++)
            {
                if (stop == 0 && driver.Frame > 0)
                {
                    stop = driver.Frame + RecordSteps;
                    EnemyActor elite = Spawn("SlimeGrunt", driver.Characters.Ordered[0].Position + new Vector3(4f, 0f, 0f), 8, 1, 0, rollsElement: true);
                    Hold(elite, 3);
                    Object.FindAnyObjectByType<StageRunner>().Grow(elite);
                    EnemyActor large = Spawn("SlimeBrute", driver.Characters.Ordered[0].Position + new Vector3(7f, 0f, 0f), 1, 1, 2, rollsElement: true);
                    Beat(large);
                    Beat(Spawn("Champion", driver.Characters.Ordered[0].Position + new Vector3(12f, 0f, 0f), 1, 3, 0));
                }
                else if (driver.Frame == stop - 360)
                {
                    Place(driver.Characters.Ordered[0], new Vector3(4f, 0f, 1f));
                }
                else if (pair == null && _truth.Values.Any(then => then.Cast.Length > 0) && Cast().Length == 0)
                {
                    pair = new[] { 0f, 3f }.Select(side => Spawn("SlimeGrunt", new Vector3(driver.Bounds.MinX + side, 0f, 0f), 1, 1, 0)).ToArray();
                    System.Array.ForEach(pair, LeaveAlone);
                }

                yield return null;
            }

            Assert.That(Cast().Length == 0 && pair?.All(slime => slime == null) == true, Is.True, "The alien never left, or a wipe brought it back, or the two never joined, so the guest has nothing to show of it.");
            SoundBoard.Asked -= hear;
            done(new List<(int Frame, byte[] Payload)>(guest.Recorded));
            Object.Destroy(guest.gameObject);
            Object.Destroy(GameSession.Find().gameObject);
            yield return null;
        }

        private bool TryTruthAt(float render, out Vector3 one, out Vector3 two, out Dictionary<int, Vector3> enemies)
        {
            int from = Mathf.FloorToInt(render);
            one = default;
            two = default;
            enemies = null;
            if (!_truth.TryGetValue(from, out Truth a) || !_truth.TryGetValue(from + 1, out Truth b))
            {
                return false;
            }

            float t = render - from;
            one = Vector3.Lerp(a.One, b.One, t);
            two = Vector3.Lerp(a.Two, b.Two, t);
            enemies = new Dictionary<int, Vector3>();
            foreach (KeyValuePair<int, Vector3> entry in a.Enemies)
            {
                enemies[entry.Key] = b.Enemies.TryGetValue(entry.Key, out Vector3 next)
                    ? Vector3.Lerp(entry.Value, next, t)
                    : entry.Value;
            }

            return true;
        }

        /// <summary>A step in which something moved further than its tolerance — a teleport, a respawn
        /// after a wipe, a hard knockback — is drawn between snapshots two steps apart and read from the
        /// truth between two steps: both right, and up to half that move apart for a frame or two. Those
        /// frames prove nothing either way; <c>GuestReplicaSmokeTests</c> pins the snap itself.</summary>
        private bool NearAJump(float render)
        {
            int from = Mathf.FloorToInt(render);
            for (int frame = from - NetProtocol.SnapshotEverySteps; frame <= from + 1 + NetProtocol.SnapshotEverySteps; frame++)
            {
                if (_jumps.Contains(frame))
                {
                    return true;
                }
            }

            return false;
        }

        private static void AssertSteppedSubscribersAreVetted(SimulationDriver driver)
        {
            FieldInfo backing = typeof(SimulationDriver).GetField("Stepped", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(backing, Is.Not.Null, "SimulationDriver.Stepped is no longer a field-like event; update this check.");
            var stepped = backing.GetValue(driver) as System.Delegate;
            if (stepped == null)
            {
                return;
            }

            foreach (System.Delegate handler in stepped.GetInvocationList())
            {
                string type = handler.Target != null ? handler.Target.GetType().Name : handler.Method.DeclaringType.Name;
                Assert.That(VettedGuestSubscribers, Does.Contain(type),
                    $"{type} subscribes to Stepped on a guest. Decide whether it changes the simulation: if it " +
                    "does, it must be host-only or return early on a replica; then add it to VettedGuestSubscribers.");
            }
        }

        private static (string, ElementId, int) Rolled(EnemyActor enemy) =>
            (enemy.Definition.name, enemy.Spec.Tuning.Element, enemy.CarriedDrop.DefinitionId);

        /// <summary>Everyone performing a beat, as they stand.</summary>
        private static (string Who, Vector3 At, Facing Facing, int Pose, float Size)[] Cast() => Object.FindObjectsByType<StagePerformer>()
            .Select(one => (one.name, one.Position, one.Facing, one.Pose, one.Size)).OrderBy(one => one.name).ToArray();

        /// <summary>Distance on the ground plane — the replica's height between snapshots is the one
        /// thing interpolation legitimately shaves off an arc.</summary>
        private static float Planar(Vector3 delta) => new Vector2(delta.x, delta.z).magnitude;

        private readonly struct Truth
        {
            public readonly Vector3 One;
            public readonly Vector3 Two;
            public readonly Dictionary<int, Vector3> Enemies;
            public readonly (string Who, Vector3 At, Facing Facing, int Pose, float Size)[] Cast;

            private Truth(Vector3 one, Vector3 two, Dictionary<int, Vector3> enemies)
            {
                One = one;
                Two = two;
                Enemies = enemies;
                Cast = Cast();
            }

            public static Truth Of(SimulationDriver driver, Dictionary<int, (string, ElementId, int)> rolled)
            {
                Vector3 one = default;
                Vector3 two = default;
                foreach (CharacterActor actor in driver.Characters.Ordered)
                {
                    if (actor.PlayerId.Value == 0)
                    {
                        one = actor.Position;
                    }
                    else
                    {
                        two = actor.Position;
                    }
                }

                var enemies = new Dictionary<int, Vector3>();
                foreach (SimTarget target in driver.Targets.Ordered)
                {
                    if (target is EnemyActor enemy && enemy.NetId > 0)
                    {
                        enemies[enemy.NetId] = enemy.Position;
                        rolled[enemy.NetId] = Rolled(enemy);
                    }
                }

                return new Truth(one, two, enemies);
            }

            public bool JumpedFrom(Truth before)
            {
                if (Planar(One - before.One) > PlayerTolerance || Planar(Two - before.Two) > PlayerTolerance)
                {
                    return true;
                }

                foreach (KeyValuePair<int, Vector3> entry in Enemies)
                {
                    if (before.Enemies.TryGetValue(entry.Key, out Vector3 was) && Planar(entry.Value - was) > EnemyTolerance)
                    {
                        return true;
                    }
                }

                return false;
            }
        }
    }
}
