using System.Collections.Generic;
using System.IO;
using BattleBomb.Gameplay.Data;
using BattleBomb.Presentation.Effects;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace BattleBomb.Editor.Art
{
    /// <summary>
    /// Builds the signature casts' effects, one prefab an element, each from a list of layers: a layer is one drawing
    /// and how its pieces live, grow, turn, fall and fade. Almost all are drawn with the living-sprite shader, which
    /// keeps them moving on the GPU alone: a flame cycles its three drawings and sways, a spike or a rock shakes as it
    /// lands, a crack spreads from its middle, a shard or a pebble tumbles, snow and dust drift. Every system only ever
    /// emits when told, in world space, so one instance of each under the Gameplay scene's cast tells draws every caster's.
    /// </summary>
    public static class CastFxBuilder
    {
        private const string MaterialFolder = "Assets/_BattleBomb/Data/Materials/Effects/Cast";
        private const string LivingShader = "BattleBomb/LivingSprite";

        private static readonly Vector2 AnyWay = new Vector2(0f, Mathf.PI * 2f);

        /// <summary>One layer of a cast. Each pair is the least and the most a piece may have; a value left out keeps
        /// the one here.</summary>
        private sealed class Layer
        {
            /// <summary>The effect's field that plays it, without the underscore and with a capital.</summary>
            public string Name;
            public Material Material;
            public int Order;
            public int Max = 96;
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
            Save<LineEruptionFx>("FireLine", "Fire", FireLine());
            Save<SpikeWaveFx>("IceWave", "Ice", IceWave());
            Save<RockWallFx>("EarthWall", "Earth", EarthWall());
            Save<AirGustFx>("AirGust", "Air", AirGust());
            AssetDatabase.SaveAssets();
        }

        private static Layer[] FireLine() => new[]
        {
            // The wide low flame each tongue stands in: it rises flat out of the floor, burns, and sinks back.
            new Layer
            {
                Name = "Beds", Life = new Vector2(0.6f, 0.8f), Size = new Vector2(1.05f, 1.25f), Pivot = 0.28f, Fade = new Vector2(0.04f, 0.65f),
                Width = Curve(0f, 0.6f, 0.15f, 1.15f, 1f, 1f), Height = Curve(0f, 0f, 0.15f, 0.95f, 0.6f, 0.8f, 1f, 0.2f),
                Material = Living("fire-bed", Art("fire-flame-tongue-c"), rate: new Vector2(8f, 12f), flip: true,
                    sway: new Vector4(0.04f, 0.8f, 1.2f, 1f), jitter: new Vector2(0.06f, 2f)),
            },
            // The tall flame: it rises out of nothing, burns rooted where it stands, then dies down short.
            new Layer
            {
                Name = "Tongues", Order = 1, Life = new Vector2(0.6f, 0.8f), Size = new Vector2(1f, 1.25f), Turned = new Vector2(-0.05f, 0.05f),
                Pivot = 0.41f, Fade = new Vector2(0.05f, 0.7f),
                Width = Curve(0f, 0.5f, 0.15f, 1.05f, 0.3f, 1f, 0.75f, 0.95f, 1f, 0.5f),
                Height = Curve(0f, 0f, 0.18f, 1.1f, 0.3f, 1f, 0.7f, 0.95f, 1f, 0.15f),
                Material = Living("fire-tongue", Strip("fire-tongues", 46, "fire-flame-tongue-a", "fire-flame-tongue-b", "fire-flame-tongue-c"),
                    frames: 3f, rate: new Vector2(12.5f, 20f), flip: true, sway: new Vector4(0.07f, 1.2f, 2.2f, 1f), jitter: new Vector2(0.08f, 2.5f)),
            },
            // Sparks rising off the flames the whole time they burn, shrinking as they fade.
            new Layer
            {
                Name = "Embers", Order = 2, Max = 192, Life = new Vector2(0.6f, 1f), Size = new Vector2(0.08f, 0.15f), Turned = AnyWay,
                Spin = new Vector2(-3f, 3f), Gravity = -0.08f, Width = AnimationCurve.Linear(0f, 1f, 1f, 0.4f), Fade = new Vector2(0.05f, 0.55f),
                Material = Living("fire-ember", Art("fire-ember"), sway: new Vector4(0.08f, 0f, 1.1f, 0f), tumble: 1.2f),
            },
            Burst(3, Living("fire-burst", Art("fire-flame-burst"), rate: Vector2.one * 14f, flip: true, jitter: new Vector2(0.1f, 4f))),
        };

        private static Layer[] IceWave() => new[]
        {
            // Pale cracks lying on the floor where the wave lands, drawn out from the hit (the shader's reveal).
            new Layer
            {
                Name = "Cracks", Order = -1, Max = 8, Life = Vector2.one * 1.6f, Sized3D = true, Flat = true, Fade = new Vector2(0f, 0.45f),
                Material = Living("ice-crack", Art("ice-floor-crack"), reveal: 0.25f),
            },
            // A spike erupts past its height and settles in a tenth of a second, then melts down from the top.
            new Layer
            {
                Name = "Spikes", Max = 160, Life = Vector2.one * 0.65f, Sized3D = true, Pivot = 0.5f, Fade = new Vector2(0f, 0.85f),
                Width = Curve(0f, 0.5f, 0.09f, 1.15f, 0.155f, 1f, 0.7f, 1f, 1f, 0.6f),
                Height = Curve(0f, 0f, 0f, 0f, 0.09f, 1.15f, 0.155f, 1f, 0.7f, 1f, 1f, 0f),
                Material = Living("ice-spike", Art("ice-spike-a"), shake: new Vector3(0.035f, 22f, 0.35f)),
            },
            // The small ones come a beat after the spike they flank.
            new Layer
            {
                Name = "SideSpikes", Max = 160, Life = Vector2.one * 0.55f, Pivot = 0.5f, Mirrored = true, Fade = new Vector2(0f, 0.85f),
                Width = Curve(0f, 0.5f, 0.08f + 0.09f, 1.15f, 0.08f + 0.155f, 1f, 0.7f, 1f, 1f, 0.6f),
                Height = Curve(0f, 0f, 0.08f, 0f, 0.08f + 0.09f, 1.15f, 0.08f + 0.155f, 1f, 0.7f, 1f, 1f, 0f),
                Material = Living("ice-side-spike", Art("ice-spike-b"), shake: new Vector3(0.03f, 24f, 0.45f)),
            },
            // The big finish around the target, one piece a stage, each erupting, holding and melting like a spike.
            new Layer
            {
                Name = "Cluster", Max = 8, Life = Vector2.one, Sized3D = true, Pivot = 0.5f, Fade = new Vector2(0f, 0.85f),
                Width = Curve(0f, 0.6f, 0.06f, 1.1f, 0.1f, 1f, 0.75f, 1f, 1f, 0.7f),
                Height = Curve(0f, 0f, 0.06f, 1.15f, 0.1f, 1f, 0.75f, 1f, 1f, 0f),
                Material = Living("ice-cluster", Art("ice-spike-cluster"), shake: new Vector3(0.05f, 18f, 0.3f)),
            },
            Debris("Chunks", 1, 0.55f, 0.8f, 2f, Living("ice-chunk", Art("ice-ice-chunk"), tumble: 1.2f)),
            Debris("Shards", 1, 0.45f, 0.7f, 1.6f, Living("ice-shard", Art("ice-shard-a"), tumble: 1.6f)),
            // Mist: a soft puff that swells fast, then slower, drifting as it fades.
            new Layer
            {
                Name = "Frost", Order = 1, Life = new Vector2(0.9f, 1.3f), Turned = new Vector2(-0.3f, 0.3f), Fade = new Vector2(0.1f, 0.3f), Alpha = 0.8f,
                Width = Curve(0f, 0.5f, 0.25f, 1.1f, 1f, 1.5f),
                Material = Living("ice-frost", Art("ice-frost-puff"), sway: new Vector4(0.05f, 0f, 0.5f, 0f)),
            },
            // Snowflakes drifting down after the burst, swaying and turning slowly.
            new Layer
            {
                Name = "Snow", Order = 1, Life = new Vector2(1.2f, 1.8f), Size = new Vector2(0.12f, 0.22f), Turned = AnyWay, Spin = new Vector2(-2f, 2f),
                Fade = new Vector2(0.15f, 0.6f), Material = Living("ice-snow", Art("ice-snowflake"), sway: new Vector4(0.15f, 0f, 0.7f, 0f)),
            },
            // Tiny twinkles: each swells in and shrinks away.
            new Layer
            {
                Name = "Sparkles", Order = 2, Life = Vector2.one * 0.6f, Turned = AnyWay, Width = Curve(0f, 0.3f, 0.3f, 1.2f, 1f, 0f),
                Material = TavernEffectsBuilder.TransparentMaterial($"{MaterialFolder}/ice-sparkle.mat", Art("ice-spark")),
            },
        };

        private static Layer[] EarthWall()
        {
            // A stone erupts tall and narrow past its height in under a tenth of a second, squashes wide as it lands and
            // settles, stands, then crumbles down into the floor, spreading as it sinks. Its drawing's base is
            // `foot` pixels up, and stands a little sunk into the floor.
            Layer Stone(string name, int order, float foot, Material material) => new Layer
            {
                Name = name, Order = order, Max = 64, Pivot = 0.5f - foot / 512f - 0.03f, Fade = new Vector2(0f, 0.9f), Material = material,
                Width = Curve(0f, 0.7f, 0.1f, 0.9f, 0.16f, 1.06f, 0.22f, 1f, 0.6f, 1f, 1f, 1.15f),
                Height = Curve(0f, 0f, 0.1f, 1.15f, 0.16f, 0.94f, 0.22f, 1f, 0.6f, 1f, 1f, 0f),
            };
            Material rock = Living("earth-rock", Strip("earth-rocks", 4, "earth-rock-a", "earth-rock-b", "earth-rock-c"),
                frames: 3f, flip: true, shake: new Vector3(0.025f, 20f, 0.35f));
            return new[]
            {
                Burst(4, Living("earth-chips", Art("earth-spark"), rate: Vector2.one * 12f, flip: true), 0.9f, 0.3f),
                Stone("Spire", 0, 39f, Living("earth-spire", Art("earth-pillar-a"), flip: true, shake: new Vector3(0.035f, 18f, 0.3f))),
                Stone("Crest", 1, 70f, Living("earth-crest", Art("earth-pillar-b"), flip: true, shake: new Vector3(0.035f, 18f, 0.3f))),
                Stone("Rocks", 2, 4f, rock),
                Stone("SideRocks", 3, 4f, rock),
                Debris("Pebbles", 3, 0.55f, 0.8f, 1.2f, Living("earth-pebble", Art("earth-pebble"), tumble: 1.5f)),
                // Pale dust: a puff that swells fast, then slower, drifting up as it fades.
                new Layer
                {
                    Name = "Dust", Order = 3, Max = 128, Turned = new Vector2(-0.3f, 0.3f), Fade = new Vector2(0.1f, 0.3f), Alpha = 0.7f,
                    Width = Curve(0f, 0.5f, 0.25f, 1.05f, 1f, 1.3f),
                    Material = Living("earth-dust", Art("earth-dust-puff"), sway: new Vector4(0.05f, 0f, 0.5f, 0f)),
                },
            };
        }

        private static Layer[] AirGust()
        {
            // The leaves flutter: they turn slower than other debris, and the air holds them back.
            Layer leaves = Debris("Leaves", 3, 1f, 1.4f, 0.25f, Living("air-leaf", Art("air-leaf"), tumble: 1.2f));
            leaves.Size = new Vector2(0.2f, 0.32f);
            leaves.Spin = new Vector2(-3f, 3f);
            leaves.Drag = 2f;
            return new[]
            {
                Burst(3, Living("air-spark", Art("air-spark"))),
                // A swoosh sets off fast and grows, slows as it reaches its rest, then stretches long and thin as it fades.
                new Layer
                {
                    Name = "Swooshes", Order = 2, Max = 64, Life = Vector2.one * 0.45f, Sized3D = true, Gravity = -0.35f,
                    Speed = Curve(0f, 1f, 0.35f, 0.9f, 0.6f, 0.25f, 1f, 0.1f), Fade = new Vector2(0.04f, 0.6f),
                    Width = Curve(0f, 0.55f, 0.25f, 1f, 0.7f, 1.1f, 1f, 1.5f), Height = Curve(0f, 0.6f, 0.25f, 1f, 0.7f, 0.9f, 1f, 0.35f),
                    Material = Living("air-swoosh", Strip("air-swooshes", 76, "air-swoosh-a", "air-swoosh-c"), frames: 2f, jitter: new Vector2(0.05f, 5f)),
                },
                // Each line streaks past, stretching out and thinning as it fades.
                new Layer
                {
                    Name = "Lines", Order = 4, Max = 32, Life = Vector2.one * 0.2f, Sized3D = true, Fade = new Vector2(0.05f, 0.4f),
                    Width = Curve(0f, 0.5f, 0.4f, 1.1f, 1f, 1.4f), Height = AnimationCurve.Linear(0f, 1f, 1f, 0.4f),
                    Material = Living("air-line", Art("air-speed-line")),
                },
                // The lift at the reach: two pieces that rise faster as they go, opening out as they fade.
                new Layer
                {
                    Name = "Spiral", Order = 1, Max = 8, Life = Vector2.one * 0.6f, Sized3D = true, Gravity = -0.3f, Fade = new Vector2(0.03f, 0.5f),
                    Width = Curve(0f, 0.5f, 0.2f, 1.05f, 1f, 1.35f), Height = Curve(0f, 0.5f, 0.2f, 1.05f, 1f, 1.35f),
                    Material = Living("air-spiral", Art("air-spiral")),
                },
                new Layer
                {
                    Name = "Crescent", Order = 1, Max = 8, Life = Vector2.one * 0.42f, Sized3D = true, Gravity = -0.3f, Fade = new Vector2(0.03f, 0.5f),
                    Width = Curve(0f, 0.7f, 0.2f, 1f, 1f, 0.75f), Height = Curve(0f, 0.4f, 0.2f, 1.1f, 1f, 1.5f),
                    Material = Living("air-crescent", Art("air-swoosh-b")),
                },
                leaves,
            };
        }

        /// <summary>What the cast leaves the hand in: it bursts open, holds a beat and fades.</summary>
        private static Layer Burst(int order, Material material, float size = 1f, float gravity = 0f) => new Layer
        {
            Name = "Burst", Order = order, Max = 8, Life = Vector2.one * 0.32f, Size = new Vector2(size, size), Gravity = gravity,
            Width = Curve(0f, 0.3f, 0.25f, 1.1f, 0.5f, 1f, 1f, 0.85f), Fade = new Vector2(0.02f, 0.45f), Material = material,
        };

        /// <summary>Bits thrown up and out, spinning and tumbling, falling and fading.</summary>
        private static Layer Debris(string name, int order, float shortest, float longest, float gravity, Material material) => new Layer
        {
            Name = name, Order = order, Max = 128, Life = new Vector2(shortest, longest), Size = new Vector2(0.16f, 0.28f), Turned = AnyWay,
            Spin = new Vector2(-8f, 8f), Gravity = gravity, Fade = new Vector2(0f, 0.7f), Material = material,
        };

        /// <summary>Saves an element's effect: its component, and a system a layer, each set in the field named for it.</summary>
        private static void Save<T>(string prefab, string element, Layer[] layers) where T : MonoBehaviour =>
            TavernEffectsBuilder.SavePrefab($"Assets/_BattleBomb/Prefabs/Effects/{prefab}.prefab", root =>
            {
                var fx = new SerializedObject(root.AddComponent<T>());
                fx.FindProperty("_element").objectReferenceValue =
                    AssetDatabase.LoadAssetAtPath<ElementDefinition>($"Assets/_BattleBomb/Data/Elements/{element}.asset");
                foreach (Layer layer in layers)
                {
                    fx.FindProperty($"_{char.ToLowerInvariant(layer.Name[0])}{layer.Name.Substring(1)}").objectReferenceValue =
                        Make(root.transform, layer);
                }

                fx.ApplyModifiedPropertiesWithoutUndo();
            });

        private static string ArtPath(string drawing) =>
            $"Assets/_BattleBomb/Art/effects/{drawing.Substring(0, drawing.IndexOf('-'))}/AI/{drawing}__ai_v1.png";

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
