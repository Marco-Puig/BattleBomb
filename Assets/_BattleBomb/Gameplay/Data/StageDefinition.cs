using System;
using System.Collections.Generic;
using BattleBomb.Core.Chapters;
using BattleBomb.Core.Feel;
using BattleBomb.Core.Players;
using BattleBomb.Gameplay.Characters;
using UnityEngine;

namespace BattleBomb.Gameplay.Data
{
    /// <summary>
    /// "The game" half of a stage (D48), authored. Enemies are a roster on the asset and
    /// waves point into it by index, so Core never names an enemy asset; the runner maps the
    /// index back to the <see cref="EnemyDefinition"/> at spawn time.
    /// </summary>
    [CreateAssetMenu(menuName = "BattleBomb/Stage Definition", fileName = "Stage")]
    public sealed class StageDefinition : ScriptableObject
    {
        [Serializable]
        public sealed class WaveAuthoring
        {
            [Tooltip("Index into this stage's enemy roster.")]
            public int EnemyIndex;
            public int Count = 3;

            [Tooltip("Steps after the arena starts — or, if it waits, after the previous wave died.")]
            public int DelaySteps;
            public bool WaitsForPreviousWave;

            [Tooltip("Each of them rolls an element, or none, as it appears. Off: the enemy's own.")]
            public bool RollsElement;

            [Tooltip("This many of them are elites, with an item inside that is sure to drop. The rest roll for it. -1: none is, not even by luck.")]
            public int Elites;

            [Tooltip("This many more of them come when two are playing.")]
            public int ExtraForTwo;
        }

        /// <summary>
        /// What follows an arena. One authored choice rather than two checkboxes, because
        /// <see cref="ArenaSpec"/> forces a checkpoint whenever there is a shopkeeper — with
        /// two booleans the inspector could show "shopkeeper yes, checkpoint no", which is a
        /// state that cannot survive <c>ToRuntime</c>. Real chapters are authored by hand
        /// (D48), so the authoring surface must not be able to disagree with the struct.
        /// </summary>
        public enum ArenaEnding
        {
            /// <summary>Straight on to the next fight.</summary>
            None = 0,

            /// <summary>A checkpoint room with a chest (D42).</summary>
            Checkpoint = 1,

            /// <summary>A checkpoint room with a chest and a shopkeeper (D42/D43).</summary>
            CheckpointWithShopkeeper = 2,
        }

        [Serializable]
        public sealed class ArenaAuthoring
        {
            public WaveAuthoring[] Waves = new WaveAuthoring[0];

            [Tooltip("What sits between this arena and the next.")]
            public ArenaEnding Ending;

            [Tooltip("Heard from here on. None: the stage's own.")]
            public SoundId Music;

            [Tooltip("What this stage's performers do here.")]
            public BeatSpec[] Beats = new BeatSpec[0];

            [Tooltip("Above 0: nobody walks in here. From the spot 'Opening' in the room before, the players are thrown to the spot 'Landing', and are this many steps in the air. In the first arena, the stage's first performer brings them, and they jump off where it stops.")]
            public int FlightSteps;

            [Tooltip("Above 0: the last enemy beaten here is thrown onto the spot 'Gate', and is this many steps in the air. The stage's second performer is that gate, standing and then flat.")]
            public int FallSteps;

            [Tooltip("The name of a spot: no enemy comes until a knight has walked past it, or has talked to somebody and left them. Empty: the clock starts at once.")]
            public string QuietUntil;

            [Tooltip("What prompts teach here instead of the stage's own.")]
            public Lesson[] Lessons = new Lesson[0];
        }

        [SerializeField] private string _id = "stage";
        [SerializeField] private string _displayName = "Stage";

        [Tooltip("The additive scene holding this stage's geometry and markers, by name.")]
        [SerializeField] private string _geometryScene = "FixtureStage1";

        [Tooltip("Every enemy this stage can spawn; waves index into this.")]
        [SerializeField] private EnemyDefinition[] _enemies = new EnemyDefinition[0];

        [SerializeField] private ArenaAuthoring[] _arenas = new ArenaAuthoring[0];

        [SerializeField] private SoundId _music;

        [Tooltip("Who performs the arenas' beats; cues index into this.")]
        [SerializeField] private StagePerformer[] _performers = new StagePerformer[0];

        [Header("The three numbers M6 left at scene level")]
        [Tooltip("D36's level stamp on drops and shop stock.")]
        [SerializeField] private int _levelStamp = 1;

        [Tooltip("D23's story-progress multiplier on drop quality.")]
        [SerializeField] private float _lootProgress = 2f;

        [Tooltip("D41's climate: multiplies elemental damage from every side.")]
        [SerializeField] private ElementMultiplierSpec[] _climate = new ElementMultiplierSpec[0];

        [Tooltip("What prompts teach here, in order: each player's until they have done it twice.")]
        [SerializeField] private Lesson[] _lessons = new Lesson[0];

        public string Id => _id;

        public SoundId MusicOf(int arena)
        {
            SoundId own = SoundId.None;
            for (int i = 0; i <= arena && i < _arenas.Length; i++)
            {
                own = _arenas[i].Music != SoundId.None ? _arenas[i].Music : own;
            }

            return own != SoundId.None ? own : _music;
        }

        public IReadOnlyList<Lesson> LessonsOf(int arena) =>
            arena < _arenas.Length && _arenas[arena].Lessons.Length > 0 ? _arenas[arena].Lessons : _lessons;

        public StagePerformer PerformerAt(int index) => index < _performers.Length ? _performers[index] : null;

        public IReadOnlyList<EnemyDefinition> Enemies => _enemies;

        public EnemyDefinition EnemyAt(int index) =>
            _enemies != null && index >= 0 && index < _enemies.Length ? _enemies[index] : null;

        public int IndexOf(EnemyDefinition enemy) => Array.IndexOf(_enemies, enemy);

        /// <param name="tier">The difficulty it is played on, which may send its fights another way. None: as authored.</param>
        public StageSpec ToRuntime(in TierSpec tier = default)
        {
            var arenas = new ArenaSpec[_arenas != null ? _arenas.Length : 0];
            for (int i = 0; i < arenas.Length; i++)
            {
                ArenaAuthoring arena = _arenas[i];
                var waves = new WaveSpec[arena.Waves != null ? arena.Waves.Length : 0];
                for (int w = 0; w < waves.Length; w++)
                {
                    WaveAuthoring wave = arena.Waves[w];
                    waves[w] = new WaveSpec(
                        wave.EnemyIndex, wave.Count, wave.DelaySteps, wave.WaitsForPreviousWave, wave.RollsElement, wave.Elites, wave.ExtraForTwo);
                }

                arenas[i] = new ArenaSpec(
                    tier.Arrange(waves, enemy => IndexOf(EnemyAt(enemy)?.GrowsInto)),
                    arena.Ending != ArenaEnding.None,
                    arena.Ending == ArenaEnding.CheckpointWithShopkeeper,
                    arena.Beats,
                    arena.FlightSteps,
                    arena.FallSteps,
                    arena.QuietUntil);
            }

            return new StageSpec(
                _id, _displayName, _geometryScene, arenas, _levelStamp, _lootProgress,
                ElementMultiplierSpec.ToTable(_climate));
        }
    }
}
