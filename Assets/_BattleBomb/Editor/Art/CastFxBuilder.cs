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
using Look = BattleBomb.Presentation.Effects.SignatureFx.Look;
using Start = BattleBomb.Presentation.Effects.SignatureFx.Start;

namespace BattleBomb.Editor.Art
{
    /// <summary>
    /// Builds the signature casts' effects, one prefab an element, each from a list of layers: a layer is one drawing,
    /// how its pieces live, grow, turn, fall and fade, and the cues that throw them. A flame plays its drawings once, from its
    /// first moment to its last. A better weapon brings a look with more pieces, bigger ones or other drawings (D63). Almost all are drawn
    /// with the living-sprite shader, which moves the rest on the GPU alone: a spike or a rock shakes as it lands, a crack spreads from its middle, a shard or a pebble tumbles, snow and dust
    /// drift. Every system only ever emits when told, in world space, so one instance of each under the Gameplay scene's
    /// cast tells draws every caster's.
    /// </summary>
    public static class CastFxBuilder
    {
        private const string MaterialFolder = "Assets/_BattleBomb/Data/Materials/Effects/Cast";
        private const string LivingShader = "BattleBomb/LivingSprite";

        /// <summary>The weapon rank that brings each look of a signature cast.</summary>
        internal static readonly QualityRank[] Looks =
            { QualityRank.Nothing, QualityRank.Rusty, QualityRank.Clean, QualityRank.Pristine, QualityRank.Mythical };

        /// <summary>The share of its full size a flame or a stone has in each look.</summary>
        private static readonly float[] Grown = { 0.55f, 0.66f, 0.77f, 0.88f, 1f };

        private static readonly Vector2 AnyWay = new Vector2(0f, Mathf.PI * 2f);
        private static readonly Vector3 Hand = V(0.35f, 0.9f, -0.3f);
        private static readonly Vector3 IceHand = V(0.35f, 0.9f, -0.1f);

        /// <summary>What a cue gains at full power: more pieces, taller ones, or a throw that leaves faster.</summary>
        private static readonly Vector3 More = new Vector3(0.4f, 0f, 0f);
        private static readonly Vector3 Taller = new Vector3(0f, 0.2f, 0f);
        private static readonly Vector3 Faster = new Vector3(0f, 0f, 0.3f);

        /// <summary>Seconds after Ice's hit that its finish breaks up.</summary>
        private static readonly Vector2 Melted = Vector2.one * 0.75f;

        /// <summary>Seconds a floor mark lives, the longest look's; a weaker one has gone before then.</summary>
        private const float MarkLife = 4.5f;

        /// <summary>How a mark cools in looks 1 and 2, then 3, 4 and 5: its row of colours by the second, and the second it starts to go.</summary>
        private static readonly (AnimationCurve Heat, float Goes)[] Cooling =
        {
            (Curve(0f, 0f), 3f), (Curve(0f, 1f, 0.6f, 1f, 2f, 0f), 3.2f), (Curve(0f, 1f, 1.5f, 1f, 3f, 0f), 3.5f),
            (Curve(0f, 2f, 0.5f, 2f, 1.1f, 1f, 2f, 1f, 3.3f, 0f), 3.8f),
        };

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
            /// <summary>The drawings across and down its sheet, and which of them shows over its life.</summary>
            public Vector2Int Grid;
            public AnimationCurve Drawing;
            /// <summary>Half its pieces are drawn the other way round.</summary>
            public bool Mirrored;
            /// <summary>It lies on the floor.</summary>
            public bool Flat;
            /// <summary>Other drawings for looks 3 to 5, the third's for the first piece of its first cue alone: none, its own.</summary>
            public Texture2D Third, Fourth, Fifth;
            /// <summary>A better weapon brings it bigger, up to its full size.</summary>
            public bool Grows;
        }

        [MenuItem("BattleBomb/Art/Rebuild cast effects")]
        private static void Rebuild()
        {
            AssetDatabase.Refresh();
            RoomKitBuilder.EnsureFolder(MaterialFolder);
            Save("FireLine", "Fire", FireLine());
            Save("IceWave", "Ice", IceWave());
            Save("EarthWall", "Earth", EarthWall());
            Save("AirGust", "Air", AirGust());
            AssetDatabase.SaveAssets();
        }

        /// <summary>Bursts that run out to the reach, each bigger than the last, and one rush along the floor in front of
        /// them, as long as the reach.</summary>
        private static Layer[] FireLine() => new[]
        {
            Mark("fire", 1f, 1.9f, new[] { new Cue { First = new Vector2(0.5f, 0f) } },
                0xCE7A3C, 0xB46E42, 0x9C5C38, 0xCE682C, 0xC4421E, 0xFFCE60, 0xFF9630, 0xFFE28C, 0xFFFFF4),
            Alive("Blasts", "fire-blast", Art("fire-blast-tips"), 0, new Vector2Int(4, 2), new Cue { Stands = true, Count = 3, Due = new Vector2(2f, 14f) / 60f,
                First = new Vector2(0f, 0.55f), Last = new Vector2(1f, -0.45f), Least = V(0f, 0f, -0.5f), Most = V(0f, 0f, -0.5f),
                Size = new Vector2(0.8f, 1.2f) * 2.02f, Grows = Growth.Row, Wide = 0.75f, Faces = true, Alternates = true, Gains = More + Taller },
                2, 3, 4, 5, 5, 5, 6, 6),
            Alive("Rush", "fire-rush", null, 1, new Vector2Int(2, 4), new Cue { First = new Vector2(0.516f, 0f), Least = V(0f, 0f, -0.6f),
                Most = V(0f, 0f, -0.6f), Size = Vector2.one * 1.235f, Wide = 1.158f, Spans = true, Faces = true, Gains = Taller },
                2, 3, 5, 5, 6, 6, 6, 6),
            // Sparks rising off a burst the whole time it burns, and more as it dies down, shrinking as they fade.
            new Layer
            {
                Name = "Embers", Order = 2, Max = 448, Life = new Vector2(0.6f, 1f), Size = new Vector2(0.08f, 0.15f), Turned = AnyWay,
                Spin = new Vector2(-3f, 3f), Gravity = -0.08f, Width = AnimationCurve.Linear(0f, 1f, 1f, 0.4f), Fade = new Vector2(0.05f, 0.55f),
                Material = Ember(), Fifth = Art("fire-ember-blue"),
                Cues = new[] { new Cue { Starts = Start.Piece, Count = 0, Every = new Vector2(0.03f, 0.06f), Least = V(-0.5f, 0.35f, -0.05f),
                    Most = V(0.5f, 0.9f, -0.05f), Slowest = V(-0.2f, 0.9f, -0.2f), Fastest = V(0.5f, 1.7f, 0.2f), Gains = Faster },
                    new Cue { Starts = Start.Piece, Share = 1f, Count = 3, Least = V(-0.5f, 0.05f, -0.05f), Most = V(0.5f, 0.3f, -0.05f),
                    Slowest = V(-0.3f, 0.5f, -0.2f), Fastest = V(0.3f, 1.1f, 0.2f), Gains = Faster } },
            },
            Debris("Sparks", 2, 0.6f, 0.8f, 1.2f, Ember(), Flying(Start.Piece, null, default, 0, 7, 7, 9, 5),
                Flying(Start.Piece, Art("fire-ember-blue"), default, 0, 0, 0, 5, 11)),
        };

        private static Material Ember() => Living("fire-ember", Art("fire-ember"), sway: new Vector2(0.08f, 1.1f), tumble: 1.2f);

        /// <summary>Pieces drawn at each moment of one life, which they play once and are gone. The sheet reads left to right,
        /// then down, its floor 16 pixels up each drawing, and each drawing shows for its number of simulation steps. They stand
        /// upright, as the characters do, so one tall enough to lean back into a character never cuts through them.</summary>
        private static Layer Alive(string name, string sheet, Texture2D tips, int order, Vector2Int grid, Cue cue, params int[] steps)
        {
            Texture2D drawings = Art(sheet);
            float all = steps.Sum();
            return new Layer
            {
                Name = name, Order = order, Cues = new[] { cue }, Life = Vector2.one * all / 60f, Sized3D = true,
                Pivot = 0.5f - 16f * grid.y / drawings.height, Material = Living(sheet, drawings), Grid = grid,
                Third = tips, Fourth = tips, Fifth = Art($"{sheet}-blue"), Grows = true,
                Drawing = Curve(Enumerable.Range(0, steps.Length + 1).SelectMany(i => new[] { steps.Take(i).Sum() / all, (float)i / steps.Length }).ToArray()),
            };
        }

        /// <summary>The mark a cast leaves on the floor, this share of its reach long and this many units deep: it grows out from the
        /// caster's end, cools and goes. Its colours are EFFECTS.md's "Evolutions" table, each row an edge, an inside and cracks: what
        /// every mark ends in, then what looks 3 and 4 start in, then look 5.</summary>
        private static Layer Mark(string kit, float share, float deep, Cue[] cues, params int[] colours)
        {
            Material material = Living($"{kit}-floor-mark", null, reveal: 0.24f / MarkLife);
            material.EnableKeyword("_FLOOR_MARK");
            material.SetTexture("_Mark", Greys($"{kit}-floor-mark"));
            // With the floor, not the sprites: every renderer gives what is drawn there its shadows.
            material.renderQueue = (int)RenderQueue.GeometryLast;
            Color[] table = colours.Select(hex => (Color)new Color32((byte)(hex >> 16), (byte)(hex >> 8), (byte)hex, 255)).ToArray();
            Texture2D[] ramps = Enumerable.Range(0, Cooling.Length).Select(way => Ramp(material, way, table)).ToArray();
            foreach (Cue cue in cues)
            {
                cue.Looks = new[] { 0, 0, 1, 2, 3 }.Select(way => new Look { Count = cue.Count, First = ramps[way], Rest = ramps[way] }).ToArray();
                cue.Least = cue.Most = V(0f, 0.01f, 0f);
                // Unity draws a piece lying flat at 0.707 of its size, and the drawing fills 952 of its 1024 pixels.
                cue.Size = Vector2.one * deep * Mathf.Sqrt(2f);
                cue.Wide = share * Mathf.Sqrt(2f) * 1024f / 952f;
                cue.Spans = cue.Faces = cue.Covers = true;
            }

            return new Layer { Name = "Mark", Max = 2, Life = Vector2.one * MarkLife, Sized3D = true, Flat = true, Material = material, Cues = cues };
        }

        /// <summary>One way a mark cools, kept in its material: a column for each of its greys, the cracks first, and its life from the bottom up.</summary>
        private static Texture2D Ramp(Material material, int way, Color[] table)
        {
            const int Rows = 64;
            Texture2D ramp = AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GetAssetPath(material)).OfType<Texture2D>()
                .FirstOrDefault(made => made.name == $"cooling {way}");
            if (ramp == null)
            {
                ramp = new Texture2D(3, Rows, TextureFormat.RGBA32, false) { name = $"cooling {way}", wrapMode = TextureWrapMode.Clamp };
                AssetDatabase.AddObjectToAsset(ramp, material);
            }

            for (int i = 0; i < 3 * Rows; i++)
            {
                float second = MarkLife * (i / 3) / (Rows - 1);
                float heat = Cooling[way].Heat.Evaluate(second);
                Color colour = Color.Lerp(table[3 * (int)heat + 2 - i % 3], table[3 * Mathf.CeilToInt(heat) + 2 - i % 3], heat % 1f);
                colour.a = Mathf.InverseLerp(Cooling[way].Goes + 0.7f, Cooling[way].Goes, second);
                ramp.SetPixel(i % 3, i / 3, colour);
            }

            ramp.Apply();
            EditorUtility.SetDirty(ramp);
            return ramp;
        }

        /// <summary>A floor mark's drawing, its greys exact: they are data, so linear, and only they and how solid it is are kept.</summary>
        private static Texture2D Greys(string drawing)
        {
            Texture2D texture = Art(drawing);
            var importer = (TextureImporter)AssetImporter.GetAtPath(ArtPath(drawing));
            TextureImporterPlatformSettings settings = importer.GetDefaultPlatformTextureSettings();
            settings.format = TextureImporterFormat.RG16;
            importer.SetPlatformTextureSettings(settings);
            importer.swizzleG = TextureImporterSwizzle.A;
            importer.sRGBTexture = false;
            importer.SaveAndReimport();
            return texture;
        }

        private static Layer[] IceWave() => new[]
        {
            // Three stretches, the middle one turned round, each laid as the wave reaches the end of the one before: what it hits stands on frost.
            Mark("ice", 0.4f, 1.9f, new[] { new Cue { First = new Vector2(0.2f, 0f) }, new Cue { Starts = Start.Bolt, Count = 2, Alternates = true,
                First = new Vector2(0.8f, 0f), Last = new Vector2(0.5f, 0f), Due = Vector2.one * -0.057f } },
                0xE4F6FF, 0xBFE4F5, 0x8CC6E4, 0xD4F1FF, 0x8CCBEE, 0xF2FCFF, 0xFFFFFF, 0xD6F2FF, 0x7FB8E8),
            // Pale cracks lying on the floor where the wave lands, drawn out from the hit (the shader's reveal).
            new Layer
            {
                Name = "Cracks", Order = -1, Max = 16, Life = Vector2.one * 1.6f, Sized3D = true, Flat = true, Fade = new Vector2(0f, 0.45f),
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
                Cues = new[] { new Cue { Starts = Start.Bolt, Stands = true, Looks = Each(null, 4, 5, 6, 8, 10), First = new Vector2(0f, 0.45f), Last = new Vector2(1f, -0.8f),
                    Least = V(-0.05f, 0f, -0.08f), Most = V(0.05f, 0f, 0.08f), Size = new Vector2(0.9f, 2.5f), Grows = Growth.Target, Wide = 0.5f,
                    Turned = new Vector2(-6f, 6f), Gains = Taller } },
            },
            // The small ones come a beat after the spike they flank: one on the near side from look 2, one to each side from look 4.
            new Layer
            {
                Name = "SideSpikes", Max = 160, Life = Vector2.one * 0.55f, Pivot = 0.5f, Mirrored = true, Fade = new Vector2(0f, 0.85f),
                Width = Curve(0f, 0.5f, 0.08f + 0.09f, 1.15f, 0.08f + 0.155f, 1f, 0.7f, 1f, 1f, 0.6f),
                Height = Curve(0f, 0f, 0.08f, 0f, 0.08f + 0.09f, 1.15f, 0.08f + 0.155f, 1f, 0.7f, 1f, 1f, 0f),
                Material = Living("ice-side-spike", Art("ice-spike-b"), shake: new Vector3(0.03f, 24f, 0.45f)),
                Cues = new[] { -0.35f, 0.35f }.Select(side => new Cue { Starts = Start.Piece, Looks = Each(null, 0, side < 0f ? 1 : 0, side < 0f ? 1 : 0, 1, 1), Least = V(-0.15f, 0f, side), Most = V(0f, 0f, side),
                    Size = new Vector2(0.44f, 0.605f), Scaled = true, Turned = new Vector2(-10f, 10f), Gains = Taller }).ToArray(),
            },
            // The finish around the target, one piece a stage, each erupting, holding and melting like a spike: a small one alone on
            // the target, from look 3 two, one to each side, and in look 5 the biggest between them.
            new Layer
            {
                Name = "Cluster", Max = 24, Life = Vector2.one, Sized3D = true, Pivot = 0.5f, Fade = new Vector2(0f, 0.85f),
                Width = Curve(0f, 0.6f, 0.06f, 1.1f, 0.1f, 1f, 0.75f, 1f, 1f, 0.7f),
                Height = Curve(0f, 0f, 0.06f, 1.15f, 0.1f, 1f, 0.75f, 1f, 1f, 0f),
                Material = Living("ice-cluster", Art("ice-spike-cluster"), shake: new Vector3(0.05f, 18f, 0.3f)),
                Cues = new[] { Finish(0, 0f, 0.55f, 1, 1, 0, 0, 0), Finish(0, -0.35f, 0.55f, 0, 0, 1, 1, 1), Finish(1, 0.4f, 0.75f, 0, 0, 1, 1, 1),
                    Finish(2, 0f, 1f, 0, 0, 0, 0, 1) },
            },
            Debris("Chunks", 1, 0.55f, 0.8f, 2f, Living("ice-chunk", Art("ice-ice-chunk"), tumble: 1.2f), new Cue { Starts = Start.Hit, Count = 6,
                Least = V(0f, 0.2f, 0f), Most = V(0f, 0.2f, 0f), Slowest = V(-2.5f, 2.5f, -0.8f), Fastest = V(2.5f, 4.5f, 0.8f),
                Gains = More + Faster }),
            // A spike breaks into two as it melts, the finish into seven; a better weapon's hit throws two more out.
            Debris("Shards", 1, 0.45f, 0.7f, 1.6f, Living("ice-shard", Art("ice-shard-a"), tumble: 1.6f), new[] { Start.Piece, Start.Hit }.Select(
                start => new Cue { Starts = start, Count = start == Start.Hit ? 7 : 2, Share = 0.5f / 0.65f, Tall = new Vector2(0.2f, 0.6f),
                Due = start == Start.Hit ? Melted : Vector2.zero, Least = V(0f, 0f, start == Start.Hit ? -0.25f : 0f),
                Most = V(0f, 0f, start == Start.Hit ? -0.25f : 0f), Slowest = V(-1.6f, 1f, -0.5f), Fastest = V(1.6f, 3f, 0.5f),
                Size = new Vector2(0.12f, 0.2f), Scaled = true, Gains = start == Start.Hit ? More + Faster : Faster }).Append(Flying(Start.Hit, null, new Vector2(0.35f, 0.45f), 0, 2, 2, 2, 2)).ToArray()),
            // Mist: a soft puff that swells fast, then slower, drifting as it fades.
            new Layer
            {
                Name = "Frost", Order = 1, Life = new Vector2(0.9f, 1.3f), Turned = new Vector2(-0.3f, 0.3f), Fade = new Vector2(0.1f, 0.3f), Alpha = 0.8f,
                Width = Curve(0f, 0.5f, 0.25f, 1.1f, 1f, 1.5f),
                Material = Living("ice-frost", Art("ice-frost-puff"), sway: new Vector2(0.05f, 0.5f)),
                Cues = new[] { new Cue { Least = IceHand, Most = IceHand, Slowest = V(1.2f, 0.2f, 0f), Fastest = V(1.2f, 0.2f, 0f), Size = Vector2.one * 0.7f },
                    new Cue { Starts = Start.Hit, Count = 2, Least = V(-0.6f, 0.3f, -0.25f), Most = V(0.6f, 0.8f, -0.25f),
                    Slowest = V(-0.4f, 0.2f, 0f), Fastest = V(0.4f, 0.2f, 0f), Size = new Vector2(1f, 1.4f) },
                    new Cue { Starts = Start.Hit, Count = 2, Due = Melted, Least = V(-0.8f, 0.3f, -0.25f), Most = V(0.8f, 0.3f, -0.25f),
                    Slowest = V(-0.3f, 0.1f, 0f), Fastest = V(0.3f, 0.1f, 0f), Size = new Vector2(1.2f, 1.6f) } },
            },
            // Snowflakes drifting down after the burst, swaying and turning slowly. From look 3 more float out of every spike
            // and of the hit.
            new Layer
            {
                Name = "Snow", Order = 1, Max = 384, Life = new Vector2(1.2f, 1.8f), Size = new Vector2(0.12f, 0.22f), Turned = AnyWay, Spin = new Vector2(-2f, 2f),
                Fade = new Vector2(0.15f, 0.6f), Material = Living("ice-snow", Art("ice-snowflake"), sway: new Vector2(0.15f, 0.7f)),
                Cues = new[] { new Cue { Starts = Start.Hit, Count = 10, Due = Melted, Least = V(-1.2f, 0.8f, -0.65f), Most = V(1.2f, 0.4f, 0.15f),
                    Tall = Vector2.up, Slowest = V(-0.2f, -0.6f, 0f), Fastest = V(0.2f, -0.3f, 0f), Gains = More },
                    Floating(Start.Piece, 0, 0, 1, 1, 2), Floating(Start.Hit, 0, 0, 5, 14, 16) },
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

        /// <summary>One piece of Ice's finish: its stage, how far past the target it stands, its share of the target's height, and the looks it is in.</summary>
        private static Cue Finish(int stage, float along, float size, params int[] counts) => new Cue
        {
            Starts = Start.Hit, Looks = Each(null, counts), Due = Vector2.one * 0.08f * stage, Least = V(along, 0f, -0.19f - 0.03f * stage),
            Most = V(along, 0f, -0.19f - 0.03f * stage), Size = Vector2.one * size, Scaled = true, Wide = 2f, Gains = Taller,
        };

        private static Layer[] EarthWall()
        {
            // A stone erupts tall and narrow past its height in under a tenth of a second, squashes wide as it lands and
            // settles, stands, then crumbles down into the floor, spreading as it sinks. Its drawing's base is
            // `foot` pixels up, and stands a little sunk into the floor.
            Layer Stone(string name, int order, float foot, Material material, Texture2D fourth, Texture2D fifth, params Cue[] cues) => new Layer
            {
                Name = name, Cues = cues, Fourth = fourth, Fifth = fifth, Grows = true, Order = order, Max = 64, Pivot = 0.5f - foot / 512f - 0.03f, Fade = new Vector2(0f, 0.9f), Material = material,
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
            var chip = new Vector2(0.45f, 0.7f);
            Texture2D gem = Strip("earth-rocks-gem", 4, "earth-rock-a-gem", "earth-rock-b-gem", "earth-rock-a-gem");
            Texture2D gems = Strip("earth-rocks-gems", 4, "earth-rock-a-gems", "earth-rock-b-gems", "earth-rock-c-gems");
            Layer sides = Stone("SideRocks", 3, 4f, rock, gem, gems,
                Side(2, 0.0567f, 0.1233f, new Vector2(1f / 6f, 0.4833f), new Vector2(5f / 6f, -0.1833f), 0.4833f, 0.6167f, 12f),
                Side(1, 0.09f, 0f, new Vector2(0.5f, 0.15f), default, 0.55f, 0f, -12f));
            sides.Third = Strip("earth-rocks-emerald", 4, "earth-rock-a-gem", "earth-rock-a-gem", "earth-rock-a-gem");
            return new[]
            {
                Mark("earth", 1f, 0.95f, new[] { new Cue { First = new Vector2(0.5f, 0f) } },
                    0xD9A066, 0xBE7F4A, 0x9A623A, 0xD9A066, 0xB87A46, 0x3FD37A, 0xE0AC72, 0xB87A46, 0x7DF0A8),
                Burst(4, Living("earth-chips", Art("earth-spark"), rate: Vector2.one * 12f, flip: true), 0.9f, 0.3f),
                Stone("Spire", 0, 39f, Living("earth-spire", Art("earth-pillar-a"), flip: true, shake: new Vector3(0.035f, 18f, 0.3f)),
                    Art("earth-pillar-a-gem"), Art("earth-pillar-a-gems"),
                    Stones(1, 0.1f, 0f, new Vector2(1f, -0.1f), default, V(0f, 0f, -0.18f), V(0f, 0f, -0.18f), 2.1f, 0f, 1.12f)),
                Stone("Crest", 1, 70f, Living("earth-crest", Art("earth-pillar-b"), flip: true, shake: new Vector3(0.035f, 18f, 0.3f)),
                    Art("earth-pillar-b-gem"), Art("earth-pillar-b-gems"),
                    Stones(1, 0.085f, 0f, new Vector2(1f, -0.35f), default, V(0f, 0f, -0.3f), V(0f, 0f, -0.3f), 1.9f, 0f, 1.12f)),
                Stone("Rocks", 2, 4f, rock, gem, gems, Stones(4, 0f, 0.08f, new Vector2(0f, 0.65f), new Vector2(1f, -0.55f),
                    V(-0.08f, 0f, -0.4f), V(0.08f, 0f, -0.2f), 0.9f, 1.3f, 1f)),
                sides,
                // Kicked up as a stone erupts, and broken off as it crumbles; a better weapon's fly out too, gems among them.
                Debris("Pebbles", 3, 0.55f, 0.8f, 1.2f, Living("earth-pebble", Art("earth-pebble"), tumble: 1.5f),
                    new Cue { Starts = Start.Piece, Count = 2, Least = V(-0.2f, 0.15f, -0.05f), Most = V(0.2f, 0.15f, -0.05f),
                    Slowest = V(-0.6f, 2.4f, -0.4f), Fastest = V(1.2f, 3.8f, 0.4f), Gains = Faster },
                    new Cue { Starts = Start.Piece, Count = 3, Share = 0.6f, Least = V(-0.3f, 0f, -0.05f), Most = V(0.3f, 0f, -0.05f),
                    Tall = new Vector2(0.2f, 0.5f), Slowest = V(-1f, 1.2f, -0.3f), Fastest = V(1f, 2.4f, 0.3f), Gains = Faster },
                    Flying(Start.Piece, null, chip, 0, 2, 2, 2, 1), Flying(Start.Piece, Art("earth-pebble-emerald"), chip, 0, 0, 0, 1, 1),
                    Flying(Start.Piece, Art("earth-pebble-ruby"), chip, 0, 0, 0, 1, 1), Flying(Start.Piece, Art("earth-pebble-diamond"), chip, 0, 0, 0, 0, 1)),
                // Pale dust: a puff that swells fast, then slower, drifting up as it fades.
                new Layer
                {
                    Name = "Dust", Order = 3, Max = 128, Turned = new Vector2(-0.3f, 0.3f), Fade = new Vector2(0.1f, 0.3f), Alpha = 0.7f,
                    Width = Curve(0f, 0.5f, 0.25f, 1.05f, 1f, 1.3f),
                    Material = Living("earth-dust", Art("earth-dust-puff"), sway: new Vector2(0.05f, 0.5f)),
                    Cues = new[] { new Cue { Starts = Start.Piece, Least = V(-0.15f, 0.2f, -0.1f), Most = V(0.15f, 0.2f, -0.1f), Slowest = V(-0.3f, 0.15f, 0f),
                        Fastest = V(0.3f, 0.35f, 0f), Size = Vector2.one * 0.4f, Scaled = true, Life = new Vector2(0.5f, 0.7f) },
                        new Cue { Starts = Start.Piece, Share = 0.6f, Least = V(-0.3f, 0.25f, -0.1f), Most = V(0.3f, 0.4f, -0.1f), Slowest = V(-0.3f, 0.15f, 0f),
                        Fastest = V(0.3f, 0.35f, 0f), Size = new Vector2(0.45f, 0.6f), Scaled = true, Life = new Vector2(0.7f, 1f) } },
                },
            };
        }

        private static Layer[] AirGust()
        {
            // The leaves flutter: they turn slower than other debris, and the air holds them back. From look 2 three go up with
            // the lift, and from look 4 four more are kicked up under the gust.
            Layer leaves = Debris("Leaves", 3, 1f, 1.4f, 0.25f, Living("air-leaf", Art("air-leaf"), tumble: 1.2f),
                new Cue { Looks = Each(null, 0, 0, 0, 4, 4), Due = new Vector2(0.06f, 0.15f), First = new Vector2(0f, 0.96f), Last = new Vector2(0.6f, 0.03f),
                    Least = V(-0.2f, 0.05f, -0.5f), Most = V(0.2f, 0.05f, -0.1f), Slowest = V(1.5f, 2.4f, -0.3f), Fastest = V(3f, 3.4f, 0.3f),
                    Gains = More + Faster },
                new Cue { Looks = Each(null, 0, 3, 3, 3, 3), Due = Vector2.one * 0.12f, First = Vector2.right, Last = Vector2.right, Least = V(-0.6f, 0.1f, -0.5f),
                    Most = V(-0.1f, 0.1f, -0.1f), Slowest = V(-0.5f, 3.5f, -0.3f), Fastest = V(1f, 4.8f, 0.3f), Gains = More + Faster });
            leaves.Size = new Vector2(0.2f, 0.32f);
            leaves.Spin = new Vector2(-3f, 3f);
            leaves.Drag = 2f;
            // A swoosh launched at its distance over `carry` comes to rest there, slowed over its life.
            AnimationCurve slows = Curve(0f, 1f, 0.35f, 0.9f, 0.6f, 0.25f, 1f, 0.1f);
            float carry = 0.45f * Enumerable.Range(0, 64).Average(i => slows.Evaluate((i + 0.5f) / 64f));
            return new[]
            {
                Mark("air", 1f, 1.4f, new[] { new Cue { First = new Vector2(0.5f, 0f) } },
                    0xF2C08C, 0xE4A468, 0xF7DDBB, 0xF5CFA2, 0xDDA26E, 0xE6FBFF, 0xFFE08A, 0xD99E6C, 0xFFC928),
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
                        Grows = Growth.Row, Wide = 1f, Faces = true, Spin = -45f, Gains = More },
                        // Wisps, small and turned every way, from look 2.
                        new Cue { Looks = Each(null, 0, 7, 7, 7, 7), Due = new Vector2(0.03f, 0.15f), First = new Vector2(0f, 0.4f), Last = new Vector2(1f, -0.3f),
                        Least = V(-0.2f, 0.4f, -0.45f), Most = V(0.2f, 1.2f, -0.3f), Slowest = V(-4f, 1f, 0f), Fastest = V(4f, 5f, 0f),
                        Size = new Vector2(0.35f, 0.55f), Wide = 1f, Faces = true, Turned = new Vector2(0f, 360f) } },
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
            Name = name, Order = order, Max = 384, Life = new Vector2(shortest, longest), Size = new Vector2(0.16f, 0.28f), Turned = AnyWay,
            Spin = new Vector2(-8f, 8f), Gravity = gravity, Fade = new Vector2(0f, 0.7f), Material = material, Cues = cues,
        };

        /// <summary>This many pieces in each look, all in one drawing.</summary>
        private static Look[] Each(Texture2D drawing, params int[] counts) =>
            counts.Select(count => new Look { Count = count, First = drawing, Rest = drawing }).ToArray();

        /// <summary>Pieces that fly out every way as what starts them erupts, for a system whose pieces fall.</summary>
        private static Cue Flying(Start starts, Texture2D drawing, Vector2 size, params int[] counts) => new Cue
        {
            Starts = starts, Looks = Each(drawing, counts), Least = V(-0.2f, 0.2f, -0.1f), Most = V(0.2f, 0.5f, -0.1f),
            Slowest = V(-4.5f, 3f, -1f), Fastest = V(4.5f, 7f, 1f), Size = size, Gains = Faster,
        };

        /// <summary>Pieces that float out every way, for a system whose pieces weigh nothing.</summary>
        private static Cue Floating(Start starts, params int[] counts) => new Cue
        {
            Starts = starts, Looks = Each(null, counts), Least = V(-0.2f, 0.4f, -0.3f), Most = V(0.2f, 1f, -0.1f),
            Slowest = V(-1.8f, 0.2f, -0.3f), Fastest = V(1.8f, 2f, 0.3f), Size = new Vector2(0.22f, 0.36f), Life = new Vector2(0.7f, 1.1f),
        };

        /// <summary>Saves an element's effect: a system a layer, and the cues that throw from them, in the layers' order.
        /// A cue that gives its pieces no life has its layer's, and one that gives no looks of its own its layer's drawings.</summary>
        private static void Save(string prefab, string element, Layer[] layers) =>
            TavernEffectsBuilder.SavePrefab($"Assets/_BattleBomb/Prefabs/Effects/{prefab}.prefab", root =>
            {
                var fx = new SerializedObject(root.AddComponent<SignatureFx>());
                fx.FindProperty("_element").objectReferenceValue =
                    AssetDatabase.LoadAssetAtPath<ElementDefinition>($"Assets/_BattleBomb/Data/Elements/{element}.asset");
                SerializedProperty ranks = fx.FindProperty("_looks");
                ranks.arraySize = Looks.Length;
                for (int i = 0; i < Looks.Length; i++)
                {
                    ranks.GetArrayElementAtIndex(i).intValue = (int)Looks[i];
                }

                foreach (Layer layer in layers)
                {
                    ParticleSystem system = Make(root.transform, layer);
                    foreach (Cue cue in layer.Cues)
                    {
                        cue.Systems.Add(system);
                        cue.Life = cue.Life == Vector2.zero ? layer.Life : cue.Life;
                        if (cue.Looks.Length == 0 && layer.Fifth != null)
                        {
                            cue.Looks = new[] { null, null, cue == layer.Cues[0] ? layer.Third : null, layer.Fourth, layer.Fifth }.Select((drawing, i) =>
                                new Look { Count = cue.Count, First = drawing, Rest = i == 2 ? null : drawing, Smaller = layer.Grows ? 1f - Grown[i] : 0f }).ToArray();
                        }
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
            $"Assets/_BattleBomb/Art/effects/{Regex.Match(drawing, "^[a-z]+").Value}/AI/{drawing}__ai_v1.png";

        private static Texture2D Art(string drawing) => Texture(ArtPath(drawing));

        private static Texture2D Texture(string path) => RoomKitBuilder.ImportTexture(path, TextureWrapMode.Clamp);

        /// <summary>A living-sprite material showing one drawing, or frames side by side, made or refreshed at its path.</summary>
        private static Material Living(string name, Texture2D texture, float frames = 1f, Vector2 rate = default,
            bool flip = false, Vector2 sway = default, Vector2 jitter = default, Vector3 shake = default,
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
                    ParticleSystemVertexStream.InvStartLifetime,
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

            if (layer.Drawing != null)
            {
                ParticleSystem.TextureSheetAnimationModule sheet = system.textureSheetAnimation;
                sheet.enabled = true;
                sheet.numTilesX = layer.Grid.x;
                sheet.numTilesY = layer.Grid.y;
                sheet.frameOverTime = new ParticleSystem.MinMaxCurve(1f, layer.Drawing);
                renderer.alignment = ParticleSystemRenderSpace.World;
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
