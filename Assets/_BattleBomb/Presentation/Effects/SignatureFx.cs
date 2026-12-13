using System;
using System.Collections.Generic;
using BattleBomb.Core.Combat;
using BattleBomb.Core.Items;
using BattleBomb.Core.Stats;
using BattleBomb.Gameplay.Characters;
using BattleBomb.Gameplay.Data;
using BattleBomb.Gameplay.Simulation;
using UnityEngine;
using Random = UnityEngine.Random;

namespace BattleBomb.Presentation.Effects
{
    /// <summary>
    /// An element's signature cast, played from the cues on its prefab, so another element's look is data. A cue throws
    /// pieces from its particle systems when something starts it: a step of the windup, the cast, its bolt passing, its
    /// hit, or another cue's piece; spell damage from gear adds its gains, and a better weapon brings the cues' later looks.
    /// <see cref="Characters.CastTell"/> plays it and the driver raises its hits, all replicated, so a guest draws it too.
    /// While a screen pauses the world it holds still.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SignatureFx : HitObserver
    {
        /// <summary>What sets a cue off. A Bolt row's pieces each wait for the element's bolt to pass; its hit ends the row.</summary>
        public enum Start { Cast, Windup, Bolt, Hit, Piece }

        /// <summary>What takes a piece from its least size to its most: chance, its place in the row, or the target nearing.</summary>
        public enum Growth { Chance, Row, Target }

        /// <summary>A cue in one of the cast's looks: how many pieces, and the drawing its row's first takes and the rest
        /// take, the system's own where none is given. Its pieces are smaller than their full size by the share it gives.</summary>
        [Serializable]
        public struct Look
        {
            public int Count;
            public float Smaller;
            public Texture2D First, Rest;
        }

        /// <summary>A row of pieces. Distances run the caster's way, up, then away from the camera; a pair is the least and
        /// the most a piece may have, or its row's first piece and last. A size or a turn left out is the system's own.</summary>
        [Serializable]
        public sealed class Cue
        {
            public List<ParticleSystem> Systems = new List<ParticleSystem>();
            public Start Starts;
            /// <summary>Its pieces set off the Piece cues.</summary>
            public bool Stands;
            public int Count = 1;
            /// <summary>In place of Count, the cue in each of the cast's looks, its last standing for any after it.</summary>
            public Look[] Looks = new Look[0];
            /// <summary>Seconds it waits, after this share of the life of the piece it follows.</summary>
            public Vector2 Due;
            public float Share;
            /// <summary>Seconds between pieces for as long as the piece it follows lives, on top of its Count.</summary>
            public Vector2 Every;
            /// <summary>Where the row begins and ends, each a share of the cast's reach and units more.</summary>
            public Vector2 First, Last;
            /// <summary>The box a piece strays in from there, its bottom and top raised by shares of its starter's height.</summary>
            public Vector3 Least, Most;
            public Vector2 Tall;
            /// <summary>The ball it starts anywhere in, to stream to its place by the end of its life.</summary>
            public float Gathers;
            public Vector3 Slowest, Fastest;
            /// <summary>Speed the caster's way besides, each a share of the reach and units more, a second.</summary>
            public Vector2 FirstSpeed, LastSpeed;
            public Vector2 Size;
            public Growth Grows;
            /// <summary>Its size is a share of its starter's height.</summary>
            public bool Scaled;
            /// <summary>Width for each unit of height, or of the cast's reach if it Spans, for a system given both; mirrored for a
            /// caster facing left if it Faces, and every other piece of the row if it Alternates.</summary>
            public float Wide;
            public bool Spans, Faces, Alternates;
            /// <summary>Each piece lies over every one before it, of any cast, so it has a system to itself.</summary>
            public bool Covers;
            public Vector2 Life;
            /// <summary>Degrees it starts turned by, and degrees a second it turns the caster's way.</summary>
            public Vector2 Turned;
            public float Spin;
            /// <summary>The shares it gains at full power: pieces, their height, and their speed upward.</summary>
            public Vector3 Gains;
        }

        private static readonly int BaseMap = Shader.PropertyToID("_BaseMap");

        /// <summary>The spell damage from gear that brings a cast 63% of the way to full power; each point adds less than the last.</summary>
        private const float PowerScale = 40f;

        /// <summary>How tall a hit on the ground counts as: one in the air is that much taller.</summary>
        private const float HitHeight = 2.8f;

        /// <summary>How near the target ahead must be for pieces to grow toward it.</summary>
        private const float GrowsWithin = 5f;

        /// <summary>How far from a bolt, along its lane and across it, its hit may land.</summary>
        private const float HitReach = 3f;
        private const float LaneDepth = 1f;

        [Tooltip("The element whose signature this draws.")]
        [SerializeField] private ElementDefinition _element;
        [Tooltip("The lowest weapon rank that brings each of its looks, in order.")]
        [SerializeField] private QualityRank[] _looks = new QualityRank[0];
        [SerializeField] private Cue[] _cues = new Cue[0];

        private readonly List<Piece> _pieces = new List<Piece>();
        private readonly List<Cast> _bolts = new List<Cast>();
        private readonly List<HitEvent> _hits = new List<HitEvent>();
        private readonly Dictionary<(ParticleSystem, Texture2D, int), ParticleSystem> _copies = new Dictionary<(ParticleSystem, Texture2D, int), ParticleSystem>();
        private static int _covered;
        private MagicCast _signature;
        private float _clock;
        private bool _held;

        private sealed class Cast
        {
            public int Owner, Look;
            public Vector3 Feet;
            public float Facing = 1f;
            public float Reach, Began, Power;
        }

        /// <summary>A piece to come, from the place and height of what started it.</summary>
        private struct Piece
        {
            public Cue Cue;
            public Cast Cast;
            public Vector3 From;
            public float Height, Along, Due, Smaller;
            public bool Mirrored;
            public Texture2D Drawing;
        }

        /// <summary>The one of these that draws an element's signature cast, or null when none does.</summary>
        public static SignatureFx For(SignatureFx[] among, ElementId element) =>
            Array.Find(among, fx => fx != null && fx._element != null && fx._element.Id == element);

        /// <summary>The look this good a weapon brings, counted from 1.</summary>
        public int LookOf(QualityRank weapon) => Array.FindLastIndex(_looks, from => from <= weapon) + 1;

        private void Awake() => _signature = _element.ToRuntime().SignatureCast;

        /// <summary>One step of a caster's windup.</summary>
        public void WindUp(Vector3 feet, float facing) => Begin(Start.Windup, new Cast { Facing = facing }, feet, 0f, 0f, _clock);

        /// <summary>Starts the cast at a player's feet, out to its reach, in the look of the weapon in hand as it leaves.
        /// Its power is the damage it has over the element's own.</summary>
        public void Play(int owner, Vector3 feet, float facing, QualityRank weapon, in AttackTuning attack)
        {
            float power = StatSheet.Slowing(Mathf.Max(0f, attack.Damage - _signature.Attack.Damage), 1f, PowerScale);
            var cast = new Cast
            {
                Owner = owner, Look = LookOf(weapon), Feet = feet, Facing = facing, Reach = attack.ReachX, Began = _clock, Power = power,
            };
            Begin(Start.Cast, cast, feet, 0f, 0f, _clock);
            Begin(Start.Bolt, cast, new Vector3(feet.x, 0f, feet.z), 0f, 0f, _clock);
            _bolts.RemoveAll(bolt => _signature.ProjectileSpeed == 0f || Flown(bolt) > bolt.Reach + HitReach);
            _bolts.Add(cast);
        }

        /// <summary>Kept for the frame's end: a bolt that hits as it leaves does so before its cast is played.</summary>
        protected override void OnHit(HitEvent hit) => _hits.Add(hit);

        private void LateUpdate()
        {
            if (_driver != null && _driver.PausedForScreen != _held)
            {
                _held = !_held;
                foreach (ParticleSystem system in GetComponentsInChildren<ParticleSystem>())
                {
                    if (_held)
                    {
                        system.Pause();
                    }
                    else
                    {
                        system.Play();
                    }
                }
            }

            if (_held)
            {
                return;
            }

            _clock += Time.deltaTime;
            foreach (HitEvent hit in _hits)
            {
                Land(hit);
            }

            _hits.Clear();
            for (int i = 0; i < _pieces.Count;)
            {
                Piece piece = _pieces[i];
                if (piece.Due > _clock)
                {
                    i++;
                    continue;
                }

                _pieces.RemoveAt(i);
                Throw(piece);
            }
        }

        private float Flown(Cast bolt) => (_clock - bolt.Began) * _signature.ProjectileSpeed;

        /// <summary>A hit is its attacker's nearest bolt's, if one is near: that bolt's row ends, and the hit's pieces begin.</summary>
        private void Land(in HitEvent hit)
        {
            if (hit.IsDamageOverTime || hit.IsPartner || !(hit.Attacker is CharacterActor attacker))
            {
                return;
            }

            Vector3 at = hit.Position;
            Cast hitter = null;
            float nearest = HitReach;
            foreach (Cast bolt in _bolts)
            {
                float gap = Mathf.Abs((at.x - bolt.Feet.x) * bolt.Facing - Flown(bolt));
                if (bolt.Owner == attacker.PlayerId.Value && gap <= nearest && Mathf.Abs(at.z - bolt.Feet.z) <= LaneDepth)
                {
                    hitter = bolt;
                    nearest = gap;
                }
            }

            if (hitter != null)
            {
                _bolts.Remove(hitter);
                _pieces.RemoveAll(piece => piece.Cast == hitter && piece.Cue.Starts == Start.Bolt);
                Begin(Start.Hit, new Cast { Look = hitter.Look, Power = hitter.Power }, new Vector3(at.x, 0f, at.z), HitHeight + Mathf.Max(0f, at.y), 0f, _clock);
            }
        }

        /// <summary>Queues the pieces of every cue this starts, from the hit or the piece of this height and life.</summary>
        private void Begin(Start start, Cast cast, Vector3 from, float height, float life, float now)
        {
            foreach (Cue cue in _cues)
            {
                if (cue.Starts != start)
                {
                    continue;
                }

                Look look = cue.Looks.Length == 0 ? new Look { Count = cue.Count } : cue.Looks[Mathf.Clamp(cast.Look, 1, cue.Looks.Length) - 1];
                var piece = new Piece { Cue = cue, Cast = cast, From = from, Height = height, Drawing = look.Rest, Smaller = look.Smaller };
                for (float at = Random.Range(0f, cue.Every.y); cue.Every.y > 0f && at < life; at += Random.Range(cue.Every.x, cue.Every.y))
                {
                    piece.Due = now + at;
                    _pieces.Add(piece);
                }

                int count = Mathf.RoundToInt(look.Count * (1f + cue.Gains.x * cast.Power));
                for (int i = 0; i < count; i++)
                {
                    piece.Along = i / Mathf.Max(1f, count - 1f);
                    piece.Mirrored = cue.Alternates && i % 2 == 1;
                    piece.Drawing = i == 0 ? look.First : look.Rest;
                    piece.Due = now + cue.Share * life + Mathf.Lerp(cue.Due.x, cue.Due.y, piece.Along)
                        + (start == Start.Bolt ? Row(cue.First, cue.Last, piece) / _signature.ProjectileSpeed : 0f);
                    _pieces.Add(piece);
                }
            }
        }

        private void Throw(in Piece piece)
        {
            Cue cue = piece.Cue;
            float facing = piece.Cast.Facing;
            Vector3 at = piece.From + new Vector3(facing * Row(cue.First, cue.Last, piece), 0f, 0f);
            float growth = cue.Grows == Growth.Chance ? Random.value : cue.Grows == Growth.Row ? piece.Along : Closeness(at, facing);
            float size = Mathf.Lerp(cue.Size.x, cue.Size.y, growth) * (cue.Scaled ? piece.Height : 1f) * (1f - piece.Smaller);
            float life = Random.Range(cue.Life.x, cue.Life.y);
            Vector3 stray = Between(cue.Least + cue.Tall.x * piece.Height * Vector3.up, cue.Most + cue.Tall.y * piece.Height * Vector3.up);
            Vector3 speed = Between(cue.Slowest, cue.Fastest) + Row(cue.FirstSpeed, cue.LastSpeed, piece) * Vector3.right;
            float taller = 1f + cue.Gains.y * piece.Cast.Power;
            speed.y *= 1f + cue.Gains.z * piece.Cast.Power;
            if (cue.Gathers > 0f)
            {
                Vector3 away = Random.insideUnitSphere * cue.Gathers;
                stray += away;
                speed = -away / life;
            }

            var emit = new ParticleSystem.EmitParams
            {
                position = at + new Vector3(facing * stray.x, stray.y, stray.z),
                velocity = new Vector3(facing * speed.x, speed.y, speed.z),
                startLifetime = life,
                applyShapeToPosition = false,
            };
            if (cue.Wide > 0f)
            {
                float way = (cue.Faces ? facing : 1f) * (piece.Mirrored ? -1f : 1f);
                emit.startSize3D = new Vector3(way * cue.Wide * (cue.Spans ? piece.Cast.Reach : size), taller * size, 1f);
                emit.angularVelocity = facing * cue.Spin;
            }
            else if (size > 0f)
            {
                emit.startSize = size;
            }

            if (cue.Turned != Vector2.zero)
            {
                emit.rotation = Random.Range(cue.Turned.x, cue.Turned.y);
            }

            foreach (ParticleSystem system in cue.Systems)
            {
                if (cue.Wide == 0f && taller > 1f)
                {
                    emit.startSize3D = size > 0f ? new Vector3(size, taller * size, 1f)
                        : new Vector3(system.main.startSize.Evaluate(0f, Random.value), taller * system.main.startSizeY.constant, 1f);
                }

                In(system, piece.Drawing, cue.Covers).Emit(emit, 1);
            }

            if (cue.Stands)
            {
                Begin(Start.Piece, piece.Cast, emit.position, size, life, piece.Due);
            }
        }

        /// <summary>What throws a system's pieces in another drawing: a copy of it, made when a cast first needs it and kept
        /// for every caster's. For a piece that covers others it is one with nothing left in it, brought to the top.</summary>
        private ParticleSystem In(ParticleSystem system, Texture2D drawing, bool covers)
        {
            if (drawing == null)
            {
                return system;
            }

            int spare = 0;
            while (covers && _copies.TryGetValue((system, drawing, spare), out ParticleSystem used) && used.particleCount > 0)
            {
                spare++;
            }

            if (!_copies.TryGetValue((system, drawing, spare), out ParticleSystem copy))
            {
                copy = _copies[(system, drawing, spare)] = Instantiate(system, transform);
                copy.name = system.name;
                var block = new MaterialPropertyBlock();
                block.SetTexture(BaseMap, drawing);
                copy.GetComponent<ParticleSystemRenderer>().SetPropertyBlock(block);
            }

            if (covers)
            {
                _covered = _covered % short.MaxValue + 1;
                copy.GetComponent<ParticleSystemRenderer>().sortingOrder = _covered;
            }

            return copy;
        }

        /// <summary>0 with nothing ahead in the lane or far from it, 1 right at the nearest target ahead.</summary>
        private float Closeness(Vector3 at, float facing)
        {
            float nearest = GrowsWithin;
            foreach (SimTarget target in _driver.Targets.Ordered)
            {
                float ahead = (target.Position.x - at.x) * facing;
                if (!target.IsDepleted && Mathf.Abs(target.Position.z - at.z) <= LaneDepth && ahead >= -0.3f)
                {
                    nearest = Mathf.Min(nearest, Mathf.Max(0f, ahead));
                }
            }

            return 1f - nearest / GrowsWithin;
        }

        /// <summary>A row's value for one piece, each end a share of the reach and units more.</summary>
        private static float Row(Vector2 first, Vector2 last, in Piece piece)
        {
            Vector2 value = Vector2.Lerp(first, last, piece.Along);
            return value.x * piece.Cast.Reach + value.y;
        }

        private static Vector3 Between(Vector3 least, Vector3 most) => new Vector3(
            Random.Range(least.x, most.x), Random.Range(least.y, most.y), Random.Range(least.z, most.z));
    }
}
