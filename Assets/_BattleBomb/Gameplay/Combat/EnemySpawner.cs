using System.Collections.Generic;
using BattleBomb.Core.Combat;
using BattleBomb.Core.Items;
using BattleBomb.Core.Net;
using BattleBomb.Core.Spatial;
using BattleBomb.Gameplay.Characters;
using BattleBomb.Gameplay.Data;
using UnityEngine;

namespace BattleBomb.Gameplay.Combat
{
    /// <summary>
    /// Puts enemies into the world when the stage runner says a wave is due (D48) and tracks
    /// its brood so an attempt reset can clear it. It decides nothing: what spawns,
    /// how many, where, and how tough all arrive as arguments from <see cref="World.StageRunner"/>,
    /// which got them from <see cref="Core.Chapters.StageRun"/> and the tier.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class EnemySpawner : MonoBehaviour
    {
        [Tooltip("Prefab carrying an EnemyActor and its placeholder body.")]
        [SerializeField] private GameObject _enemyPrefab;

        [Tooltip("Driver the elite roll and the reset come from. Leave empty to find the one in the scene.")]
        [SerializeField] private Simulation.SimulationDriver _driver;

        /// <summary>How far past the arena's edge a wave that is thrown in starts, and how long the first of it is in the air.</summary>
        private const float FromBeyond = 4f;
        private const int ArrivalSteps = 36;

        private readonly List<GameObject> _brood = new List<GameObject>();
        private int _serial;

        /// <summary>Network ids. Unlike <see cref="_serial"/> this never resets: a wipe or an airlock
        /// must not hand a new enemy an id an old one still holds on the guest's screen.</summary>
        private int _nextNetId;

        /// <summary>
        /// Clears the arena: every enemy still standing goes, and the variation seed starts over.
        /// Called by the attempt reset and by the stage runner at a launch and at every
        /// airlock hand-over, so the D28 seed is an offset into one stage rather than a counter
        /// that climbs for as long as the machine has been running.
        /// </summary>
        internal void ResetBrood()
        {
            for (int i = 0; i < _brood.Count; i++)
            {
                if (_brood[i] != null)
                {
                    Destroy(_brood[i]);
                }
            }

            _brood.Clear();
            _serial = 0;
        }

        /// <summary>
        /// Spawns one wave across the arena's points, cycling through them after those already here. Returns how many
        /// actually appeared, which is what the stage run counts as alive. Disabled (the smoke
        /// suites quiet the arena this way) it spawns nothing and says so.
        /// </summary>
        internal int SpawnWave(
            EnemyDefinition definition, int count, IReadOnlyList<Vector3> points,
            float healthMultiplier, float damageMultiplier, int stageIndex = -1, int rosterIndex = -1,
            bool rollsElement = false, int elites = 0, int alreadyHere = 0)
        {
            if (!enabled || definition == null || count <= 0 || points == null || points.Count == 0)
            {
                return 0;
            }

            if (_enemyPrefab == null)
            {
                Debug.LogError($"{name}: no enemy prefab assigned — nothing can spawn.", this);
                return 0;
            }

            // The dead are already gone from the world; drop them from the list too, or a
            // chapter's worth of waves leaves it holding hundreds of nulls to walk on a reset.
            for (int i = _brood.Count - 1; i >= 0; i--)
            {
                if (_brood[i] == null)
                {
                    _brood.RemoveAt(i);
                }
            }

            for (int i = 0; i < count; i++)
            {
                int place = i + alreadyHere;
                Vector3 at = points[place % points.Count];
                at.z += ((place / points.Count) % 3 - 1) * 1.2f;

                // The elite draw happens here, before the body exists to be looked at (D22).
                ItemInstance carried = default;
                bool isElite = !definition.Swallows && elites >= 0 && _driver.RollEliteSpawn(i < elites, out carried);
                EnemyActor arrived = Spawn(
                    definition, at, healthMultiplier, damageMultiplier, stageIndex, rosterIndex,
                    rollsElement ? _driver.RollElement() : null, isElite, carried);
                if (_driver.Trials.FallsIn && !definition.Swallows)
                {
                    ArenaBounds arena = _driver.Bounds;
                    at.x = at.x < arena.Center.x ? arena.MinX - FromBeyond : arena.MaxX + FromBeyond;
                    arrived.ArriveFrom(at, ArrivalSteps + place % 4 * 6, _driver.StepDuration);
                }
            }

            return count;
        }

        /// <summary>
        /// Puts the two pieces of a beaten enemy where it stood: side by side, clear of each other, inside the
        /// arena, fresh and in its element. They are never elite and they owe nothing, because the whole was paid
        /// for. They first act in the next step. Returns how many appeared.
        /// </summary>
        internal int Split(EnemyActor beaten, float healthMultiplier, float damageMultiplier, int stageIndex, int rosterIndex)
        {
            EnemyDefinition piece = beaten.Definition.SplitsInto;
            ArenaBounds arena = _driver.Bounds;
            float aside = piece.BodyRadius;
            Vector3 at = beaten.Position;
            at.x = Mathf.Clamp(at.x, arena.MinX + aside, arena.MaxX - aside);
            for (int side = -1; side <= 1; side += 2)
            {
                Spawn(
                    piece, at + new Vector3(side * aside, 0f, 0f), healthMultiplier, damageMultiplier,
                    stageIndex, rosterIndex, beaten.Spec.Tuning.Element).IsPaid = true;
            }

            return 2;
        }

        /// <summary>Puts the next size up where one has finished growing, or between two that have met, with its item and its
        /// element. One with none takes the other's, or rolls its own.</summary>
        internal void Grow(
            EnemyActor grown, EnemyActor other, float healthMultiplier, float damageMultiplier, int stageIndex, int rosterIndex)
        {
            ElementId element = (grown.Spec.Tuning.Element.IsNone ? other : grown).Spec.Tuning.Element;
            Spawn(
                grown.Definition.GrowsInto, Vector3.Lerp(grown.Position, other.Position, 0.5f), healthMultiplier, damageMultiplier,
                stageIndex, rosterIndex, element.IsNone ? _driver.RollElement() : element, grown.IsElite, grown.CarriedDrop)
                .TakeOver(grown, other);
        }

        private EnemyActor Spawn(
            EnemyDefinition definition, Vector3 at, float healthMultiplier, float damageMultiplier,
            int stageIndex, int rosterIndex, ElementId? element, bool isElite = false, in ItemInstance carried = default)
        {
            _serial++;
            GameObject go = Instantiate(_enemyPrefab, at, Quaternion.identity, transform);
            go.name = $"{definition.name} {_serial:000}{(isElite ? " (Elite)" : string.Empty)}";
            _brood.Add(go);
            EnemyActor actor = go.GetComponent<EnemyActor>();
            actor.Configure(definition, _serial, isElite, carried, healthMultiplier, damageMultiplier, element, _driver.Encounter.KnowsMore, HoldsWindups(isElite));
            actor.SetOrigin(++_nextNetId, stageIndex, rosterIndex);
            return actor;
        }

        private bool HoldsWindups(bool isElite) => _driver.Trials.Holds(isElite, _driver.Encounter.HealthMultiplier > 1f);

        /// <summary>
        /// The guest's copy of an enemy the host spawned: the same prefab and archetype, configured at
        /// face value — health, tier and elite toughness all arrive in every snapshot, so none of them
        /// is recomputed here. Its element is the one the host rolled. An elite holds a stand-in with only
        /// its item's id, which is all its picture needs; the real item drops from the host.
        /// </summary>
        internal EnemyActor ReplicaSpawn(EnemyDefinition definition, in EnemySnapshot snapshot)
        {
            if (_enemyPrefab == null || definition == null)
            {
                return null;
            }

            GameObject go = Instantiate(_enemyPrefab, snapshot.Motor.Position, Quaternion.identity, transform);
            go.name = $"{definition.name} {snapshot.NetId:000}";
            EnemyActor actor = go.GetComponent<EnemyActor>();
            if (actor == null)
            {
                Destroy(go);
                return null;
            }

            ItemInstance carried = snapshot.CarriedItem != 0 ? ItemWire.StandIn(snapshot.CarriedItem) : default;
            actor.Configure(definition, 0, snapshot.IsElite, carried, 1f, 1f, snapshot.Element, holdsWindups: HoldsWindups(snapshot.IsElite));
            actor.SetOrigin(snapshot.NetId, snapshot.StageIndex, snapshot.RosterIndex);
            _brood.Add(go);
            return actor;
        }

        /// <summary>Gone from the host's world: gone from the guest's, at once — deactivated first so it
        /// leaves every registry now, not at the end of the frame.</summary>
        internal void ReplicaDespawn(EnemyActor actor)
        {
            if (actor == null)
            {
                return;
            }

            _brood.Remove(actor.gameObject);
            actor.gameObject.SetActive(false);
            Destroy(actor.gameObject);
        }

        private void OnEnable()
        {
            _driver = Simulation.SimulationDriver.Find(_driver);

            if (_driver == null)
            {
                Debug.LogError($"{name}: no SimulationDriver in the scene — no wave can spawn.", this);
                return;
            }

            _driver.AttemptReset += ResetBrood;
        }

        private void OnDisable()
        {
            if (_driver != null)
            {
                _driver.AttemptReset -= ResetBrood;
            }
        }
    }
}
