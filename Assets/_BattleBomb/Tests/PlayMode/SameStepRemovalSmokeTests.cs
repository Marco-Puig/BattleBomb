using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BattleBomb.Core.Chapters;
using BattleBomb.Core.Players;
using BattleBomb.Core.Progression;
using BattleBomb.Gameplay.Characters;
using BattleBomb.Gameplay.Items;
using BattleBomb.Gameplay.Simulation;
using BattleBomb.Gameplay.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace BattleBomb.Tests.PlayMode
{
    /// <summary>
    /// Whatever the simulation removes is gone from the step it is removed
    /// in, not from the end of the frame. The driver runs up to five steps a frame; on Unity 6 a
    /// <c>Destroy</c> runs <c>OnDisable</c> — where every actor, dummy and interactable leaves its
    /// registry — at once, though the object itself lingers to the frame's end. These cases pin that:
    /// if an upgrade ever deferred it again, they go red here instead of as a hitch on the host.
    /// Every case forces five steps a frame — the life of any machine under 60 fps — and checks from
    /// inside the step.
    /// </summary>
    public sealed class SameStepRemovalSmokeTests : SmokeFixture
    {
        private const float FiveStepsAFrame = 5f / 60f;

        private ScriptedCommandSource _partnerInput;
        private readonly List<string> _violations = new List<string>();

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            yield return Load(MachineScene);
            _driver = Object.FindAnyObjectByType<SimulationDriver>();
            _runner = Object.FindAnyObjectByType<StageRunner>();
            _violations.Clear();
            _host = _driver.Characters.Ordered[0];
            _hostInput = Drive(_host);
            _partnerInput = Drive(_driver.Characters.Ordered[1]);
            yield return UntilFrames(() => _runner.IsStageLoaded, "the fixture stage never streamed in");
            Time.captureDeltaTime = FiveStepsAFrame;
        }

        [UnityTest]
        public IEnumerator A_cleared_attempts_enemies_are_gone_from_the_step_it_resets()
        {
            yield return Until(() => Enemies().Count > 0, "no wave ever spawned");

            var lastSeen = new List<EnemyActor>();
            var oldBrood = new List<EnemyActor>();
            bool reset = false;
            int resetFrame = -1;

            System.Action onReset = () =>
            {
                reset = true;
                resetFrame = _driver.Frame;
                oldBrood.AddRange(lastSeen);
            };
            System.Action<int> onStep = frame =>
            {
                if (reset)
                {
                    foreach (EnemyActor enemy in Enemies())
                    {
                        if (oldBrood.Contains(enemy))
                        {
                            _violations.Add($"step {frame}: {enemy.name}, cleared by the reset, is still a target");
                        }
                    }
                }

                lastSeen.Clear();
                lastSeen.AddRange(Enemies());
            };
            System.Action<HitEvent> onHit = hit =>
            {
                if (reset && hit.Attacker is EnemyActor enemy && oldBrood.Contains(enemy))
                {
                    _violations.Add($"{enemy.name}, cleared by the reset, landed a hit after it");
                }
            };

            _driver.AttemptReset += onReset;
            _driver.Stepped += onStep;
            _driver.HitLanded += onHit;
            try
            {
                _driver.DebugDownPlayers();
                yield return Until(() => reset && _driver.Frame > resetFrame + 20, "the attempt never reset");
            }
            finally
            {
                _driver.AttemptReset -= onReset;
                _driver.Stepped -= onStep;
                _driver.HitLanded -= onHit;
            }

            Assert.That(oldBrood, Is.Not.Empty, "No enemy existed when the attempt reset, so nothing was tested.");
            Assert.That(_violations, Is.Empty, string.Join("\n", _violations));
        }

        [UnityTest]
        public IEnumerator A_despawned_corpse_is_gone_from_the_step_it_despawns()
        {
            yield return Until(() => Enemies().Count > 0, "no wave ever spawned");

            var deaths = new List<Vector3>();
            int kills = 0;
            System.Action<EnemyActor> onDeath = beaten =>
            {
                deaths.Add(beaten.Position);
                kills++;
            };
            System.Action<int> onStep = frame =>
            {
                foreach (Vector3 at in deaths)
                {
                    foreach (EnemyActor enemy in Enemies())
                    {
                        Vector3 delta = enemy.Position - at;
                        if (enemy.IsDepleted && new Vector2(delta.x, delta.z).sqrMagnitude < 1e-6f)
                        {
                            _violations.Add($"step {frame}: the corpse at {at} is still a target after it despawned");
                        }
                    }
                }

                deaths.Clear();
            };

            _driver.EnemyDied += onDeath;
            _driver.Stepped += onStep;
            try
            {
                yield return FightUntil(() => kills > 0);
            }
            finally
            {
                _driver.EnemyDied -= onDeath;
                _driver.Stepped -= onStep;
            }

            Assert.That(kills, Is.GreaterThan(0), "Player one never killed anything, so nothing was tested.");
            Assert.That(_violations, Is.Empty, string.Join("\n", _violations));
        }

        [UnityTest]
        public IEnumerator Every_corpse_whose_beat_ends_in_a_step_is_settled_in_that_step_in_order_and_pays_both_players()
        {
            yield return Until(() => Living().Count >= 3, "no wave of three ever spawned");

            // Depleted together, between two frames, so all their dying beats end in the same step.
            List<EnemyActor> doomed = Living();
            XpLedger paid = XpLedger.Fresh;
            XpCurve curve = _driver.Characters.Ordered[0].GetComponent<PlayerInventory>().Curve;
            foreach (EnemyActor enemy in doomed)
            {
                Beat(enemy);
                paid = paid.Earn(1.5f * enemy.Spec.XpReward, curve);
            }

            typeof(SimulationDriver).GetMethod("SetEncounter", Hidden)
                .Invoke(_driver, new object[] { EncounterInputs.From(TierSpec.Defaults[1], _runner.Run.Spec) });

            typeof(SimulationDriver).GetProperty("PaysEach", Hidden).SetValue(_driver, true);
            Hold(doomed[0], BalonsSword);
            var settled = new List<EnemyActor>();
            var lying = new List<int>();
            var steps = new List<int>();
            System.Action<EnemyActor> onDeath = beaten =>
            {
                settled.Add(beaten);
                lying.Add(_driver.Pickups.Count);
                steps.Add(_driver.Frame);
            };

            _driver.EnemyDied += onDeath;
            try
            {
                yield return Until(() => settled.Count >= doomed.Count, "the doomed wave never finished dying");
            }
            finally
            {
                _driver.EnemyDied -= onDeath;
            }

            Assert.That(steps, Is.All.EqualTo(steps[0]),
                "Corpses whose beats ended together were settled across several steps: the walk skipped " +
                "the enemy behind each despawned corpse.");
            Assert.That(settled, Is.EqualTo(doomed),
                "The corpses were not settled in registry order, so the loot stream drew out of order.");
            List<PlayerInventory> bags = new List<CharacterActor>(_driver.Characters.Ordered)
                .ConvertAll(player => player.GetComponent<PlayerInventory>());
            Assert.That(bags.ConvertAll(bag => bag.Ledger), Is.EqualTo(new[] { paid, paid }), "Hard pays each player 1.5 times the XP.");
            Assert.That(lying[1] - lying[0], Is.EqualTo(2), "With the switch on, an elite pays each of two players.");
        }

        /// <summary>From the step a stage is left, nothing in it can be hit or opened; it stays drawn until the camera has
        /// passed it, and then it unloads.</summary>
        [UnityTest]
        public IEnumerator A_left_stage_is_out_of_play_from_that_step_and_drawn_until_the_camera_has_passed_it()
        {
            QuietTheArena();
            Scene left = default;
            Bounds[] drawn = null;
            int dummiesLeft = 0;
            int DummiesLeft() => _driver.Targets.Ordered.Count(target => target is TrainingDummy && target.gameObject.scene == left);
            _runner.StageCompleted += stage =>
            {
                left = _runner.StageScene;
                drawn = LeftStage.Drawn(left);
                dummiesLeft = DummiesLeft();
            };
            _driver.Stepped += frame =>
            {
                if (left.IsValid() && DummiesLeft() > 0)
                {
                    _violations.Add($"step {frame}: a dummy from the stage left behind is still a target");
                }
            };
            yield return PushRight(() => _runner.StageIndex == 1, "stage two, through the airlock", PartnerMove, 2 * PatienceSteps);
            Assert.That(dummiesLeft, Is.GreaterThan(0), "The stage left behind had no dummy, so nothing was tested.");
            List<WorldInteractable> leftBehind = Object.FindObjectsByType<WorldInteractable>().Where(thing => thing.gameObject.scene == left).ToList();
            Assert.That(leftBehind, Is.Not.Empty, "The stage left behind had no chest or shopkeeper, so nothing was tested.");
            Assert.That(leftBehind, Has.None.Matches<WorldInteractable>(thing => thing.isActiveAndEnabled), "A thing in the stage left behind can still be opened.");

            bool seenAfterHandOver = false;
            yield return PushRight(() =>
            {
                bool inView = LeftStage.Shown(drawn);
                seenAfterHandOver |= inView;
                if (!left.isLoaded && inView)
                {
                    _violations.Add($"step {_driver.Frame}: the stage left behind unloaded while the camera still showed it");
                }

                return !left.isLoaded;
            }, "the end of the stage left behind, once the camera had passed it", PartnerMove);
            Assert.That(seenAfterHandOver, Is.True, "The stage left behind was already out of view at the hand-over, so nothing was tested.");
            Assert.That(_violations, Is.Empty, string.Join("\n", _violations));
        }

        private void PartnerMove(Vector2 stick) => _partnerInput.Set(stick, CommandButtons.None);

        private List<EnemyActor> Enemies() => _driver.Targets.Ordered.OfType<EnemyActor>().Where(enemy => enemy.IsConfigured).ToList();

        private List<EnemyActor> Living() => Enemies().Where(enemy => !enemy.IsDepleted).ToList();

        /// <summary>Player one walks to the nearest living enemy and swings until something dies.</summary>
        private IEnumerator FightUntil(System.Func<bool> done)
        {
            int deadline = _driver.Frame + PatienceSteps;
            for (int guard = 0; guard < FrameCeiling && _driver.Frame < deadline && !done(); guard++)
            {
                EnemyActor target = Living().OrderBy(enemy => (enemy.Position - _host.Position).sqrMagnitude).FirstOrDefault();
                if (target == null)
                {
                    _hostInput.Release();
                }
                else
                {
                    Vector3 to = target.Position - _host.Position;
                    to.y = 0f;
                    bool swing = to.magnitude <= 1.2f && (_driver.Frame / 6) % 2 == 0;
                    Vector2 move = to.magnitude > 1.2f
                        ? new Vector2(Mathf.Clamp(to.x, -1f, 1f), Mathf.Clamp(to.z, -1f, 1f))
                        : new Vector2(Mathf.Sign(to.x) * 0.05f, 0f);
                    _hostInput.Set(move, swing ? CommandButtons.Light : CommandButtons.None);
                }

                yield return null;
            }

            _hostInput.Release();
        }
    }
}
