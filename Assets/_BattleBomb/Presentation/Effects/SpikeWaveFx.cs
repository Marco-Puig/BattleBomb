using System.Collections.Generic;
using BattleBomb.Core.Combat;
using BattleBomb.Gameplay.Characters;
using BattleBomb.Gameplay.Data;
using BattleBomb.Gameplay.Simulation;
using UnityEngine;

namespace BattleBomb.Presentation.Effects
{
    /// <summary>
    /// An element's travelling signature drawn as a wave of spikes along the ground (EFFECTS, the eight
    /// beats). The simulation's bolt is the wave's leading edge: sparkles gather in the hand through
    /// the windup and burst out on the cast; spikes pop up behind the edge as it travels, bigger the
    /// nearer it is to the target ahead in its lane, with smaller ones fanned at the sides; the hit
    /// nearest the edge builds a cluster up in stages, tall enough to reach a target off the ground,
    /// with pale cracks spreading from it and kicked-up chunks; everything melts from the top and
    /// breaks into shards, and snow,
    /// mist and sparkles linger. The flash and shake stay ImpactFx's, on a crit only. Which element it
    /// draws is authored on the prefab. It reads only replicated state, the projectile list, the
    /// players and the hit event, so a guest draws it too.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SpikeWaveFx : MonoBehaviour
    {
        private const float MaxJump = 4f;

        [Tooltip("Driver whose bolts and hits are drawn. Leave empty to find the one in the scene.")]
        [SerializeField] private SimulationDriver _driver;

        [Tooltip("The element whose bolt this draws as a wave.")]
        [SerializeField] private ElementDefinition _element;

        [SerializeField] private ParticleSystem _spikes;
        [SerializeField] private ParticleSystem _sideSpikes;
        [SerializeField] private ParticleSystem _cluster;
        [SerializeField] private ParticleSystem _cracks;
        [SerializeField] private ParticleSystem _chunks;
        [SerializeField] private ParticleSystem _shards;
        [SerializeField] private ParticleSystem _frost;
        [SerializeField] private ParticleSystem _snow;
        [SerializeField] private ParticleSystem _sparkles;

        [Tooltip("Ground between one spike and the next.")]
        [SerializeField] private float _spacing = 0.45f;

        [Tooltip("A spike's drawing's height far from the target, and right by it; the spike fills its lower half.")]
        [SerializeField] private Vector2 _spikeHeight = new Vector2(0.9f, 2.5f);

        [Tooltip("How far from the target the spikes begin to grow.")]
        [SerializeField] private float _growOver = 5f;

        [Tooltip("How far across depth a target may stand and still be in the wave's lane.")]
        [SerializeField] private float _laneDepth = 1f;

        [Tooltip("How far to each side in depth the small spikes stand, and their size against the spike they flank.")]
        [SerializeField] private float _sideOffset = 0.35f;
        [SerializeField] private float _sideScale = 0.55f;

        [Tooltip("The cluster's drawing's height at the hit; it erupts that much taller again for a target off the ground.")]
        [SerializeField] private float _clusterHeight = 2.8f;

        [Tooltip("Seconds between the cluster's stages: a small piece, a bigger one, then the whole.")]
        [SerializeField] private float _clusterStage = 0.08f;

        [Tooltip("Seconds after a spike, and after the cluster, pops that it breaks into shards.")]
        [SerializeField] private float _spikeBreaks = 0.5f;
        [SerializeField] private float _clusterBreaks = 0.75f;

        [Tooltip("How long after its bolt is gone, and how far from its edge, a hit may come and still be the wave's.")]
        [SerializeField] private float _hitWindow = 0.4f;
        [SerializeField] private float _hitReach = 3f;

        [Tooltip("Where the hand is against the caster's feet, facing right.")]
        [SerializeField] private Vector3 _hand = new Vector3(0.35f, 0.9f, -0.1f);

        private readonly List<Wave> _waves = new List<Wave>();
        private readonly List<Breakup> _breakups = new List<Breakup>();
        private readonly List<Stage> _stages = new List<Stage>();

        private sealed class Wave
        {
            public int Owner;
            public float Facing;
            public Vector3 Edge;
            public float NextX;
            public float Ended = -1f;
            public bool Burst;
            public bool Seen;
        }

        private struct Breakup
        {
            public Vector3 At;
            public float Height;
            public int Shards;
            public float Due;
            public bool Lingers;
        }

        private struct Stage
        {
            public Vector3 At;
            public Vector3 Size;
            public float Due;
        }

        public bool Draws(ElementId element) => _element != null && _element.Id == element;

        /// <summary>A player's bolt of this element: the wave draws it, so nothing else should.</summary>
        public bool Draws(in ProjectileState projectile) => projectile.FromPlayer && Draws(projectile.Element);

        private void OnEnable()
        {
            if (_driver == null)
            {
                _driver = FindAnyObjectByType<SimulationDriver>();
            }

            if (_driver != null)
            {
                _driver.HitLanded += OnHit;
            }
        }

        private void OnDisable()
        {
            if (_driver != null)
            {
                _driver.HitLanded -= OnHit;
            }

            _waves.Clear();
            _breakups.Clear();
            _stages.Clear();
        }

        private void LateUpdate()
        {
            if (_driver == null)
            {
                return;
            }

            float now = Time.time;
            Gather();
            Follow(now);
            Build(now);
            BreakUp(now);
        }

        /// <summary>Beat 1: while a caster of this element winds up, sparkles stream into their hand.</summary>
        private void Gather()
        {
            IReadOnlyList<CharacterActor> players = _driver.Characters.Ordered;
            for (int i = 0; i < players.Count; i++)
            {
                CharacterActor player = players[i];
                if (player.CastInHand != MagicCastKind.Splash || player.CombatPhase != AttackPhase.Startup
                    || !Draws(player.Element))
                {
                    continue;
                }

                Vector3 hand = HandOf(player);
                Vector3 from = Random.insideUnitSphere * 0.55f;
                const float Arrive = 0.15f;
                _sparkles.Emit(new ParticleSystem.EmitParams
                {
                    position = hand + from,
                    velocity = -from / Arrive,
                    startLifetime = Arrive,
                    startSize = Random.Range(0.1f, 0.18f),
                    applyShapeToPosition = false,
                }, 1);
            }
        }

        /// <summary>Each of this element's bolts in flight is a wave's edge: claim it, or start a wave at it.</summary>
        private void Follow(float now)
        {
            for (int w = 0; w < _waves.Count; w++)
            {
                _waves[w].Seen = false;
            }

            float lead = _driver.Alpha * _driver.StepDuration;
            IReadOnlyList<ProjectileState> projectiles = _driver.Projectiles;
            for (int i = 0; i < projectiles.Count; i++)
            {
                ProjectileState bolt = projectiles[i];
                if (!Draws(bolt))
                {
                    continue;
                }

                Vector3 edge = bolt.Position + bolt.Velocity * lead;
                float facing = bolt.Velocity.x >= 0f ? 1f : -1f;
                Wave wave = Claim(bolt.OwnerPlayerId, facing, edge) ?? Begin(bolt.OwnerPlayerId, facing, edge);
                wave.Seen = true;
                if (!wave.Burst)
                {
                    Run(wave, edge);
                }

                wave.Edge = edge;
            }

            for (int w = _waves.Count - 1; w >= 0; w--)
            {
                Wave wave = _waves[w];
                if (!wave.Seen && wave.Ended < 0f)
                {
                    wave.Ended = now;
                }

                if (wave.Ended >= 0f && (wave.Burst || now - wave.Ended > _hitWindow))
                {
                    _waves.RemoveAt(w);
                }
            }
        }

        private Wave Claim(int owner, float facing, Vector3 edge)
        {
            Wave best = null;
            float bestGap = float.MaxValue;
            for (int w = 0; w < _waves.Count; w++)
            {
                Wave wave = _waves[w];
                if (wave.Seen || wave.Ended >= 0f || wave.Owner != owner || wave.Facing != facing)
                {
                    continue;
                }

                float gap = (edge.x - wave.Edge.x) * facing;
                if (gap < -0.5f || gap > MaxJump || Mathf.Abs(gap) >= bestGap)
                {
                    continue;
                }

                best = wave;
                bestGap = Mathf.Abs(gap);
            }

            return best;
        }

        /// <summary>A new bolt: the wave starts at the caster's feet if they are where it left, with the
        /// hand's burst; a bolt first seen far from its caster starts where it is.</summary>
        private Wave Begin(int owner, float facing, Vector3 edge)
        {
            var wave = new Wave { Owner = owner, Facing = facing, Edge = edge, NextX = edge.x };
            CharacterActor caster = Caster(owner);
            if (caster != null && Mathf.Abs(caster.Position.x - edge.x) < 3f
                && (edge.x - caster.Position.x) * facing >= -0.1f)
            {
                wave.NextX = caster.Position.x + facing * _spacing;
                Vector3 hand = HandOf(caster);
                _frost.Emit(new ParticleSystem.EmitParams
                {
                    position = hand,
                    velocity = new Vector3(facing * 1.2f, 0.2f, 0f),
                    startSize = 0.7f,
                    applyShapeToPosition = false,
                }, 1);
                for (int i = 0; i < 6; i++)
                {
                    _sparkles.Emit(new ParticleSystem.EmitParams
                    {
                        position = hand,
                        velocity = new Vector3(facing * Random.Range(0.8f, 2.4f), Random.Range(-0.8f, 1.4f), Random.Range(-0.5f, 0.5f)),
                        startLifetime = Random.Range(0.25f, 0.4f),
                        startSize = Random.Range(0.12f, 0.2f),
                        applyShapeToPosition = false,
                    }, 1);
                }
            }

            _waves.Add(wave);
            return wave;
        }

        /// <summary>Beats 2–4: a spike at every stretch of ground the edge has passed.</summary>
        private void Run(Wave wave, Vector3 edge)
        {
            while ((edge.x - wave.NextX) * wave.Facing >= 0f)
            {
                Pop(wave, new Vector3(wave.NextX, 0f, edge.z));
                wave.NextX += wave.Facing * _spacing * Random.Range(0.8f, 1.2f);
            }
        }

        private void Pop(Wave wave, Vector3 at)
        {
            float height = Mathf.Lerp(_spikeHeight.x, _spikeHeight.y, Closeness(wave, at));
            Vector3 spot = at + new Vector3(0f, 0f, Random.Range(-0.08f, 0.08f));
            _spikes.Emit(new ParticleSystem.EmitParams
            {
                position = spot,
                startSize3D = new Vector3(height * 0.5f, height, 1f),
                rotation = Random.Range(-6f, 6f),
                applyShapeToPosition = false,
            }, 1);

            for (int side = -1; side <= 1; side += 2)
            {
                _sideSpikes.Emit(new ParticleSystem.EmitParams
                {
                    position = at + new Vector3(-wave.Facing * Random.Range(0f, 0.15f), 0f, side * _sideOffset),
                    startSize = height * _sideScale * Random.Range(0.8f, 1.1f),
                    rotation = Random.Range(-10f, 10f),
                    applyShapeToPosition = false,
                }, 1);
            }

            _breakups.Add(new Breakup { At = spot, Height = height, Shards = 2, Due = Time.time + _spikeBreaks });
        }

        /// <summary>0 with nothing ahead in the lane or far from it, 1 right at the nearest target ahead.</summary>
        private float Closeness(Wave wave, Vector3 at)
        {
            float nearest = float.MaxValue;
            IReadOnlyList<ISimTarget> targets = _driver.Targets.Ordered;
            for (int i = 0; i < targets.Count; i++)
            {
                ISimTarget target = targets[i];
                if (target.IsDepleted || Mathf.Abs(target.Position.z - at.z) > _laneDepth)
                {
                    continue;
                }

                float ahead = (target.Position.x - at.x) * wave.Facing;
                if (ahead >= -0.3f)
                {
                    nearest = Mathf.Min(nearest, Mathf.Max(0f, ahead));
                }
            }

            return nearest == float.MaxValue ? 0f : 1f - Mathf.Clamp01(nearest / _growOver);
        }

        /// <summary>The hit nearest a wave's edge, from that wave's caster, is the wave arriving.</summary>
        private void OnHit(HitEvent hit)
        {
            if (hit.IsDamageOverTime || hit.IsPartner || !(hit.Attacker is CharacterActor attacker))
            {
                return;
            }

            float now = Time.time;
            Wave best = null;
            float bestGap = _hitReach;
            for (int w = 0; w < _waves.Count; w++)
            {
                Wave wave = _waves[w];
                if (wave.Burst || wave.Owner != attacker.PlayerId.Value
                    || (wave.Ended >= 0f && now - wave.Ended > _hitWindow)
                    || Mathf.Abs(hit.Position.z - wave.Edge.z) > _laneDepth)
                {
                    continue;
                }

                float gap = Mathf.Abs(hit.Position.x - wave.Edge.x);
                if (gap <= bestGap)
                {
                    best = wave;
                    bestGap = gap;
                }
            }

            if (best != null)
            {
                best.Burst = true;
                Burst(hit.Position, now);
            }
        }

        /// <summary>Beats 5 and 6: pale cracks and chunks where it lands, and the cluster around the target.</summary>
        private void Burst(Vector3 at, float now)
        {
            var ground = new Vector3(at.x, 0f, at.z);
            float height = _clusterHeight + Mathf.Max(0f, at.y);
            Vector3 front = ground + new Vector3(0f, 0f, -0.25f);
            _stages.Add(new Stage { At = front + new Vector3(-0.35f, 0f, 0.06f), Size = new Vector3(height * 1.1f, height * 0.55f, 1f), Due = now });
            _stages.Add(new Stage { At = front + new Vector3(0.4f, 0f, 0.03f), Size = new Vector3(height * 1.5f, height * 0.75f, 1f), Due = now + _clusterStage });
            _stages.Add(new Stage { At = front, Size = new Vector3(height * 2f, height, 1f), Due = now + 2f * _clusterStage });
            _cracks.Emit(new ParticleSystem.EmitParams
            {
                position = ground + Vector3.up * 0.015f,
                startSize3D = new Vector3(2.6f, 1.3f, 1f),
                applyShapeToPosition = false,
            }, 1);

            for (int i = 0; i < 6; i++)
            {
                _chunks.Emit(new ParticleSystem.EmitParams
                {
                    position = ground + Vector3.up * 0.2f,
                    velocity = new Vector3(Random.Range(-2.5f, 2.5f), Random.Range(2.5f, 4.5f), Random.Range(-0.8f, 0.8f)),
                    applyShapeToPosition = false,
                }, 1);
            }

            for (int i = 0; i < 2; i++)
            {
                _frost.Emit(new ParticleSystem.EmitParams
                {
                    position = front + new Vector3(Random.Range(-0.6f, 0.6f), Random.Range(0.3f, 0.8f), 0f),
                    velocity = new Vector3(Random.Range(-0.4f, 0.4f), 0.2f, 0f),
                    startSize = Random.Range(1f, 1.4f),
                    applyShapeToPosition = false,
                }, 1);
            }

            _breakups.Add(new Breakup { At = front, Height = height, Shards = 7, Due = now + _clusterBreaks, Lingers = true });
        }

        /// <summary>Beat 6's cluster, a stage at a time: each piece erupts as it comes due.</summary>
        private void Build(float now)
        {
            for (int i = _stages.Count - 1; i >= 0; i--)
            {
                if (_stages[i].Due > now)
                {
                    continue;
                }

                _cluster.Emit(new ParticleSystem.EmitParams
                {
                    position = _stages[i].At,
                    startSize3D = _stages[i].Size,
                    applyShapeToPosition = false,
                }, 1);
                _stages.RemoveAt(i);
            }
        }

        /// <summary>Beats 7 and 8: each spike, melting, breaks into shards; the cluster leaves snow, mist and sparkles.</summary>
        private void BreakUp(float now)
        {
            for (int i = _breakups.Count - 1; i >= 0; i--)
            {
                Breakup breakup = _breakups[i];
                if (breakup.Due > now)
                {
                    continue;
                }

                for (int s = 0; s < breakup.Shards; s++)
                {
                    _shards.Emit(new ParticleSystem.EmitParams
                    {
                        position = breakup.At + Vector3.up * (breakup.Height * Random.Range(0.2f, 0.6f)),
                        velocity = new Vector3(Random.Range(-1.6f, 1.6f), Random.Range(1f, 3f), Random.Range(-0.5f, 0.5f)),
                        startSize = breakup.Height * Random.Range(0.12f, 0.2f),
                        applyShapeToPosition = false,
                    }, 1);
                }

                if (breakup.Lingers)
                {
                    Linger(breakup.At, breakup.Height);
                }

                _breakups.RemoveAt(i);
            }
        }

        private void Linger(Vector3 at, float height)
        {
            for (int i = 0; i < 10; i++)
            {
                _snow.Emit(new ParticleSystem.EmitParams
                {
                    position = at + new Vector3(Random.Range(-1.2f, 1.2f), Random.Range(0.8f, height + 0.4f), Random.Range(-0.4f, 0.4f)),
                    velocity = new Vector3(Random.Range(-0.2f, 0.2f), -Random.Range(0.3f, 0.6f), 0f),
                    applyShapeToPosition = false,
                }, 1);
            }

            for (int i = 0; i < 8; i++)
            {
                _sparkles.Emit(new ParticleSystem.EmitParams
                {
                    position = at + new Vector3(Random.Range(-1f, 1f), Random.Range(0.3f, height), Random.Range(-0.3f, 0.3f)),
                    startLifetime = Random.Range(0.5f, 0.9f),
                    startSize = Random.Range(0.12f, 0.24f),
                    applyShapeToPosition = false,
                }, 1);
            }

            for (int i = 0; i < 2; i++)
            {
                _frost.Emit(new ParticleSystem.EmitParams
                {
                    position = at + new Vector3(Random.Range(-0.8f, 0.8f), 0.3f, 0f),
                    velocity = new Vector3(Random.Range(-0.3f, 0.3f), 0.1f, 0f),
                    startSize = Random.Range(1.2f, 1.6f),
                    applyShapeToPosition = false,
                }, 1);
            }
        }

        private Vector3 HandOf(CharacterActor player)
        {
            float facing = player.Facing == Core.Movement.Facing.Right ? 1f : -1f;
            return player.Position + new Vector3(facing * _hand.x, _hand.y, _hand.z);
        }

        private CharacterActor Caster(int owner)
        {
            IReadOnlyList<CharacterActor> players = _driver.Characters.Ordered;
            for (int i = 0; i < players.Count; i++)
            {
                if (players[i].PlayerId.Value == owner)
                {
                    return players[i];
                }
            }

            return null;
        }
    }
}
