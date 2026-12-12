using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using BattleBomb.Core.Items;
using BattleBomb.Gameplay.Data;
using BattleBomb.Presentation.Effects;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Cue = BattleBomb.Presentation.Effects.SignatureFx.Cue;
using Growth = BattleBomb.Presentation.Effects.SignatureFx.Growth;
using Start = BattleBomb.Presentation.Effects.SignatureFx.Start;

namespace BattleBomb.Editor.Art
{
    /// <summary>
    /// Builds the signature casts' effects, one prefab an element, each from a list of layers: a layer is one drawing,
    /// how its pieces live, grow, turn, fall and fade, and the cues that throw them. Almost all are drawn with the living-sprite shader, which
    /// keeps them moving on the GPU alone: a flame cycles its three drawings and sways, a spike or a rock shakes as it
    /// lands, a crack spreads from its middle, a shard or a pebble tumbles, snow and dust drift. Every system only ever
    /// emits when told, in world space, so one instance of each under the Gameplay scene's cast tells draws every caster's.
    /// </summary>
    public static class CastFxBuilder
    {
        private const string MaterialFolder = "Assets/_BattleBomb/Data/Materials/Effects/Cast";
        private const string LivingShader = "BattleBomb/LivingSprite";

        private static readonly Vector2 AnyWay = new Vector2(0f, Mathf.PI * 2f);
        private static readonly Vector3 Hand = V(0.35f, 0.9f, -0.3f);
        private static readonly Vector3 IceHand = V(0.35f, 0.9f, -0.1f);

        /// <summary>What a cue gains at full power: more pieces, taller ones, or a throw that leaves faster.</summary>
        private static readonly Vector3 More = new Vector3(0.4f, 0f, 0f);
        private static readonly Vector3 Taller = new Vector3(0f, 0.2f, 0f);
        private static readonly Vector3 Faster = new Vector3(0f, 0f, 0.3f);

        /// <summary>Seconds after Ice's hit that its finish breaks up.</summary>
        private static readonly Vector2 Melted = Vector2.one * 0.75f;

        /// <summary>One layer of a cast. Each pair is the least and the most a piece may have; a value left out keeps
        /// the one here.</summary>
        private sealed class Layer
        {
            public string Name;
            public Cue[] Cues = new Cue[0];
            public Material Material;
            public int Order;
            public int Max = 160;
            public Vector2 Life = Vector2.one * 5f;
            public Vector2 Size = Vector2.one;
            /// <summary>Its pieces are given a width and a height, not one size.</summary>
            public bool Sized3D;
            public Vector2 Turned;
            public Vector2 Spin;
            public float Gravity;
            public float Drag;
            public AnimationCurve Speed;
            /// <summary>Its size over its life, or its width alone where it has a <see cref="Height"/>.</summary>
            public AnimationCurve Width;
            /// <summary>Its height over its life, in world units unless <see cref="Sized3D"/>: Size does not reach it.</summary>
            public AnimationCurve Height;
            /// <summary>The shares of its life by which it has faded in and from which it fades out: none, no fade.</summary>
            public Vector2 Fade;
            public float Alpha = 1f;
            public float Pivot;
            /// <summary>Half its pieces are drawn the other way round.</summary>
            public bool Mirrored;
            /// <summary>It lies on the floor.</summary>
            public bool Flat;
        }

        [MenuItem("BattleBomb/Art/Rebuild cast effects")]
        private static void Rebuild()
        {
            AssetDatabase.Refresh();
            RoomKitBuilder.EnsureFolder(MaterialFolder);
            Save("FireLine", "Fire", FireLine("fire", Flames(7), 0.28f));
            Save("FireLine2", "Fire", FireLine("fire-2", Flames(7), 0.31f, Licks("fire-2")), QualityRank.Shiny);
            Save("FireLine3", "Fire", FireLine("fire-3", Flames(5), 0.27f, Licks("fire-3"), Crown(), SecondWave()), QualityRank.Legendary);
            Save("IceWave", "Ice", IceWave());
            Save("EarthWall", "Earth", EarthWall());
            Save("AirGust", "Air", AirGust());
            AssetDatabase.SaveAssets();
        }

        /// <summary>A flame is a bed and a tongue thrown together, the line of them running out as a wave.</summary>
        private static Cue Flames(int count) => new Cue { Stands = true, Count = count, Due = new Vector2(0f, 0.28f), Gains = More + Taller,
            First = new Vector2(0f, 0.3f), Last = new Vector2(1f, -0.3f), Least = V(-0.12f, 0f, -0.45f), Most = V(0.12f, 0f, -0.15f) };

        private static Material Bed(string look) => Living($"{look}-bed", Art($"{look}-flame-tongue-c"), rate: new Vector2(8f, 12f), flip: true,
            sway: new Vector4(0.04f, 0.8f, 1.2f, 1f), jitter: new Vector2(0.06f, 2f));

        /// <summary>Fire in one of its looks: the drawings are the look's, its bed's base is this far below its middle, and
        /// the layers besides are its own.</summary>
        private static Layer[] FireLine(string look, Cue flames, float bed, params Layer[] own) => new[]
        {
            // The wide low flame each tongue stands in: it rises flat out of the floor, burns, and sinks back.
            new Layer
            {
                Name = "Beds", Cues = new[] { flames }, Life = new Vector2(0.6f, 0.8f), Size = new Vector2(1.05f, 1.25f), Pivot = bed, Fade = new Vector2(0.04f, 0.65f),
                Width = Curve(0f, 0.6f, 0.15f, 1.15f, 1f, 1f), Height = Curve(0f, 0f, 0.15f, 0.95f, 0.6f, 0.8f, 1f, 0.2f),
                Material = Bed(look),
            },
            // The tall flame: it rises out of nothing, burns rooted where it stands, then dies down short.
            new Layer
            {
                Name = "Tongues", Cues = new[] { flames }, Order = 1,
                Life = new Vector2(0.6f, 0.8f), Size = new Vector2(1f, 1.25f), Turned = new Vector2(-0.05f, 0.05f),
                Pivot = 0.41f, Fade = new Vector2(0.05f, 0.7f),
                Width = Curve(0f, 0.5f, 0.15f, 1.05f, 0.3f, 1f, 0.75f, 0.95f, 1f, 0.5f),
                Height = Curve(0f, 0f, 0.18f, 1.1f, 0.3f, 1f, 0.7f, 0.95f, 1f, 0.15f),
                Material = Living($"{look}-tongue", Strip($"{look}-tongues", 46, $"{look}-flame-tongue-a", $"{look}-flame-tongue-b", $"{look}-flame-tongue-c"),
                    frames: 3f, rate: new Vector2(12.5f, 20f), flip: true, sway: new Vector4(0.07f, 1.2f, 2.2f, 1f), jitter: new Vector2(0.08f, 2.5f)),
            },
            // Sparks rising off a flame the whole time it burns, and more as it dies down, shrinking as they fade.
            new Layer
            {
                Name = "Embers", Order = 2, Max = 448, Life = new Vector2(0.6f, 1f), Size = new Vector2(0.08f, 0.15f), Turned = AnyWay,
                Spin = new Vector2(-3f, 3f), Gravity = -0.08f, Width = AnimationCurve.Linear(0f, 1f, 1f, 0.4f), Fade = new Vector2(0.05f, 0.55f),
                Material = Living($"{look}-ember", Art($"{look}-ember"), sway: new Vector4(0.08f, 0f, 1.1f, 0f), tumble: 1.2f),
                Cues = new[] { new Cue { Starts = Start.Piece, Count = 0, Every = new Vector2(0.063f, 0.117f), Least = V(-0.2f, 0.35f, -0.05f),
                    Most = V(0.2f, 0.9f, -0.05f), Slowest = V(-0.2f, 0.9f, -0.2f), Fastest = V(0.5f, 1.7f, 0.2f), Gains = Faster },
                    new Cue { Starts = Start.Piece, Share = 1f, Count = 3, Least = V(-0.3f, 0.05f, -0.05f), Most = V(0.3f, 0.3f, -0.05f),
                    Slowest = V(-0.3f, 0.5f, -0.2f), Fastest = V(0.3f, 1.1f, 0.2f), Gains = Faster } },
            },
            Burst(3, Living($"{look}-burst", Art($"{look}-flame-burst"), rate: Vector2.one * 14f, flip: true, jitter: new Vector2(0.1f, 4f))),
        }.Concat(own).ToArray();

        /// <summary>A small curl torn off each flame's tip, rising as it burns out.</summary>
        private static Layer Licks(string look) => new Layer
        {
            Name = "Licks", Order = 2, Life = new Vector2(0.3f, 0.45f), Size = new Vector2(0.7f, 0.95f), Turned = new Vector2(-0.4f, 0.4f),
            Width = Curve(0f, 0.5f, 0.2f, 1f, 1f, 0.4f), Fade = new Vector2(0.1f, 0.6f),
            Material = Living($"{look}-lick", Strip($"{look}-licks", 149, $"{look}-flame-lick-a", $"{look}-flame-lick-b"), frames: 2f, flip: true,
                sway: new Vector4(0.06f, 0f, 1.5f, 0f)),
            Cues = new[] { new Cue { Starts = Start.Piece, Share = 0.45f, Least = V(-0.1f, 0.65f, -0.05f), Most = V(0.1f, 0.85f, -0.05f),
                Slowest = V(-0.1f, 0.7f, 0f), Fastest = V(0.4f, 1f, 0f), Gains = Faster } },
        };

        /// <summary>One fan of tall flames as the line's last flame rises, its far edge at the reach, behind whoever stands there.</summary>
        private static Layer Crown() => new Layer
        {
            Name = "Crown", Order = -1, Max = 8, Life = Vector2.one * 0.25f, Size = Vector2.one * 2.6f, Pivot = 0.33f, Fade = new Vector2(0.1f, 0.7f),
            Width = Curve(0f, 0.5f, 0.35f, 1f, 1f, 0.9f), Height = Curve(0f, 0f, 0.35f, 2.7f, 0.6f, 2.6f, 1f, 0.8f),
            Material = Living("fire-3-crown", Art("fire-3-flame-crown"), sway: new Vector4(0.06f, 1f, 2f, 1f)),
            Cues = new[] { new Cue { Due = Vector2.one * 0.28f, First = new Vector2(1f, -1.1f), Least = V(0f, 0f, 0.5f), Most = V(0f, 0f, 0.5f) } },
        };

        /// <summary>Low flames that run the line as its first ones die.</summary>
        private static Layer SecondWave() => new Layer
        {
            Name = "Wave", Life = Vector2.one * 0.3f, Size = new Vector2(0.85f, 1f), Pivot = 0.27f, Fade = new Vector2(0.05f, 0.6f), Material = Bed("fire-3"),
            Width = Curve(0f, 0.6f, 0.3f, 1.1f, 1f, 1f), Height = Curve(0f, 0f, 0.3f, 0.8f, 1f, 0.1f),
            Cues = new[] { new Cue { Count = 5, Due = new Vector2(0.6f, 0.78f), First = new Vector2(0f, 0.55f), Last = new Vector2(1f, -0.55f),
                Least = V(-0.1f, 0f, -0.45f), Most = V(0.1f, 0f, -0.15f), Gains = More + Taller } },
        };

        private static Layer[] IceWave() => new[]
        {
            // Pale cracks lying on the floor where the wave lands, drawn out from the hit (the shader's reveal).
            new Layer
            {
                Name = "Cracks", Order = -1, Max = 8, Life = Vector2.one * 1.6f, Sized3D = true, Flat = true, Fade = new Vector2(0f, 0.45f),
                Material = Living("ice-crack", Art("ice-floor-crack"), reveal: 0.25f),
                Cues = new[] { new Cue { Starts = Start.Hit, Least = V(0f, 0.015f, 0f), Most = V(0f, 0.015f, 0f), Size = Vector2.one * 1.3f, Wide = 2f } },
            },
            // A spike erupts past its height and settles in a tenth of a second, then melts down from the top.
            new Layer
            {
                Name = "Spikes", Max = 160, Life = Vector2.one * 0.65f, Sized3D = true, Pivot = 0.5f, Fade = new Vector2(0f, 0.85f),
                Width = Curve(0f, 0.5f, 0.09f, 1.15f, 0.155f, 1f, 0.7f, 1f, 1f, 0.6f),
                Height = Curve(0f, 0f, 0f, 0f, 0.09f, 1.15f, 0.155f, 1f, 0.7f, 1f, 1f, 0f),
                Material = Living("ice-spike", Art("ice-spike-a"), shake: new Vector3(0.035f, 22f, 0.35f)),
                Cues = new[] { new Cue { Starts = Start.Bolt, Stands = true, Count = 16, First = new Vector2(0f, 0.45f), Last = new Vector2(1f, -0.8f),
                    Least = V(-0.05f, 0f, -0.08f), Most = V(0.05f, 0f, 0.08f), Size = new Vector2(0.9f, 2.5f), Grows = Growth.Target, Wide = 0.5f,
                    Turned = new Vector2(-6f, 6f), Gains = More + Taller } },
            },
            // The small ones come a beat after the spike they flank, one to each side.
            new Layer
            {
                Name = "SideSpikes", Max = 160, Life = Vector2.one * 0.55f, Pivot = 0.5f, Mirrored = true, Fade = new Vector2(0f, 0.85f),
                Width = Curve(0f, 0.5f, 0.08f + 0.09f, 1.15f, 0.08f + 0.155f, 1f, 0.7f, 1f, 1f, 0.6f),
                Height = Curve(0f, 0f, 0.08f, 0f, 0.08f + 0.09f, 1.15f, 0.08f + 0.155f, 1f, 0.7f, 1f, 1f, 0f),
                Material = Living("ice-side-spike", Art("ice-spike-b"), shake: new Vector3(0.03f, 24f, 0.45f)),
                Cues = new[] { -0.35f, 0.35f }.Select(side => new Cue { Starts = Start.Piece, Least = V(-0.15f, 0f, side), Most = V(0f, 0f, side),
                    Size = new Vector2(0.44f, 0.605f), Scaled = true, Turned = new Vector2(-10f, 10f), Gains = Taller }).ToArray(),
            },
            // The big finish around the target, one piece a stage, each erupting, holding and melting like a spike.
            new Layer
            {
                Name = "Cluster", Max = 24, Life = Vector2.one, Sized3D = true, Pivot = 0.5f, Fade = new Vector2(0f, 0.85f),
                Width = Curve(0f, 0.6f, 0.06f, 1.1f, 0.1f, 1f, 0.75f, 1f, 1f, 0.7f),
                Height = Curve(0f, 0f, 0.06f, 1.15f, 0.1f, 1f, 0.75f, 1f, 1f, 0f),
                Material = Living("ice-cluster", Art("ice-spike-cluster"), shake: new Vector3(0.05f, 18f, 0.3f)),
                Cues = new[] { V(-0.35f, 0.55f, -0.19f), V(0.4f, 0.75f, -0.22f), V(0f, 1f, -0.25f) }.Select((piece, i) => new Cue { Starts = Start.Hit,
                    Due = Vector2.one * 0.08f * i, Least = V(piece.x, 0f, piece.z), Most = V(piece.x, 0f, piece.z), Size = Vector2.one * piece.y,
                    Scaled = true, Wide = 2f, Gains = Taller }).ToArray(),
            },
            Debris("Chunks", 1, 0.55f, 0.8f, 2f, Living("ice-chunk", Art("ice-ice-chunk"), tumble: 1.2f), new Cue { Starts = Start.Hit, Count = 6,
                Least = V(0f, 0.2f, 0f), Most = V(0f, 0.2f, 0f), Slowest = V(-2.5f, 2.5f, -0.8f), Fastest = V(2.5f, 4.5f, 0.8f),
                Gains = More + Faster }),
            // A spike breaks into two as it melts, the finish into seven.
            Debris("Shards", 1, 0.45f, 0.7f, 1.6f, Living("ice-shard", Art("ice-shard-a"), tumble: 1.6f), new[] { Start.Piece, Start.Hit }.Select(
                start => new Cue { Starts = start, Count = start == Start.Hit ? 7 : 2, Share = 0.5f / 0.65f, Tall = new Vector2(0.2f, 0.6f),
                Due = start == Start.Hit ? Melted : Vector2.zero, Least = V(0f, 0f, start == Start.Hit ? -0.25f : 0f),
                Most = V(0f, 0f, start == Start.Hit ? -0.25f : 0f), Slowest = V(-1.6f, 1f, -0.5f), Fastest = V(1.6f, 3f, 0.5f),
                Size = new Vector2(0.12f, 0.2f), Scaled = true, Gains = start == Start.Hit ? More + Faster : Faster }).ToArray()),
            // Mist: a soft puff that swells fast, then slower, drifting as it fades.
            new Layer
            {
                Name = "Frost", Order = 1, Life = new Vector2(0.9f, 1.3f), Turned = new Vector2(-0.3f, 0.3f), Fade = new Vector2(0.1f, 0.3f), Alpha = 0.8f,
                Width = Curve(0f, 0.5f, 0.25f, 1.1f, 1f, 1.5f),
                Material = Living("ice-frost", Art("ice-frost-puff"), sway: new Vector4(0.05f, 0f, 0.5f, 0f)),
                Cues = new[] { new Cue { Least = IceHand, Most = IceHand, Slowest = V(1.2f, 0.2f, 0f), Fastest = V(1.2f, 0.2f, 0f), Size = Vector2.one * 0.7f },
                    new Cue { Starts = Start.Hit, Count = 2, Least = V(-0.6f, 0.3f, -0.25f), Most = V(0.6f, 0.8f, -0.25f),
                    Slowest = V(-0.4f, 0.2f, 0f), Fastest = V(0.4f, 0.2f, 0f), Size = new Vector2(1f, 1.4f) },
                    new Cue { Starts = Start.Hit, Count = 2, Due = Melted, Least = V(-0.8f, 0.3f, -0.25f), Most = V(0.8f, 0.3f, -0.25f),
                    Slowest = V(-0.3f, 0.1f, 0f), Fastest = V(0.3f, 0.1f, 0f), Size = new Vector2(1.2f, 1.6f) } },
            },
            // Snowflakes drifting down after the burst, swaying and turning slowly.
            new Layer
            {
                Name = "Snow", Order = 1, Life = new Vector2(1.2f, 1.8f), Size = new Vector2(0.12f, 0.22f), Turned = AnyWay, Spin = new Vector2(-2f, 2f),
                Fade = new Vector2(0.15f, 0.6f), Material = Living("ice-snow", Art("ice-snowflake"), sway: new Vector4(0.15f, 0f, 0.7f, 0f)),
                Cues = new[] { new Cue { Starts = Start.Hit, Count = 10, Due = Melted, Least = V(-1.2f, 0.8f, -0.65f), Most = V(1.2f, 0.4f, 0.15f),
                    Tall = Vector2.up, Slowest = V(-0.2f, -0.6f, 0f), Fastest = V(0.2f, -0.3f, 0f), Gains = More } },
            },
            // Tiny twinkles, each swelling in and shrinking away: into the hand as it winds up, out of it, and over the finish.
            new Layer
            {
                Name = "Sparkles", Order = 2, Life = Vector2.one * 0.6f, Turned = AnyWay, Width = Curve(0f, 0.3f, 0.3f, 1.2f, 1f, 0f),
                Material = TavernEffectsBuilder.TransparentMaterial($"{MaterialFolder}/ice-sparkle.mat", Art("ice-spark")),
                Cues = new[] { new Cue { Starts = Start.Windup, Least = IceHand, Most = IceHand, Gathers = 0.55f, Life = Vector2.one * 0.15f,
                    Size = new Vector2(0.1f, 0.18f) },
                    new Cue { Count = 6, Least = IceHand, Most = IceHand, Slowest = V(0.8f, -0.8f, -0.5f), Fastest = V(2.4f, 1.4f, 0.5f),
                    Life = new Vector2(0.25f, 0.4f), Size = new Vector2(0.12f, 0.2f) },
                    new Cue { Starts = Start.Hit, Count = 8, Due = Melted, Least = V(-1f, 0.3f, -0.55f), Most = V(1f, 0f, 0.05f), Tall = Vector2.up,
                    Life = new Vector2(0.5f, 0.9f), Size = new Vector2(0.12f, 0.24f) } },
            },
        };

        private static Layer[] EarthWall()
        {
            // A stone erupts tall and narrow past its height in under a tenth of a second, squashes wide as it lands and
            // settles, stands, then crumbles down into the floor, spreading as it sinks. Its drawing's base is
            // `foot` pixels up, and stands a little sunk into the floor.
            Layer Stone(string name, int order, float foot, Material material, params Cue[] cues) => new Layer
            {
                Name = name, Cues = cues, Order = order, Max = 64, Pivot = 0.5f - foot / 512f - 0.03f, Fade = new Vector2(0f, 0.9f), Material = material,
                Width = Curve(0f, 0.7f, 0.1f, 0.9f, 0.16f, 1.06f, 0.22f, 1f, 0.6f, 1f, 1f, 1.15f),
                Height = Curve(0f, 0f, 0.1f, 1.15f, 0.16f, 0.94f, 0.22f, 1f, 0.6f, 1f, 1f, 0f),
            };
            // Stones growing from the first to the last, each standing for a rock's time or a share of it. One alone stays one.
            Cue Stones(int count, float due, float last, Vector2 from, Vector2 to, Vector3 least, Vector3 most, float small, float big, float stands) =>
                new Cue { Stands = true, Count = count, Due = new Vector2(due, last), First = from, Last = to, Least = least, Most = most,
                    Size = new Vector2(small, big), Grows = Growth.Row, Life = new Vector2(0.65f, 0.75f) * stands,
                    Gains = More + Taller };
            // Small rocks in front of the wall, leaning one way and the other by turns.
            Cue Side(int count, float due, float last, Vector2 from, Vector2 to, float small, float big, float lean)
            {
                Cue side = Stones(count, due, last, from, to, V(-0.08f, 0f, -0.85f), V(0.08f, 0f, -0.75f), small, big, 0.85f);
                side.Turned = new Vector2(lean - 4f, lean + 4f);
                return side;
            }
            Material rock = Living("earth-rock", Strip("earth-rocks", 4, "earth-rock-a", "earth-rock-b", "earth-rock-c"),
                frames: 3f, flip: true, shake: new Vector3(0.025f, 20f, 0.35f));
            return new[]
            {
                Burst(4, Living("earth-chips", Art("earth-spark"), rate: Vector2.one * 12f, flip: true), 0.9f, 0.3f),
                Stone("Spire", 0, 39f, Living("earth-spire", Art("earth-pillar-a"), flip: true, shake: new Vector3(0.035f, 18f, 0.3f)),
                    Stones(1, 0.1f, 0f, new Vector2(1f, -0.1f), default, V(0f, 0f, -0.18f), V(0f, 0f, -0.18f), 2.1f, 0f, 1.12f)),
                Stone("Crest", 1, 70f, Living("earth-crest", Art("earth-pillar-b"), flip: true, shake: new Vector3(0.035f, 18f, 0.3f)),
                    Stones(1, 0.085f, 0f, new Vector2(1f, -0.35f), default, V(0f, 0f, -0.3f), V(0f, 0f, -0.3f), 1.9f, 0f, 1.12f)),
                Stone("Rocks", 2, 4f, rock, Stones(4, 0f, 0.08f, new Vector2(0f, 0.65f), new Vector2(1f, -0.55f),
                    V(-0.08f, 0f, -0.4f), V(0.08f, 0f, -0.2f), 0.9f, 1.3f, 1f)),
                Stone("SideRocks", 3, 4f, rock,
                    Side(2, 0.0567f, 0.1233f, new Vector2(1f / 6f, 0.4833f), new Vector2(5f / 6f, -0.1833f), 0.4833f, 0.6167f, 12f),
                    Side(1, 0.09f, 0f, new Vector2(0.5f, 0.15f), default, 0.55f, 0f, -12f)),
                // Kicked up as a stone erupts, and broken off as it crumbles.
                Debris("Pebbles", 3, 0.55f, 0.8f, 1.2f, Living("earth-pebble", Art("earth-pebble"), tumble: 1.5f),
                    new Cue { Starts = Start.Piece, Count = 2, Least = V(-0.2f, 0.15f, -0.05f), Most = V(0.2f, 0.15f, -0.05f),
                    Slowest = V(-0.6f, 2.4f, -0.4f), Fastest = V(1.2f, 3.8f, 0.4f), Gains = Faster },
                    new Cue { Starts = Start.Piece, Count = 3, Share = 0.6f, Least = V(-0.3f, 0f, -0.05f), Most = V(0.3f, 0f, -0.05f),
                    Tall = new Vector2(0.2f, 0.5f), Slowest = V(-1f, 1.2f, -0.3f), Fastest = V(1f, 2.4f, 0.3f), Gains = Faster }),
                // Pale dust: a puff that swells fast, then slower, drifting up as it fades.
                new Layer
                {
                    Name = "Dust", Order = 3, Max = 128, Turned = new Vector2(-0.3f, 0.3f), Fade = new Vector2(0.1f, 0.3f), Alpha = 0.7f,
                    Width = Curve(0f, 0.5f, 0.25f, 1.05f, 1f, 1.3f),
                    Material = Living("earth-dust", Art("earth-dust-puff"), sway: new Vector4(0.05f, 0f, 0.5f, 0f)),
                    Cues = new[] { new Cue { Starts = Start.Piece, Least = V(-0.15f, 0.2f, -0.1f), Most = V(0.15f, 0.2f, -0.1f), Slowest = V(-0.3f, 0.15f, 0f),
                        Fastest = V(0.3f, 0.35f, 0f), Size = Vector2.one * 0.4f, Scaled = true, Life = new Vector2(0.5f, 0.7f) },
                        new Cue { Starts = Start.Piece, Share = 0.6f, Least = V(-0.3f, 0.25f, -0.1f), Most = V(0.3f, 0.4f, -0.1f), Slowest = V(-0.3f, 0.15f, 0f),
                        Fastest = V(0.3f, 0.35f, 0f), Size = new Vector2(0.45f, 0.6f), Scaled = true, Life = new Vector2(0.7f, 1f) } },
                },
            };
        }

        private static Layer[] AirGust()
        {
            // The leaves flutter: they turn slower than other debris, and the air holds them back. Four are kicked up under
            // the gust, and three go up with the lift.
            Layer leaves = Debris("Leaves", 3, 1f, 1.4f, 0.25f, Living("air-leaf", Art("air-leaf"), tumble: 1.2f),
                new Cue { Count = 4, Due = new Vector2(0.06f, 0.15f), First = new Vector2(0f, 0.96f), Last = new Vector2(0.6f, 0.03f),
                    Least = V(-0.2f, 0.05f, -0.5f), Most = V(0.2f, 0.05f, -0.1f), Slowest = V(1.5f, 2.4f, -0.3f), Fastest = V(3f, 3.4f, 0.3f),
                    Gains = More + Faster },
                new Cue { Count = 3, Due = Vector2.one * 0.12f, First = Vector2.right, Last = Vector2.right, Least = V(-0.6f, 0.1f, -0.5f),
                    Most = V(-0.1f, 0.1f, -0.1f), Slowest = V(-0.5f, 3.5f, -0.3f), Fastest = V(1f, 4.8f, 0.3f), Gains = More + Faster });
            leaves.Size = new Vector2(0.2f, 0.32f);
            leaves.Spin = new Vector2(-3f, 3f);
            leaves.Drag = 2f;
            // A swoosh launched at its distance over `carry` comes to rest there, slowed over its life.
            AnimationCurve slows = Curve(0f, 1f, 0.35f, 0.9f, 0.6f, 0.25f, 1f, 0.1f);
            float carry = 0.45f * Enumerable.Range(0, 64).Average(i => slows.Evaluate((i + 0.5f) / 64f));
            return new[]
            {
                Burst(3, Living("air-spark", Art("air-spark"))),
                // A swoosh sets off fast and grows, slows as it reaches its rest, then stretches long and thin as it fades.
                new Layer
                {
                    Name = "Swooshes", Order = 2, Max = 64, Life = Vector2.one * 0.45f, Sized3D = true, Gravity = -0.35f,
                    Speed = slows, Fade = new Vector2(0.04f, 0.6f),
                    Width = Curve(0f, 0.55f, 0.25f, 1f, 0.7f, 1.1f, 1f, 1.5f), Height = Curve(0f, 0.6f, 0.25f, 1f, 0.7f, 0.9f, 1f, 0.35f),
                    Material = Living("air-swoosh", Strip("air-swooshes", 76, "air-swoosh-a", "air-swoosh-c"), frames: 2f, jitter: new Vector2(0.05f, 5f)),
                    Cues = new[] { new Cue { Count = 4, Due = new Vector2(0f, 0.09f), First = new Vector2(0f, 0.6f), Last = new Vector2(0f, 0.6f),
                        FirstSpeed = new Vector2(0f, 0.6f) / carry, LastSpeed = new Vector2(1f, -0.95f) / carry, Least = V(0f, 0.45f, -0.4f),
                        Most = V(0f, 0.95f, -0.2f), Slowest = V(0f, 0.3f, 0f), Fastest = V(0f, 0.3f, 0f), Size = new Vector2(1.05f, 1.7f),
                        Grows = Growth.Row, Wide = 1f, Faces = true, Spin = -45f, Gains = More } },
                },
                // Each line streaks past, stretching out and thinning as it fades.
                new Layer
                {
                    Name = "Lines", Order = 4, Max = 32, Life = Vector2.one * 0.2f, Sized3D = true, Fade = new Vector2(0.05f, 0.4f),
                    Width = Curve(0f, 0.5f, 0.4f, 1.1f, 1f, 1.4f), Height = AnimationCurve.Linear(0f, 1f, 1f, 0.4f),
                    Material = Living("air-line", Art("air-speed-line")),
                    Cues = new[] { new Cue { Count = 3, Due = new Vector2(0f, 0.05f), Least = V(0.2f, 0.25f, -0.65f), Most = V(0.5f, 1.1f, -0.65f),
                        Slowest = V(11f, 0f, 0f), Fastest = V(14f, 0f, 0f), Size = Vector2.one * 0.7f, Wide = 2f, Faces = true, Gains = More } },
                },
                // The lift at the reach: two pieces that rise faster as they go, opening out as they fade.
                new Layer
                {
                    Name = "Spiral", Order = 1, Max = 8, Life = Vector2.one * 0.6f, Sized3D = true, Gravity = -0.3f, Fade = new Vector2(0.03f, 0.5f),
                    Width = Curve(0f, 0.5f, 0.2f, 1.05f, 1f, 1.35f), Height = Curve(0f, 0.5f, 0.2f, 1.05f, 1f, 1.35f),
                    Material = Living("air-spiral", Art("air-spiral")),
                    Cues = new[] { new Cue { Due = Vector2.one * 0.12f, First = new Vector2(1f, -0.3f), Least = V(0f, 0.35f, -0.3f), Most = V(0f, 0.35f, -0.3f),
                        Slowest = V(0f, 2.6f, 0f), Fastest = V(0f, 2.6f, 0f), Size = Vector2.one, Wide = 1f, Faces = true, Spin = -270f } },
                },
                new Layer
                {
                    Name = "Crescent", Order = 1, Max = 8, Life = Vector2.one * 0.42f, Sized3D = true, Gravity = -0.3f, Fade = new Vector2(0.03f, 0.5f),
                    Width = Curve(0f, 0.7f, 0.2f, 1f, 1f, 0.75f), Height = Curve(0f, 0.4f, 0.2f, 1.1f, 1f, 1.5f),
                    Material = Living("air-crescent", Art("air-swoosh-b")),
                    Cues = new[] { new Cue { Due = Vector2.one * 0.15f, First = new Vector2(1f, -0.1f), Least = V(0f, 0.5f, -0.25f), Most = V(0f, 0.5f, -0.25f),
                        Slowest = V(0.4f, 3.5f, 0f), Fastest = V(0.4f, 3.5f, 0f), Size = Vector2.one * 1.4f, Wide = 0.9f / 1.4f, Faces = true } },
                },
                leaves,
            };
        }

        /// <summary>What the cast leaves the hand in: it bursts open, holds a beat and fades.</summary>
        private static Layer Burst(int order, Material material, float size = 1f, float gravity = 0f) => new Layer
        {
            Name = "Burst", Order = order, Max = 8, Life = Vector2.one * 0.32f, Size = new Vector2(size, size), Gravity = gravity,
            Width = Curve(0f, 0.3f, 0.25f, 1.1f, 0.5f, 1f, 1f, 0.85f), Fade = new Vector2(0.02f, 0.45f), Material = material,
            Cues = new[] { new Cue { Least = Hand, Most = Hand, Slowest = V(0.8f, 0f, 0f), Fastest = V(0.8f, 0f, 0f) } },
        };

        /// <summary>Bits thrown up and out, spinning and tumbling, falling and fading.</summary>
        private static Layer Debris(string name, int order, float shortest, float longest, float gravity, Material material, params Cue[] cues) => new Layer
        {
            Name = name, Order = order, Max = 192, Life = new Vector2(shortest, longest), Size = new Vector2(0.16f, 0.28f), Turned = AnyWay,
            Spin = new Vector2(-8f, 8f), Gravity = gravity, Fade = new Vector2(0f, 0.7f), Material = material, Cues = cues,
        };

        /// <summary>Saves an element's effect: a system a layer, and the cues that throw from them, in the layers' order.
        /// A cue that gives its pieces no life has its layer's.</summary>
        private static void Save(string prefab, string element, Layer[] layers, QualityRank from = QualityRank.Nothing) =>
            TavernEffectsBuilder.SavePrefab($"Assets/_BattleBomb/Prefabs/Effects/{prefab}.prefab", root =>
            {
                var fx = new SerializedObject(root.AddComponent<SignatureFx>());
                fx.FindProperty("_element").objectReferenceValue =
                    AssetDatabase.LoadAssetAtPath<ElementDefinition>($"Assets/_BattleBomb/Data/Elements/{element}.asset");
                fx.FindProperty("_from").intValue = (int)from;
                foreach (Layer layer in layers)
                {
                    ParticleSystem system = Make(root.transform, layer);
                    foreach (Cue cue in layer.Cues)
                    {
                        cue.Systems.Add(system);
                        cue.Life = cue.Life == Vector2.zero ? layer.Life : cue.Life;
                    }
                }

                Cue[] cues = layers.SelectMany(layer => layer.Cues).Distinct().ToArray();
                SerializedProperty list = fx.FindProperty("_cues");
                list.arraySize = cues.Length;
                for (int i = 0; i < cues.Length; i++)
                {
                    list.GetArrayElementAtIndex(i).boxedValue = cues[i];
                }

                fx.ApplyModifiedPropertiesWithoutUndo();
            });

        private static Vector3 V(float along, float up, float across) => new Vector3(along, up, across);

        private static string ArtPath(string drawing) =>
            $"Assets/_BattleBomb/Art/effects/{Regex.Match(drawing, "^[a-z]+(-[0-9])?").Value}/AI/{drawing}__ai_v1.png";

        private static Texture2D Art(string drawing) => Texture(ArtPath(drawing));

        private static Texture2D Texture(string path) => RoomKitBuilder.ImportTexture(path, TextureWrapMode.Clamp);

        /// <summary>A living-sprite material showing one drawing, or frames side by side, made or refreshed at its path.</summary>
        private static Material Living(string name, Texture2D texture, float frames = 1f, Vector2 rate = default,
            bool flip = false, Vector4 sway = default, Vector2 jitter = default, Vector3 shake = default,
            float tumble = 0f, float reveal = 0f)
        {
            string path = $"{MaterialFolder}/{name}.mat";
            Shader shader = Shader.Find(LivingShader);
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }

            material.shader = shader;
            material.shaderKeywords = new string[0];
            material.SetTexture("_BaseMap", texture);
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_Frames", frames);
            material.SetVector("_FrameRate", rate);
            material.SetFloat("_Flip", flip ? 1f : 0f);
            material.SetVector("_Sway", sway);
            material.SetVector("_Jitter", jitter);
            material.SetVector("_Shake", shake);
            material.SetFloat("_Tumble", tumble);
            material.SetFloat("_Reveal", reveal);
            material.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>Drawings side by side in square cells, each moved so its base sits <paramref name="baseRow"/>
        /// pixels up and its middle on its cell's, so a piece cycling through them stays rooted where it stands.</summary>
        private static Texture2D Strip(string name, int baseRow, params string[] drawings)
        {
            string path = $"{MaterialFolder}/{name}__strip.png";
            const int Cell = 512;
            var strip = new Texture2D(Cell * drawings.Length, Cell, TextureFormat.RGBA32, false);
            strip.SetPixels32(new Color32[strip.width * strip.height]);
            for (int i = 0; i < drawings.Length; i++)
            {
                var drawing = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                drawing.LoadImage(File.ReadAllBytes(ArtPath(drawings[i])));
                Color32[] pixels = drawing.GetPixels32();
                RectInt drawn = Drawn(pixels, drawing.width, drawing.height);
                var block = new Color32[drawn.width * drawn.height];
                for (int y = 0; y < drawn.height; y++)
                {
                    for (int x = 0; x < drawn.width; x++)
                    {
                        block[y * drawn.width + x] = pixels[(drawn.y + y) * drawing.width + drawn.x + x];
                    }
                }

                strip.SetPixels32(i * Cell + (Cell - drawn.width) / 2, baseRow, drawn.width, drawn.height, block);
                Object.DestroyImmediate(drawing);
            }

            strip.Apply();
            File.WriteAllBytes(path, strip.EncodeToPNG());
            Object.DestroyImmediate(strip);
            AssetDatabase.ImportAsset(path);
            return Texture(path);
        }

        private static RectInt Drawn(Color32[] pixels, int width, int height)
        {
            int left = width;
            int right = -1;
            int bottom = height;
            int top = -1;
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    if (pixels[y * width + x].a <= 8)
                    {
                        continue;
                    }

                    left = Mathf.Min(left, x);
                    right = Mathf.Max(right, x);
                    bottom = Mathf.Min(bottom, y);
                    top = Mathf.Max(top, y);
                }
            }

            return new RectInt(left, bottom, right - left + 1, top - bottom + 1);
        }

        /// <summary>Makes a layer's system. It never runs by itself: the effect emits each piece where it stands.</summary>
        private static ParticleSystem Make(Transform parent, Layer layer)
        {
            ParticleSystem system = TavernEffectsBuilder.Emitter(parent, layer.Name, layer.Material,
                layer.Flat ? ParticleSystemRenderMode.HorizontalBillboard : ParticleSystemRenderMode.Billboard);
            ParticleSystem.MainModule main = system.main;
            main.loop = false;
            main.prewarm = false;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startSpeed = 0f;
            main.maxParticles = layer.Max;
            main.startLifetime = Between(layer.Life);
            main.startSize3D = layer.Sized3D;
            main.startSize = Between(layer.Size);
            main.startRotation = Between(layer.Turned);
            main.gravityModifier = layer.Gravity;
            ParticleSystem.EmissionModule emission = system.emission;
            emission.rateOverTime = 0f;
            ParticleSystem.ShapeModule shape = system.shape;
            shape.enabled = false;
            ParticleSystemRenderer renderer = system.GetComponent<ParticleSystemRenderer>();
            renderer.sortingOrder = layer.Order;
            renderer.pivot = new Vector3(0f, layer.Pivot, 0f);
            renderer.flip = new Vector3(layer.Mirrored ? 0.5f : 0f, 0f, 0f);
            if (layer.Material.shader.name == LivingShader)
            {
                renderer.SetActiveVertexStreams(new List<ParticleSystemVertexStream>
                {
                    ParticleSystemVertexStream.Position,
                    ParticleSystemVertexStream.Color,
                    ParticleSystemVertexStream.UV,
                    ParticleSystemVertexStream.Center,
                    ParticleSystemVertexStream.StableRandomX,
                    ParticleSystemVertexStream.AgePercent,
                });
            }

            if (layer.Spin != Vector2.zero)
            {
                ParticleSystem.RotationOverLifetimeModule spin = system.rotationOverLifetime;
                spin.enabled = true;
                spin.z = Between(layer.Spin);
            }

            if (layer.Speed != null)
            {
                ParticleSystem.VelocityOverLifetimeModule velocity = system.velocityOverLifetime;
                velocity.enabled = true;
                velocity.speedModifier = new ParticleSystem.MinMaxCurve(1f, layer.Speed);
            }

            if (layer.Drag > 0f)
            {
                ParticleSystem.LimitVelocityOverLifetimeModule drag = system.limitVelocityOverLifetime;
                drag.enabled = true;
                drag.limit = 100f;
                drag.drag = layer.Drag;
                drag.multiplyDragByParticleSize = false;
                drag.multiplyDragByParticleVelocity = false;
            }

            if (layer.Width != null)
            {
                ParticleSystem.SizeOverLifetimeModule size = system.sizeOverLifetime;
                size.enabled = true;
                size.separateAxes = layer.Height != null;
                size.x = new ParticleSystem.MinMaxCurve(1f, layer.Width);
                if (layer.Height != null)
                {
                    size.y = new ParticleSystem.MinMaxCurve(1f, layer.Height);
                    size.z = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Constant(0f, 1f, 1f));
                }
            }

            if (layer.Fade != Vector2.zero)
            {
                TavernEffectsBuilder.Fade(system, layer.Fade.x, layer.Fade.y, layer.Alpha);
            }

            return system;
        }

        private static ParticleSystem.MinMaxCurve Between(Vector2 range) =>
            range.x == range.y ? new ParticleSystem.MinMaxCurve(range.x) : new ParticleSystem.MinMaxCurve(range.x, range.y);

        /// <summary>A curve through these points, each a time and its value.</summary>
        private static AnimationCurve Curve(params float[] points)
        {
            var keys = new Keyframe[points.Length / 2];
            for (int i = 0; i < keys.Length; i++)
            {
                keys[i] = new Keyframe(points[2 * i], points[2 * i + 1]);
            }

            return new AnimationCurve(keys);
        }
    }
}
