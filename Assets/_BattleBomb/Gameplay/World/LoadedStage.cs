using System.Collections.Generic;
using BattleBomb.Core.Chapters;
using BattleBomb.Gameplay.Characters;
using BattleBomb.Gameplay.Data;
using BattleBomb.Gameplay.World.Markers;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BattleBomb.Gameplay.World
{
    /// <summary>
    /// One stage while it is in the world: the geometry scene it lives in, the run deciding its
    /// flow, the markers read out of that scene, and the props placed into it.
    /// </summary>
    /// <remarks>
    /// Through the airlock (D48) two of these exist at once, so each owns its own scene rather
    /// than being loose fields on the runner: two sets of those can disagree about what is loaded.
    /// Finishing one is swapping an object, and unloading cannot skip a scene: no flag is left to be wrong.
    /// </remarks>
    internal sealed class LoadedStage
    {
        private readonly List<ArenaMarker> _arenas = new List<ArenaMarker>();
        private readonly List<CheckpointRoomMarker> _rooms = new List<CheckpointRoomMarker>();
        private readonly List<NpcMarker> _npcs = new List<NpcMarker>();
        private readonly List<GameObject> _props = new List<GameObject>();

        /// <summary>
        /// Where a stage scene is authored to put its first arena's left edge. Nothing at runtime
        /// depends on it — <see cref="AdoptAt"/> measures the real marker and only falls back to
        /// this — but it is the convention every stage scene is built to, and the acceptance suite
        /// holds them to it so the fixture's hand-authored numbers keep meaning what they say.
        /// It lives here, with the measurement, and <see cref="StageRunner"/> re-exports it for the
        /// tests, which cannot see an internal type.
        /// </summary>
        internal const float AuthoredFirstArenaMinX = -8f;

        internal LoadedStage(StageDefinition definition, StageRun run, int stageIndex, int generation)
        {
            Definition = definition;
            Run = run;
            StageIndex = stageIndex;
            Generation = generation;
        }

        internal StageDefinition Definition { get; }

        internal StageRun Run { get; }

        /// <summary>Where this stage sits in its chapter.</summary>
        internal int StageIndex { get; }

        /// <summary>The launch this stage belongs to. A scene that finishes loading after its
        /// launch was abandoned unloads itself instead of taking the runner over.</summary>
        internal int Generation { get; }

        internal Scene Scene { get; private set; }

        /// <summary>How far along X the scene was slid so its first arena meets the exit of the
        /// stage before it. Zero for the stage a chapter starts on.</summary>
        internal float OffsetX { get; private set; }

        /// <summary>The scene is loaded, placed, and its markers read. Until then this is only a
        /// plan: a run with nowhere to happen.</summary>
        internal bool IsReady { get; private set; }

        internal StageExitMarker Exit { get; private set; }

        internal PlayerSpawnMarker Spawn { get; private set; }

        /// <summary>Who is performing here. They stand in this scene and go with it, so a stage left behind keeps them in view.</summary>
        internal Dictionary<byte, StagePerformer> Cast { get; } = new Dictionary<byte, StagePerformer>();

        internal int ArenaMarkerCount => _arenas.Count;

        /// <summary>Takes the loaded scene as authored, without moving it.</summary>
        internal void Adopt(Scene scene)
        {
            Scene = scene;
            CollectMarkers(scene);
            IsReady = true;
        }

        /// <summary>
        /// Adopts the scene and slides it along X so its first arena begins where the stage
        /// before it ended (D48). The offset is measured from the scene's own arena 0 rather
        /// than assumed, so a stage authored somewhere other than the usual origin still lands
        /// against the exit instead of two stages' width away from it.
        /// </summary>
        internal void AdoptAt(Scene scene, float firstArenaMinX)
        {
            Adopt(scene);
            ArenaMarker first = Arena(0);
            float authored = first != null ? first.MinX : AuthoredFirstArenaMinX;
            Shift(firstArenaMinX - authored);
        }

        internal ArenaMarker Arena(int index) =>
            index >= 0 && index < _arenas.Count ? _arenas[index] : null;

        internal CheckpointRoomMarker RoomAfter(int arenaIndex)
        {
            if (arenaIndex < 0)
            {
                return null;
            }

            for (int i = 0; i < _rooms.Count; i++)
            {
                if (_rooms[i].AfterArena == arenaIndex)
                {
                    return _rooms[i];
                }
            }

            return null;
        }

        /// <summary>Where the spot of that name is (<see cref="NpcMarker"/>).</summary>
        internal Vector3 Spot(string spot)
        {
            NpcMarker marker = _npcs.Find(each => each.name == spot);
            Debug.Assert(marker != null, $"Stage {Definition.name}: a beat's cue names the spot '{spot}', which its scene does not have.");
            return marker != null ? marker.transform.position : Vector3.zero;
        }

        internal TrainingDummy DummyAt(int propIndex)
        {
            if (propIndex < 0 || propIndex >= _props.Count || _props[propIndex] == null)
            {
                return null;
            }

            TrainingDummy dummy = _props[propIndex].GetComponent<TrainingDummy>();
            return dummy != null && dummy.PropIndex == propIndex ? dummy : null;
        }

        /// <summary>Puts a chest, a dummy, and where the stage asks for one a shopkeeper into
        /// every checkpoint room this stage's arenas call for (D42/D43). The scene says where
        /// they would go; the stage asset says whether they do. Then everyone with a seat sits down.</summary>
        internal void SpawnProps(GameObject chest, GameObject dummy, GameObject shopkeeper)
        {
            StageSpec spec = Run.Spec;
            for (int i = 0; i < _rooms.Count; i++)
            {
                CheckpointRoomMarker room = _rooms[i];
                if (room.AfterArena < 0 || room.AfterArena >= spec.ArenaCount)
                {
                    continue;
                }

                ArenaSpec arena = spec.Arenas[room.AfterArena];
                if (!arena.CheckpointAfter)
                {
                    continue;
                }

                Place(chest, room.ChestPosition);
                GameObject placed = Place(dummy, room.DummyPosition);
                TrainingDummy target = placed != null ? placed.GetComponent<TrainingDummy>() : null;
                if (target != null)
                {
                    target.SetPlace(StageIndex, _props.Count - 1, room.Bounds);
                }
                if (arena.ShopkeeperAfter)
                {
                    Place(shopkeeper, room.ShopkeeperPosition);
                }
            }

            foreach (NpcMarker npc in _npcs)
            {
                Place(npc.Npc, npc.transform.position);
            }
        }

        /// <summary>Everything this scene draws, widened a little, measured when the stage is retired;
        /// null when it draws nothing.</summary>
        internal Bounds? Drawn { get; private set; }

        /// <summary>
        /// The players walked out (D48): from this step nothing here is the simulation's. The markers
        /// are forgotten and every prop leaves its registry now, as a destroy would, but the scene and
        /// the props' pictures stay until <see cref="Unload"/>, so a room still on screen does not
        /// vanish from it.
        /// </summary>
        internal void Retire()
        {
            for (int i = 0; i < _props.Count; i++)
            {
                if (_props[i] == null)
                {
                    continue;
                }

                foreach (TrainingDummy dummy in _props[i].GetComponentsInChildren<TrainingDummy>())
                {
                    dummy.enabled = false;
                }

                foreach (WorldInteractable interactable in _props[i].GetComponentsInChildren<WorldInteractable>())
                {
                    interactable.enabled = false;
                }
            }

            _arenas.Clear();
            _rooms.Clear();
            _npcs.Clear();
            Exit = null;
            Spawn = null;
            IsReady = false;
            Drawn = MeasureDrawn();
        }

        private Bounds? MeasureDrawn()
        {
            if (!Scene.IsValid() || !Scene.isLoaded)
            {
                return null;
            }

            Bounds? drawn = null;
            foreach (GameObject root in Scene.GetRootGameObjects())
            {
                foreach (Renderer part in root.GetComponentsInChildren<Renderer>())
                {
                    if (drawn is Bounds sofar)
                    {
                        sofar.Encapsulate(part.bounds);
                        drawn = sofar;
                    }
                    else
                    {
                        drawn = part.bounds;
                    }
                }
            }

            if (drawn is Bounds all)
            {
                all.Expand(1f);
                return all;
            }

            return null;
        }

        /// <summary>Everything this stage put into the world goes with it. Safe on a stage whose
        /// scene never finished loading: there is nothing to unload yet, and the load's own
        /// completion will find its generation stale and clean up after itself.</summary>
        internal void Unload()
        {
            for (int i = 0; i < _props.Count; i++)
            {
                if (_props[i] != null)
                {
                    Object.Destroy(_props[i]);
                }
            }

            _props.Clear();
            _arenas.Clear();
            _rooms.Clear();
            _npcs.Clear();
            Exit = null;
            Spawn = null;
            IsReady = false;
            Drawn = null;

            if (Scene.IsValid() && Scene.isLoaded)
            {
                SceneManager.UnloadSceneAsync(Scene);
            }

            Scene = default;
        }

        /// <summary>
        /// Everything the runner reads out of this scene, read once, from this scene alone.
        /// Through the airlock two stages are loaded at once and both carry a full set of
        /// markers; an unscoped search would let the stage ahead answer for the one the players
        /// are still standing in.
        /// </summary>
        private void CollectMarkers(Scene scene)
        {
            _arenas.Clear();
            _rooms.Clear();
            _npcs.Clear();
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                _arenas.AddRange(root.GetComponentsInChildren<ArenaMarker>(true));
                _rooms.AddRange(root.GetComponentsInChildren<CheckpointRoomMarker>(true));
                _npcs.AddRange(root.GetComponentsInChildren<NpcMarker>(true));
            }

            _arenas.Sort((a, b) => a.Index.CompareTo(b.Index));
            Exit = FindInScene<StageExitMarker>(scene);
            Spawn = FindInScene<PlayerSpawnMarker>(scene);
        }

        private void Shift(float offsetX)
        {
            if (Mathf.Approximately(offsetX, 0f))
            {
                return;
            }

            foreach (GameObject root in Scene.GetRootGameObjects())
            {
                root.transform.position += new Vector3(offsetX, 0f, 0f);
            }

            OffsetX += offsetX;
        }

        /// <summary>The marker says where on the floor a prop stands; the prefab's own Y says how
        /// far above that floor its body sits. Throwing the prefab's height away would bury a
        /// chest to its lid.</summary>
        internal GameObject Place(GameObject prefab, Vector3 at)
        {
            if (prefab == null)
            {
                return null;
            }

            at.y += prefab.transform.localPosition.y;
            GameObject go = Object.Instantiate(prefab, at, Quaternion.identity);
            SceneManager.MoveGameObjectToScene(go, Scene);
            _props.Add(go);
            return go;
        }

        private static T FindInScene<T>(Scene scene) where T : Component
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                T found = root.GetComponentInChildren<T>(true);
                if (found != null)
                {
                    return found;
                }
            }

            return null;
        }
    }
}
