using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BattleBomb.Core.Combat;
using BattleBomb.Core.Enemies;
using BattleBomb.Core.Items;
using BattleBomb.Core.Movement;
using BattleBomb.Core.Net;
using BattleBomb.Core.Players;
using BattleBomb.Core.Progression;
using BattleBomb.Core.Saves;
using BattleBomb.Core.Stats;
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
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace BattleBomb.Tests.PlayMode
{
    /// <summary>
    /// What the smoke suites share: the front door, the launch, a script in a player's hands, the waits, the walk onto a
    /// spot, and leaving nothing behind for the next case. Every drawn frame is one simulation step, with no waiting in
    /// between; waits count <see cref="SimulationDriver.Frame"/>, because a paused or loading world takes none.
    /// </summary>
    public abstract class SmokeFixture
    {
        protected const string MachineScene = "Gameplay";

        /// <summary>What the shopkeepers may say, in the file's order.</summary>
        protected static string[] ShopkeeperLines => System.IO.File.ReadAllLines(Application.dataPath + "/_BattleBomb/Data/Dialogue/shopkeeper-lines.txt");

        /// <summary>Where each stands in the front door's list.</summary>
        protected const int ChapterOne = 0;
        protected const int Fixture = 1;
        protected const int BalonsSword = 14;
        protected const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;

        /// <summary>The tavern's people who cheer a sale: the barkeep and his two patrons.</summary>
        protected const int TavernFolk = 3;

        /// <summary>Simulation steps any one wait may take.</summary>
        protected const int PatienceSteps = 3000;

        /// <summary>Render frames a wait may take while no step is coming: a scene loading, or a paused world.</summary>
        protected const int PatienceFrames = 6000;

        /// <summary>Render frames no wait may pass, so a stalled simulation cannot hang the run.</summary>
        protected const int FrameCeiling = 30000;

        /// <summary>The first host step of a guest's recording, and how far ahead of it the launch goes, so that the guest's
        /// scene load never eats into what it is meant to draw.</summary>
        protected const int Start = 1000;
        protected const int LoadMargin = 120;

        private protected PlaybackTransport _playback;
        protected NetGuest _replica;
        /// <summary>The time one drawn frame takes: exactly one simulation step, however fast the machine draws.</summary>
        protected const float StepSeconds = 1f / 60f;

        protected SimulationDriver _driver;
        protected StageRunner _runner;
        protected CharacterActor _host;
        protected CharacterActor _guestBody;
        private protected ScriptedCommandSource _hostInput;
        protected MemorySaveStore _store;

        [SetUp]
        public void StepOnceAFrame() => Time.captureDeltaTime = StepSeconds;

        [UnityTearDown]
        public IEnumerator Close()
        {
            Time.captureDeltaTime = 0f;
            string pink = PinkInABuild();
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
            Assert.That(pink, Is.Empty, "A build draws these bright pink. Make plain shapes with PlainShape.");
        }

        /// <summary>Everything here that has no material, a broken one, or the render pipeline's default, which only the editor
        /// has.</summary>
        private static string PinkInABuild()
        {
            RenderPipelineAsset pipeline = GraphicsSettings.currentRenderPipeline;
            Material[] editorOnly = { pipeline.defaultMaterial, pipeline.defaultParticleMaterial, pipeline.defaultLineMaterial };
            return string.Join(", ", Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include)
                .Where(each => !(each is ParticleSystemRenderer { renderMode: ParticleSystemRenderMode.None }))
                .Where(each => each.sharedMaterials.Any(worn => worn == null || worn.shader == null || !worn.shader.isSupported
                    || worn.shader.name == "Hidden/InternalErrorShader" || editorOnly.Contains(worn)))
                .Select(each => each.transform.root.name + "/" + each.name).Distinct());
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

        /// <summary>How many of the shop's coins are in the air.</summary>
        protected static int CoinsDrawn(ParticleSystem[] coins) => coins.Sum(system => system.particleCount);

        protected IEnumerator OpenFrontDoor(string saveName)
        {
            NewSession(saveName);
            yield return Load("Frontend");
        }

        /// <summary>The suites' arenas are quiet, so a case that needs enemies puts them in by hand and gets the last one
        /// back, never an elite by chance. A wave's first row stands 1.2 nearer the camera than it is told to.</summary>
        protected static EnemyActor Spawn(string name, Vector3 at, int count = 1, int stage = -1, int roster = -1, bool rollsElement = false)
        {
            at.z += 1.2f;
            var definition = UnityEditor.AssetDatabase.LoadAssetAtPath<EnemyDefinition>($"Assets/_BattleBomb/Data/Enemies/{name}.asset");
            Assert.That(definition, Is.Not.Null, $"There is no {name} to spawn.");
            typeof(SimulationDriver).GetField("_eliteRules", Hidden).SetValue(Object.FindAnyObjectByType<SimulationDriver>(), default(EliteRules));
            var spawner = Object.FindAnyObjectByType<EnemySpawner>();
            typeof(EnemySpawner).GetMethod("SpawnWave", Hidden)
                .Invoke(spawner, new object[] { definition, count, new List<Vector3> { at }, 1f, 1f, stage, roster, rollsElement, 0, 0 });
            return spawner.transform.GetChild(spawner.transform.childCount - 1).GetComponent<EnemyActor>();
        }

        protected static void Place(CharacterActor player, Vector3 at) =>
            typeof(CharacterActor).GetMethod("PlaceAt", Hidden).Invoke(player, new object[] { at });

        /// <summary>Makes an enemy an elite with one item in it.</summary>
        protected static void Hold(EnemyActor enemy, int item)
        {
            typeof(EnemyActor).GetField("_isElite", Hidden).SetValue(enemy, true);
            typeof(EnemyActor).GetField("_carriedDrop", Hidden).SetValue(enemy, ItemWire.StandIn(item));
        }

        /// <summary>Takes all of an enemy's health, so its dying beat starts.</summary>
        protected static void Beat(EnemyActor enemy) => Hurt(enemy, 1e6f);

        /// <summary>The champion's end: one puddle where it fell, on its stage, and Balon's Sword alone standing there.</summary>
        protected static void AssertItsEnd(Vector3 fell)
        {
            GameObject goo = GameObject.Find("GooPuddle(Clone)");
            Assert.That(goo, Is.Not.Null, "It left no goo.");
            Assert.That(goo.scene, Is.EqualTo(Object.FindAnyObjectByType<StageRunner>().StageScene), "Its goo would outlast the stage.");
            Assert.That(new Vector2(goo.transform.position.x - fell.x, goo.transform.position.z - fell.z).magnitude, Is.LessThan(0.5f), "Its goo is not where it fell.");
            DropPickup[] swords = Object.FindObjectsByType<DropPickup>().Where(drop => drop.Item.DefinitionId == BalonsSword).ToArray();
            Assert.That(swords.Length, Is.EqualTo(1), "The party is owed one sword.");
            Assert.That(swords[0].GetComponentInChildren<SpriteRenderer>().sprite, Is.Not.Null, "The sword is not drawn.");
            Assert.That(Vector3.Distance(swords[0].Position, goo.transform.position), Is.LessThan(0.5f), "The sword does not stand in the goo.");
            Assert.That(swords[0].Item.Quality, Is.GreaterThanOrEqualTo(QualityRank.Legendary));
        }

        /// <summary>As if it had neither struck nor been struck for a while.</summary>
        protected static void LeaveAlone(EnemyActor enemy) => typeof(EnemyActor).GetField("_brain", Hidden)
            .SetValue(enemy, new EnemyState(EnemyPhase.Approach, EnemyBrain.LeftAloneSteps, 0));

        protected static void Hurt(Component body, float damage) =>
            body.GetType().GetMethod("ApplyStatusDamage", Hidden).Invoke(body, new object[] { damage });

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

        /// <summary>Chapter 1 counts as beaten, which is what opens the fixture.</summary>
        protected static IEnumerator Launch(FrontendFlow flow, int chapter = Fixture)
        {
            GameSession.Find().Progress.RecordCredit("chapter-1", 0);
            flow.Selection.MoveChapter(chapter - flow.Selection.ChapterIndex);
            flow.State.Launch(flow.Selection.CanLaunch);
            bool isCovered = false;
            yield return UntilFrames(() =>
            {
                isCovered |= GameObject.Find("Loading Screen") != null;
                return SceneManager.GetActiveScene().name == MachineScene;
            }, "the machine never loaded");
            Assert.That(isCovered, Is.True, "Nothing covered the screen while the machine loaded.");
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
        protected IEnumerator LaunchTheHost(int players, int chapter = Fixture)
        {
            FrontendFlow flow = Object.FindAnyObjectByType<FrontendFlow>();
            yield return UntilFrames(() => players == 1 || flow.State.IsReady(1), "the guest never readied in the lobby");
            flow.State.Confirm(0);
            flow.State.Confirm(0);
            yield return Launch(flow, chapter);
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

        /// <summary>The first of these in the runner's current stage only: in the airlock two stages are loaded at once.</summary>
        protected T InStage<T>(System.Func<T, bool> match = null) where T : Component =>
            _runner.StageScene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true)).First(match ?? (_ => true));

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
            SaveGame worn = SaveMapper.Participant(bag.Sack, Wallet.Empty, new CharacterState(ElementId.None, XpLedger.Fresh, bag), withSack: false);
            return Message(writer => ParticipantCodec.Write(writer, 0, 3, false, worn));
        }

        /// <summary>One message as its codec writes it.</summary>
        protected static byte[] Message(System.Action<NetWriter> write)
        {
            var writer = new NetWriter();
            write(writer);
            return writer.ToArray();
        }

        protected static byte[] Events(params ReplicatedEvent[] events) => Message(writer => EventCodec.Write(writer, events));

        protected static byte[] LoadStage(LoadStageMessage load) => Message(writer => StageCodec.WriteLoad(writer, load));

        protected static byte[] Moment(MomentKind kind) => Message(writer => SessionCodec.WriteMoment(writer, kind));

        /// <summary>The host's whole copy of the guest's bag, with this many knives and coins in it.</summary>
        protected static byte[] GuestBag(int knives, int coins, int revision, int level = 1)
        {
            var bag = new Inventory();
            for (int i = 0; i < knives; i++)
            {
                bag.Add(Knife(), 99);
            }

            return Message(writer => ParticipantCodec.Write(writer, 1, revision, true, SaveMapper.Participant(
                bag.Sack, new Wallet(coins), new CharacterState(ElementId.None, new XpLedger(level, 0f, 0, BaseStats.Zero, 0), bag), withSack: true)));
        }

        protected static ItemInstance Knife() => new ItemInstance(
            new ItemIdentity(7, "Knife", ItemSlot.Weapon, WeaponClass.Sword), QualityRank.Shiny,
            new GearContribution(weaponDamage: 9f), new AffixRoll[0], requiredLevel: 1, new ItemInvestment(3));

        /// <summary>Whether one of the fight's canvases shows this text.</summary>
        protected static bool HudSays(string canvas, string text) =>
            GameObject.Find(canvas) is GameObject hud && hud.GetComponentsInChildren<UnityEngine.UI.Text>().Any(each => each.enabled && each.text == text);

        protected static PlayerSnapshot AtRest(int playerId, float x) => AtRest(playerId, x, CombatState.Ready);

        protected static PlayerSnapshot AtRest(int playerId, float x, CombatState combat) => new PlayerSnapshot(
            playerId, MotorState.AtRest(new Vector3(x, 0f, 0f)), combat,
            new PlayerCondition(Health.FromValues(100f, 100f), 0, 0), ReviveChannel.Inactive,
            ManaPool.FromValues(50f, 50f), true, null, -1, 0, 0, 90);

        /// <summary>What a host would have sent, in step order: a launch, both players standing still in a snapshot every
        /// second step, Player 2 from the step it appears in, and the extras after the snapshot of their step.</summary>
        protected static List<(int Frame, byte[] Payload)> Recording(IEnumerable<(int, byte[])> extra, int appears = Start, bool dropIn = false)
        {
            var recording = new List<(int Frame, byte[] Payload)>
            {
                (Start - LoadMargin, Message(writer => HandshakeCodec.WriteLaunch(writer,
                    new LaunchMessage("fixture", 0, 0, -1, new[] { 0, 0 }, 1, dropIn)))),
            };
            for (int frame = Start; frame <= Start + 400; frame += NetProtocol.SnapshotEverySteps)
            {
                var world = new WorldSnapshot { HostFrame = frame, AckGuestFrame = -1 };
                world.Players.Add(AtRest(0, -2f));
                if (frame >= appears)
                {
                    world.Players.Add(AtRest(1, 2f));
                }

                recording.Add((frame, Message(writer => SnapshotCodec.Write(writer, world))));
            }

            recording.AddRange(extra);
            return recording.OrderBy(message => message.Frame).ToList();
        }

        /// <summary>Joins a host that is this recording, and waits for the guest to draw its first step.</summary>
        private protected IEnumerator JoinRecording(List<(int Frame, byte[] Payload)> recording, int from = Start)
        {
            _playback = new PlaybackTransport(recording);
            NetSession.FindOrCreate().Join(_playback, "playback");

            // A recording answers some other guest's commands, or nobody's.
            GameSession.Find().Net.PredictsOwnKnight = false;
            yield return UntilFrames(() => (_replica = Object.FindAnyObjectByType<NetGuest>()) != null, "the guest never loaded the host's run");
            _driver = Object.FindAnyObjectByType<SimulationDriver>();
            _runner = Object.FindAnyObjectByType<StageRunner>();
            yield return UntilFrames(() => _replica.RenderFrame >= from, "the guest never started drawing");
        }

        /// <summary>What the messages of one kind say, in order, from the one given on.</summary>
        protected static List<T> Read<T>(List<byte[]> messages, NetMessageKind kind, System.Func<NetReader, T> read, int from = 0)
        {
            var said = new List<T>();
            for (int i = from; i < messages.Count; i++)
            {
                var reader = new NetReader(messages[i]);
                if ((NetMessageKind)reader.ReadByte() == kind)
                {
                    said.Add(read(reader));
                }
            }

            return said;
        }

        protected static List<PlayerRequest> Requests(List<byte[]> messages, int from = 0) =>
            Read(messages, NetMessageKind.Request, RequestCodec.ReadRequest, from);

        protected static List<WireCommand> Commands(List<byte[]> messages, int from = 0) =>
            Read(messages, NetMessageKind.Commands, reader =>
            {
                var batch = new List<WireCommand>();
                CommandCodec.Read(reader, batch);
                return batch;
            }, from).SelectMany(batch => batch).ToList();

        protected List<ReplicatedEvent> EventsIn(List<byte[]> messages, int from = 0) =>
            Read(messages, NetMessageKind.Events, reader =>
            {
                var batch = new List<ReplicatedEvent>();
                EventCodec.Read(reader, _driver.ItemSpecs, batch);
                return batch;
            }, from).SelectMany(batch => batch).ToList();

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

        protected static int Wearing(string drawing) => Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude)
            .Count(face => face.sharedMaterial != null && face.sharedMaterial.name.Contains(drawing));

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

        /// <summary>Waits out a time the menus measure with a real clock, which the steps run ahead of.</summary>
        protected static IEnumerator RealSeconds(float seconds)
        {
            float from = Time.unscaledTime;
            return UntilFrames(() => Time.unscaledTime - from > seconds, "time stood still");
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

        /// <summary>Holds the host's stick right, and whatever steers the other player, until this is done or the steps run
        /// out; with no <paramref name="what"/>, running out is the point.</summary>
        protected IEnumerator PushRight(System.Func<bool> done, string what, System.Action<Vector2> other = null, int steps = 5000)
        {
            void Steer(Vector2 stick)
            {
                _hostInput.Set(stick, CommandButtons.None);
                other?.Invoke(stick);
            }

            Steer(Vector2.right);
            int deadline = _driver.Frame + steps;
            for (int guard = 0; guard < FrameCeiling && _driver.Frame < deadline && !done(); guard++)
            {
                yield return null;
            }

            Steer(Vector2.zero);
            Assert.That(what == null || done(), Is.True, $"Pushing right never reached {what}; the host is at x={_host.Position.x:F2}.");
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
