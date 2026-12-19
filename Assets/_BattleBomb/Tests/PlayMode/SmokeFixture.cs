using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using BattleBomb.Core.Combat;
using BattleBomb.Core.Items;
using BattleBomb.Core.Net;
using BattleBomb.Core.Players;
using BattleBomb.Core.Progression;
using BattleBomb.Core.Saves;
using BattleBomb.Gameplay.Characters;
using BattleBomb.Gameplay.Combat;
using BattleBomb.Gameplay.Data;
using BattleBomb.Gameplay.Loot;
using BattleBomb.Gameplay.Net;
using BattleBomb.Gameplay.Players;
using BattleBomb.Gameplay.Session;
using BattleBomb.Gameplay.Simulation;
using BattleBomb.Gameplay.World;
using BattleBomb.Platform;
using BattleBomb.Platform.Net;
using BattleBomb.Presentation.Effects;
using BattleBomb.UI.Frontend;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace BattleBomb.Tests.PlayMode
{
    /// <summary>
    /// What the smoke suites share: the front door, the launch, a script in a player's hands, the waits, the walk onto a
    /// spot, and leaving nothing behind for the next case. Waits count <see cref="SimulationDriver.Frame"/> rather than
    /// render frames, because a test renders far faster than the simulation steps and a press shorter than a step is never
    /// sampled.
    /// </summary>
    public abstract class SmokeFixture
    {
        protected const string MachineScene = "Gameplay";
        protected const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;

        /// <summary>The tavern's people who cheer a sale: the barkeep and his two patrons.</summary>
        protected const int TavernFolk = 3;

        /// <summary>Simulation steps any one wait may take.</summary>
        protected const int PatienceSteps = 3000;

        /// <summary>Render frames a wait may take while no step is coming: a scene loading, or a paused world.</summary>
        protected const int PatienceFrames = 6000;

        /// <summary>Render frames no wait may pass, so a stalled simulation cannot hang the run.</summary>
        protected const int FrameCeiling = 30000;

        protected SimulationDriver _driver;
        protected StageRunner _runner;
        protected CharacterActor _host;
        protected CharacterActor _guestBody;
        private protected ScriptedCommandSource _hostInput;
        protected MemorySaveStore _store;

        [UnityTearDown]
        public IEnumerator Close()
        {
            foreach (HeadlessGuest guest in Object.FindObjectsByType<HeadlessGuest>(FindObjectsInactive.Include))
            {
                Object.Destroy(guest.gameObject);
            }

            GameSession session = GameSession.Find();
            if (session != null)
            {
                Object.Destroy(session.gameObject);
            }

            yield return null;
        }

        /// <summary>A session that saves to memory, never to the player's disk. Made before the front door loads, which
        /// reads the save as it wakes.</summary>
        protected GameSession NewSession(string saveName)
        {
            _store = new MemorySaveStore();
            GameSession session = GameSession.FindOrCreate();
            session.Store = _store;
            session.SaveName = saveName;
            return session;
        }

        protected IEnumerator OpenFrontDoor(string saveName)
        {
            NewSession(saveName);
            yield return Load("Frontend");
        }

        /// <summary>The suites' arenas are quiet, so a case that needs enemies puts them in by hand and gets the last one
        /// back. A wave's first row stands 1.2 nearer the camera than it is told to.</summary>
        protected static EnemyActor Spawn(string name, Vector3 at, int count = 1, int stage = -1, int roster = -1, bool rollsElement = false)
        {
            at.z += 1.2f;
            var definition = UnityEditor.AssetDatabase.LoadAssetAtPath<EnemyDefinition>($"Assets/_BattleBomb/Data/Enemies/{name}.asset");
            Assert.That(definition, Is.Not.Null, $"There is no {name} to spawn.");
            var spawner = Object.FindAnyObjectByType<EnemySpawner>();
            typeof(EnemySpawner).GetMethod("SpawnWave", Hidden)
                .Invoke(spawner, new object[] { definition, count, new List<Vector3> { at }, 1f, 1f, stage, roster, rollsElement });
            return spawner.transform.GetChild(spawner.transform.childCount - 1).GetComponent<EnemyActor>();
        }

        /// <summary>Makes an enemy an elite with one item in it, or an ordinary one with none.</summary>
        protected static void Hold(EnemyActor enemy, int item)
        {
            typeof(EnemyActor).GetField("_isElite", Hidden).SetValue(enemy, item != 0);
            typeof(EnemyActor).GetField("_carriedDrop", Hidden).SetValue(enemy, item != 0 ? ItemWire.StandIn(item) : default);
        }

        /// <summary>Takes all of an enemy's health, so its dying beat starts.</summary>
        protected static void Beat(EnemyActor enemy) => Hurt(enemy, 1e6f);

        protected static void Hurt(EnemyActor enemy, float damage) =>
            typeof(EnemyActor).GetMethod("ApplyStatusDamage", Hidden).Invoke(enemy, new object[] { damage });

        /// <summary>The picture drawn inside an enemy, or null.</summary>
        protected static Sprite PictureIn(EnemyActor enemy)
        {
            var shown = enemy.GetComponentInChildren<SpriteRenderer>();
            return shown != null ? shown.sprite : null;
        }

        /// <summary>Loads a scene alone, gives it one frame to load and one for every OnEnable, and takes the devices
        /// out of the loop, so no stray press drives it.</summary>
        protected static IEnumerator Load(string scene)
        {
            SceneManager.LoadScene(scene, LoadSceneMode.Single);
            yield return null;
            yield return null;
            DisableDevices();
        }

        /// <summary>A host listening over the loopback, and the side its guest joins from.</summary>
        protected static NetSession HostOverLoopback(out LoopbackTransport guestSide)
        {
            LoopbackTransport.CreatePair(out LoopbackTransport hostSide, out guestSide);
            NetSession net = NetSession.FindOrCreate();
            net.Host(hostSide);
            return net;
        }

        protected static IEnumerator Launch(FrontendFlow flow)
        {
            flow.State.Launch(flow.Selection.CanLaunch);
            yield return UntilFrames(() => SceneManager.GetActiveScene().name == MachineScene, "the machine never loaded");
        }

        /// <summary>Finds the loaded machine, quiets its arena and waits for its stage.</summary>
        protected IEnumerator TakeTheMachine()
        {
            _driver = Object.FindAnyObjectByType<SimulationDriver>();
            _runner = Object.FindAnyObjectByType<StageRunner>();
            Assert.That(_driver, Is.Not.Null, "The machine has no SimulationDriver.");
            Assert.That(_runner, Is.Not.Null, "The machine has no StageRunner.");
            QuietTheArena();
            yield return UntilFrames(() => _runner.IsStageLoaded, "the stage never streamed in");
        }

        /// <summary>Launches a host from its front door, its guest already ready if it has one, and takes its hands.</summary>
        protected IEnumerator LaunchTheHost(int players)
        {
            FrontendFlow flow = Object.FindAnyObjectByType<FrontendFlow>();
            yield return UntilFrames(() => players == 1 || flow.State.IsReady(1), "the guest never readied in the lobby");
            flow.State.Confirm(0);
            flow.State.Confirm(0);
            yield return Launch(flow);
            yield return null;
            yield return null;
            yield return TakeTheMachine();
            yield return UntilFrames(() => _driver.Frame > 5, "the run never started, or the host is still waiting for its guest");

            IReadOnlyList<CharacterActor> actors = _driver.Characters.Ordered;
            Assert.That(actors.Count, Is.EqualTo(players), "A guest wakes the second seat and nobody else does (D59).");
            _host = actors[0];
            _guestBody = players > 1 ? actors[1] : null;
            DisableDevices();
            _hostInput = Drive(_host);
        }

        /// <summary>No enemy stands or spawns, so a stray grunt cannot turn a wiring check red. The run still announces its
        /// waves and counts them cleared, so every gate opens on schedule (D48).</summary>
        protected void QuietTheArena()
        {
            _runner.SpawnsEnabled = false;
            foreach (EnemyActor enemy in Object.FindObjectsByType<EnemyActor>(FindObjectsInactive.Include))
            {
                Object.Destroy(enemy.gameObject);
            }
        }

        /// <summary>Puts a script in a player's hands: the same <see cref="IPlayerCommandSource"/> a device is (rule 3), so
        /// what it presses goes through the real command pipe.</summary>
        private protected ScriptedCommandSource Drive(CharacterActor actor)
        {
            _driver.Players.Unregister(actor.PlayerId);
            var source = actor.gameObject.AddComponent<ScriptedCommandSource>();
            source.Bind(actor.PlayerId.Value);
            _driver.Players.Register(source);
            return source;
        }

        protected static void DisableDevices()
        {
            foreach (InputSystemCommandSource device in
                Object.FindObjectsByType<InputSystemCommandSource>(FindObjectsInactive.Include))
            {
                device.enabled = false;
            }
        }

        /// <summary>What draws this player's signature cast.</summary>
        protected static SignatureFx FxOf(CharacterActor player)
        {
            SignatureFx fx = SignatureFx.For(Object.FindObjectsByType<SignatureFx>(FindObjectsInactive.Exclude), player.Element);
            Assert.That(fx, Is.Not.Null, $"Nothing draws Player {player.PlayerId.Value}'s signature cast.");
            return fx;
        }

        /// <summary>A plain knife of the best rank that still draws this player's signature in the look given.</summary>
        protected static ItemInstance KnifeFor(CharacterActor player, int look)
        {
            SignatureFx fx = FxOf(player);
            var rank = (QualityRank)(QualityTable.RankCount - 1);
            while (rank > QualityRank.Nothing && fx.LookOf(rank) != look)
            {
                rank--;
            }

            return new ItemInstance(new ItemIdentity(7, "Knife", ItemSlot.Weapon, WeaponClass.Sword), rank, default, null, requiredLevel: 1);
        }

        /// <summary>What a host sends a guest when Player 1, its partner, puts this on.</summary>
        protected static byte[] PartnerWearing(in ItemInstance item)
        {
            var bag = new Inventory();
            bag.Add(item, 99);
            bag.TryEquip(0, 99);
            var writer = new NetWriter();
            ParticipantCodec.Write(writer, 0, 3, false, SaveMapper.Participant(
                bag.Sack, Wallet.Empty, new CharacterState(ElementId.None, XpLedger.Fresh, bag), withSack: false));
            return writer.ToArray();
        }

        /// <summary>The pieces alive in every system of this name, whatever they are drawn with.</summary>
        protected static List<ParticleSystem.Particle> Alive(Component fx, string name)
        {
            var particles = new List<ParticleSystem.Particle>();
            foreach (ParticleSystem system in fx.GetComponentsInChildren<ParticleSystem>())
            {
                if (system.name == name)
                {
                    var buffer = new ParticleSystem.Particle[system.particleCount];
                    system.GetParticles(buffer);
                    particles.AddRange(buffer);
                }
            }

            return particles;
        }

        protected static int Cheering()
        {
            int cheering = 0;
            foreach (Renderer face in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude))
            {
                cheering += face.sharedMaterial != null && face.sharedMaterial.name.Contains("head-cheer") ? 1 : 0;
            }

            return cheering;
        }

        protected static bool SceneLoaded(string name)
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

        protected List<int> PickupIds()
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

        /// <summary>Waits until the simulation has advanced this many steps. A paused world ends the wait, and so does
        /// leaving the machine: neither has a step coming.</summary>
        protected IEnumerator Steps(int steps)
        {
            int target = _driver.Frame + steps;
            for (int guard = 0; guard < FrameCeiling && _driver != null && _driver.Frame < target; guard++)
            {
                yield return null;
                if (_driver.PausedForScreen)
                {
                    yield break;
                }
            }
        }

        /// <summary>One press of a button or push of the stick: held for enough steps to be sampled, then let go well
        /// before a menu would repeat it.</summary>
        private protected IEnumerator Tap(ScriptedCommandSource input, Vector2 stick, CommandButtons buttons)
        {
            input.Set(stick, buttons);
            yield return Steps(3);
            input.Release();
            yield return Steps(2);
        }

        /// <summary>Waits on the simulation's steps, or on render frames while a screen holds it paused.</summary>
        protected IEnumerator Until(System.Func<bool> condition, string failure)
        {
            int deadline = _driver.Frame + PatienceSteps;
            int paused = 0;
            for (int guard = 0; guard < FrameCeiling; guard++)
            {
                if (condition())
                {
                    yield break;
                }

                if (_driver.PausedForScreen ? ++paused > PatienceFrames : _driver.Frame >= deadline)
                {
                    break;
                }

                yield return null;
            }

            Assert.Fail($"{failure} (waited {PatienceSteps} steps).");
        }

        /// <summary>Waits on render frames alone, for the moments with no driver to count steps with.</summary>
        protected static IEnumerator UntilFrames(System.Func<bool> condition, string failure)
        {
            for (int guard = 0; guard < PatienceFrames; guard++)
            {
                if (condition())
                {
                    yield break;
                }

                yield return null;
            }

            Assert.Fail($"{failure} (waited {PatienceFrames} frames).");
        }

        /// <summary>Walks a body onto a spot by steering it, never by placing it, so that movement, the arena's bounds
        /// and the spot must all agree: a spot past the bounds stalls the walk and fails with a distance.</summary>
        protected IEnumerator Walk(CharacterActor body, System.Action<Vector2> steer, Vector3 target, float within, string what)
        {
            int deadline = _driver.Frame + PatienceSteps;
            for (int guard = 0; guard < FrameCeiling && _driver.Frame < deadline; guard++)
            {
                Vector3 to = target - body.Position;
                to.y = 0f;
                if (to.magnitude <= within)
                {
                    steer(Vector2.zero);
                    yield return Steps(4);
                    yield break;
                }

                steer(new Vector2(Mathf.Clamp(to.x, -1f, 1f), Mathf.Clamp(to.z, -1f, 1f)));
                yield return null;
            }

            steer(Vector2.zero);
            Assert.Fail($"Player {body.PlayerId.Value} never reached {what}: {PatienceSteps} steps on, "
                + $"{Vector3.Distance(target, body.Position):F2} away.");
        }

        /// <summary>Waits until the guest has drawn the last of a recording, whose last host frame is
        /// <paramref name="end"/>.</summary>
        private protected static IEnumerator PlayToTheEnd(PlaybackTransport playback, NetGuest guest, int end)
        {
            yield return UntilFrames(() => playback.DrawnBy(guest), "The guest never drew the end of the recording");
            Assert.That(guest.NewestHostFrame, Is.EqualTo(end), "The guest never received the whole recording.");
        }
    }
}
