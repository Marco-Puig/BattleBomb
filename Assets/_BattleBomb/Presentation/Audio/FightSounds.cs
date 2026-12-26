using System.Collections.Generic;
using BattleBomb.Core.Combat;
using BattleBomb.Core.Enemies;
using BattleBomb.Core.Feel;
using BattleBomb.Core.Items;
using BattleBomb.Core.Net;
using BattleBomb.Gameplay.Characters;
using BattleBomb.Gameplay.Data;
using BattleBomb.Gameplay.Items;
using BattleBomb.Gameplay.Loot;
using BattleBomb.Gameplay.Session;
using BattleBomb.Gameplay.Simulation;
using BattleBomb.Gameplay.World;
using UnityEngine;

namespace BattleBomb.Presentation.Audio
{
    /// <summary>
    /// Asks for the sounds of the world: the knights, what they fight, what drops, and the music of where they are. It
    /// compares each step with the one before, and a guest's copy steps through the same, so both PCs hear the same once each. A
    /// guest is told of every second step, so a blow of one step is known by the recovery from it.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class FightSounds : HitObserver
    {
        [Tooltip("How far a knight walks between two footsteps.")]
        [SerializeField] private float _stride = 1.5f;

        [Tooltip("How much higher each blow of a chain sounds than the last, and each rank of a drop.")]
        [SerializeField] private float _rise = 0.08f;

        private Dictionary<CharacterActor, Knight> _knights = new Dictionary<CharacterActor, Knight>();
        private Dictionary<CharacterActor, Knight> _knightsBefore = new Dictionary<CharacterActor, Knight>();
        private Dictionary<EnemyActor, Foe> _foes = new Dictionary<EnemyActor, Foe>();
        private Dictionary<EnemyActor, Foe> _foesBefore = new Dictionary<EnemyActor, Foe>();
        private HashSet<DropPickup> _drops = new HashSet<DropPickup>();
        private HashSet<DropPickup> _dropsBefore = new HashSet<DropPickup>();
        private StageRunner _runner;
        private bool _wasEnding;
        private bool _hasBegun;

        private struct Knight
        {
            public AttackPhase Phase;
            public bool IsGrounded;
            public bool IsDown;
            public float Walked;
            public int Marks;
            public int Beats;
            public int Pumps;
            public float Accuracy;
            public int Grabs;
            public bool IsRefused;
            public int Level;
        }

        private struct Foe
        {
            public EnemyPhase Phase;
            public float Windup;

            /// <summary>A stun sent its wind-up back to the start, and still holds it there.</summary>
            public bool IsHeldBack;
            public bool IsBeaten;
            public int Marks;
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            _runner = FindAnyObjectByType<StageRunner>();
            if (_driver != null)
            {
                _driver.Stepped += OnStepped;
                _driver.ScreenChanged += OnScreenChanged;
            }

            if (_runner != null)
            {
                _runner.Reached += OnReached;
            }
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            if (_driver != null)
            {
                _driver.Stepped -= OnStepped;
                _driver.ScreenChanged -= OnScreenChanged;
            }

            if (_runner != null)
            {
                _runner.Reached -= OnReached;
            }
        }

        protected override void OnHit(HitEvent hit)
        {
            SoundId sound = hit.IsPartner ? SoundId.PartnerBump
                : hit.IsDamageOverTime ? SoundId.StatusTick
                : hit.Target is CharacterActor ? SoundId.Hurt
                : hit.IsCrit ? SoundId.HitCrit
                : hit.HitstopSteps >= ImpactCurve.HeavyHitstop ? SoundId.HitHeavy : SoundId.HitLight;
            SoundBoard.PlayAt(sound, hit.Position);
            if (hit.IsPartner || hit.IsDamageOverTime)
            {
                return;
            }

            if (hit.Attacker is CharacterActor caster && caster.CastInHand != MagicCastKind.None
                && _driver.DefinitionOf(caster.Element) is ElementDefinition element)
            {
                SoundBoard.PlayAt(element.HitSound, hit.Position);
            }

            if (hit.Target is EnemyActor enemy && enemy.IsConfigured && !enemy.IsDepleted)
            {
                SoundBoard.PlayAt(enemy.Definition.HurtSound, hit.Position);
            }
        }

        private void OnScreenChanged(int player, InteractionKind kind, bool isOpen)
        {
            if (kind != InteractionKind.Shopkeeper)
            {
                SoundBoard.Play(isOpen ? SoundId.ChestOpen : SoundId.ChestClose);
            }
        }

        private static void OnReached(MomentKind moment) =>
            SoundBoard.Play(moment == MomentKind.CheckpointReached ? SoundId.Checkpoint : SoundId.StageClear);

        private void OnStepped(int frame)
        {
            bool isEnding = _driver.AttemptEnding;
            if (isEnding && !_wasEnding)
            {
                SoundBoard.Play(SoundId.Wipe);
            }

            HearKnights();
            HearFoes();
            HearDrops();
            _wasEnding = isEnding;
            _hasBegun = true;
        }

        private void HearKnights()
        {
            (_knights, _knightsBefore) = (_knightsBefore, _knights);
            _knights.Clear();
            bool isPlaced = false;
            IReadOnlyList<CharacterActor> actors = _driver.Characters.Ordered;
            for (int i = 0; i < actors.Count; i++)
            {
                CharacterActor actor = actors[i];
                bool isKnown = _knightsBefore.TryGetValue(actor, out Knight before);
                Knight now = Look(actor, before);
                _knights[actor] = now;
                if (isKnown)
                {
                    HearMoves(actor, before, ref now);
                    HearBlow(actor, before, now);
                    HearRevive(actor, before, now);
                    HearLuck(actor, before, now);
                    _knights[actor] = now;
                }
                else if (_hasBegun)
                {
                    SoundBoard.Play(SoundId.PlayerJoin);
                }

                if (!isPlaced && _runner != null && _runner.IsStageLoaded && _driver.Players.IsLocal(actor.PlayerId))
                {
                    isPlaced = true;
                    SoundBoard.PlayMusic(_runner.MusicAt(actor.Position.x));
                }
            }

            if (_knights.Count < _knightsBefore.Count)
            {
                SoundBoard.Play(SoundId.PlayerLeave);
            }
        }

        private Knight Look(CharacterActor actor, in Knight before)
        {
            int id = actor.PlayerId.Value;
            PlayerInventory bag = _driver.InventoryOf(id);
            return new Knight
            {
                Phase = actor.CombatPhase,
                IsGrounded = actor.IsGrounded,
                IsDown = actor.Condition.IsDown,
                Walked = before.Walked,
                Marks = actor.Statuses.Count,
                Beats = actor.ReviveBeats,
                Pumps = actor.Revive.IsActive ? actor.Revive.Pumps : 0,
                Accuracy = actor.Revive.AccuracySum,
                Grabs = _driver.GrabCountFor(id),
                IsRefused = _driver.WasGrabRefused(id),
                Level = bag != null ? bag.Ledger.Level : 0,
            };
        }

        private void HearMoves(CharacterActor actor, in Knight before, ref Knight now)
        {
            if (now.IsDown || actor.Condition.IsSwallowed || actor.IsSwimming)
            {
                return;
            }

            Vector3 moved = actor.Position - actor.PreviousPosition;
            if (before.IsGrounded && !now.IsGrounded && moved.y > 0f)
            {
                SoundBoard.PlayAt(SoundId.Jump, actor.Position);
            }
            else if (!before.IsGrounded && now.IsGrounded)
            {
                SoundBoard.PlayAt(SoundId.Land, actor.Position);
                now.Walked = 0f;
            }
            else if (now.IsGrounded && now.Phase == AttackPhase.Ready)
            {
                now.Walked += new Vector2(moved.x, moved.z).magnitude;
                if (now.Walked >= _stride)
                {
                    now.Walked = 0f;
                    SoundBoard.PlayAt(SoundId.Footstep, actor.Position);
                }
            }
        }

        private void HearBlow(CharacterActor actor, in Knight before, in Knight now)
        {
            if (now.Phase == before.Phase)
            {
                return;
            }

            bool isOut = now.Phase == AttackPhase.Active || (now.Phase == AttackPhase.Recovery && before.Phase != AttackPhase.Active);
            if (now.Phase == AttackPhase.Charging)
            {
                SoundBoard.PlayAt(SoundId.HeavyCharge, actor.Position);
            }
            else if (isOut && actor.CastInHand != MagicCastKind.None)
            {
                ElementDefinition element = _driver.DefinitionOf(actor.Element);
                SoundBoard.PlayAt(element != null ? element.SoundOf(actor.CastInHand) : SoundId.None, actor.Position);
            }
            else if (isOut)
            {
                bool isLight = actor.SwingInHand == SwingKind.Light;
                SoundBoard.PlayAt(SoundOf(actor.SwingInHand, actor.WeaponClass), actor.Position,
                    isLight ? 1f + _rise * Mathf.Max(0, actor.LightInChain - 1) : 1f);
            }
        }

        private static SoundId SoundOf(SwingKind swing, WeaponClass weapon)
        {
            switch (swing)
            {
                case SwingKind.Light:
                    return weapon == WeaponClass.Bow ? SoundId.BowShot : SoundId.SwingLight;
                case SwingKind.Heavy:
                    return SoundId.SwingHeavy;
                case SwingKind.ChargeRelease:
                    return SoundId.SwingRelease;
                case SwingKind.Pop:
                    return SoundId.SwingLauncher;
                case SwingKind.Slam:
                    return SoundId.SwingSlam;
                default:
                    return SoundId.None;
            }
        }

        private void HearRevive(CharacterActor actor, in Knight before, in Knight now)
        {
            if (now.IsDown && !before.IsDown)
            {
                SoundBoard.PlayAt(SoundId.Downed, actor.Position);
            }
            else if (before.IsDown && !now.IsDown && !_wasEnding)
            {
                SoundBoard.PlayAt(SoundId.Revived, actor.Position);
            }

            if (now.Beats > before.Beats)
            {
                SoundBoard.PlayAt(SoundId.ReviveBeat, actor.Position);
            }

            if (now.Pumps > before.Pumps)
            {
                bool isGood = now.Accuracy - (before.Pumps > 0 ? before.Accuracy : 0f) > 0.5f;
                SoundBoard.PlayAt(isGood ? SoundId.ReviveOnBeat : SoundId.ReviveOffBeat, actor.Position);
            }
        }

        private void HearLuck(CharacterActor actor, in Knight before, in Knight now)
        {
            if (now.Marks > before.Marks)
            {
                HearMark(actor.Statuses, actor.Position);
            }

            if (now.Grabs > before.Grabs)
            {
                SoundBoard.PlayAt(SoundId.ItemGrab, actor.Position);
            }

            if (now.IsRefused && !before.IsRefused)
            {
                SoundBoard.PlayAt(SoundId.SackFull, actor.Position);
            }

            if (now.Level > before.Level && before.Level > 0)
            {
                SoundBoard.PlayAt(SoundId.LevelUp, actor.Position);
            }
        }

        /// <summary>The newest mark is the last.</summary>
        private void HearMark(StatusTrack marks, Vector3 at)
        {
            ElementDefinition element = _driver.DefinitionOf(marks.Active[marks.Count - 1].Element);
            SoundBoard.PlayAt(element != null ? element.StatusSound : SoundId.None, at);
        }

        private void HearFoes()
        {
            (_foes, _foesBefore) = (_foesBefore, _foes);
            _foes.Clear();
            IReadOnlyList<SimTarget> targets = _driver.Targets.Ordered;
            for (int i = 0; i < targets.Count; i++)
            {
                if (!(targets[i] is EnemyActor enemy) || !enemy.IsConfigured)
                {
                    continue;
                }

                var now = new Foe { Phase = enemy.Phase, Windup = enemy.TelegraphFraction, IsBeaten = enemy.IsDepleted, Marks = enemy.Statuses.Count };
                _foesBefore.TryGetValue(enemy, out Foe before);
                now.IsHeldBack = now.Phase == EnemyPhase.Telegraph && before.Phase == now.Phase && (now.Windup < before.Windup || (before.IsHeldBack && now.Windup == before.Windup));
                _foes[enemy] = now;
                if (!_foesBefore.ContainsKey(enemy))
                {
                    continue;
                }

                if (now.IsBeaten)
                {
                    SoundBoard.PlayAt(before.IsBeaten ? SoundId.None : enemy.Definition.DeathSound, enemy.Position);
                    continue;
                }

                if (now.Marks > before.Marks)
                {
                    HearMark(enemy.Statuses, enemy.Position);
                }

                if (now.Phase != before.Phase || (before.IsHeldBack && !now.IsHeldBack))
                {
                    SoundBoard.PlayAt(SoundOf(enemy, before.Phase), enemy.Position);
                }
            }
        }

        private static SoundId SoundOf(EnemyActor enemy, EnemyPhase before)
        {
            switch (enemy.Phase)
            {
                case EnemyPhase.Telegraph:
                    return enemy.AttackLook.WindupSound;
                case EnemyPhase.Active:
                case EnemyPhase.Recovery when before == EnemyPhase.Telegraph:
                    return enemy.AttackLook.BlowSound;
                case EnemyPhase.Growing:
                case EnemyPhase.Merging:
                    return SoundId.SlimeSwell;
                default:
                    return SoundId.None;
            }
        }

        private void HearDrops()
        {
            (_drops, _dropsBefore) = (_dropsBefore, _drops);
            _drops.Clear();
            foreach (DropPickup drop in _driver.Pickups)
            {
                _drops.Add(drop);
                if (_dropsBefore.Contains(drop) || !_hasBegun)
                {
                    continue;
                }

                SoundBoard.PlayAt(SoundId.DropPop, drop.Position, 1f + _rise * (int)drop.Item.Quality);
                if (drop.Item.Quality >= QualityRank.Legendary && !drop.Item.IsConsumable)
                {
                    SoundBoard.PlayAt(SoundId.DropGreat, drop.Position);
                }
            }
        }
    }
}
