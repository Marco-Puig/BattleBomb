using System.Collections.Generic;
using System.IO;
using BattleBomb.Gameplay.Data;
using BattleBomb.Presentation.Effects;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace BattleBomb.Editor.Art
{
    /// <summary>
    /// Builds the signature casts' effects: Fire's line, a burst at the hand, flame beds and tongues that
    /// rise along it and burn, and embers that rise from them; Ice's wave, spikes, side spikes, the cluster,
    /// pale cracks, chunks, shards, frost, snow and sparkles; Earth's wall, chips at the hand, rocks, the crest
    /// and spire, side rocks, pebbles and dust; and Air's gust, sparks at the hand, swooshes, speed lines,
    /// the spiral and crescent of its lift, and leaves. Almost all are drawn with the living-sprite shader, which keeps them moving on
    /// the GPU alone: a flame cycles its three drawings and sways, a spike or a rock shakes as it lands, a
    /// crack spreads from its middle, a shard or a pebble tumbles, snow and dust drift. Every system only ever emits when told,
    /// in world space, so one instance of each under the Gameplay scene's cast tells draws every caster's.
    /// </summary>
    public static class CastFxBuilder
    {
        public const string FireLinePath = "Assets/_BattleBomb/Prefabs/Effects/FireLine.prefab";
        private const string MaterialFolder = "Assets/_BattleBomb/Data/Materials/Effects/Cast";
        private const string Fire = "Assets/_BattleBomb/Art/effects/fire/AI/";
        private const string FireElement = "Assets/_BattleBomb/Data/Elements/Fire.asset";
        public const string IceWavePath = "Assets/_BattleBomb/Prefabs/Effects/IceWave.prefab";
        private const string Ice = "Assets/_BattleBomb/Art/effects/ice/AI/";
        private const string IceElement = "Assets/_BattleBomb/Data/Elements/Ice.asset";
        private const string LivingShader = "BattleBomb/LivingSprite";
        private const string TongueStripPath = MaterialFolder + "/fire-tongues__strip.png";
        public const string EarthWallPath = "Assets/_BattleBomb/Prefabs/Effects/EarthWall.prefab";
        private const string Earth = "Assets/_BattleBomb/Art/effects/earth/AI/";
        private const string EarthElement = "Assets/_BattleBomb/Data/Elements/Earth.asset";
        private const string RockStripPath = MaterialFolder + "/earth-rocks__strip.png";
        public const string AirGustPath = "Assets/_BattleBomb/Prefabs/Effects/AirGust.prefab";
        private const string Air = "Assets/_BattleBomb/Art/effects/air/AI/";
        private const string AirElement = "Assets/_BattleBomb/Data/Elements/Air.asset";
        private const string SwooshStripPath = MaterialFolder + "/air-swooshes__strip.png";

        [MenuItem("BattleBomb/Art/Rebuild cast effects")]
        private static void Rebuild() =>
            Debug.Log(BuildFireLine() + "; " + BuildIceWave() + "; " + BuildEarthWall() + "; " + BuildAirGust());

        public static string BuildFireLine() => Save<LineEruptionFx>("Fire's line", FireLinePath, FireElement, (root, fx) =>
        {
            fx.FindProperty("_beds").objectReferenceValue = Beds(root, Living("fire-bed",
                Art(Fire + "fire-flame-tongue-c__ai_v1.png"), rate: new Vector2(8f, 12f), flip: true,
                sway: new Vector4(0.04f, 0.8f, 1.2f, 1f), jitter: new Vector2(0.06f, 2f)));
            fx.FindProperty("_tongues").objectReferenceValue = Tongues(root, Living("fire-tongue", TongueStrip(), frames: 3f,
                rate: new Vector2(12.5f, 20f), flip: true, sway: new Vector4(0.07f, 1.2f, 2.2f, 1f), jitter: new Vector2(0.08f, 2.5f)));
            fx.FindProperty("_embers").objectReferenceValue = Embers(root, Living("fire-ember", Art(Fire + "fire-ember__ai_v1.png"),
                sway: new Vector4(0.08f, 0f, 1.1f, 0f), tumble: 1.2f));
            fx.FindProperty("_burst").objectReferenceValue = Burst(root, Living("fire-burst",
                Art(Fire + "fire-flame-burst__ai_v1.png"), rate: new Vector2(14f, 14f), flip: true, jitter: new Vector2(0.1f, 4f)));
        });

        public static string BuildIceWave() => Save<SpikeWaveFx>("Ice's wave", IceWavePath, IceElement, (root, fx) =>
        {
            fx.FindProperty("_cracks").objectReferenceValue = Cracks(root,
                Living("ice-crack", Art(Ice + "ice-floor-crack__ai_v1.png"), reveal: 0.25f));
            fx.FindProperty("_spikes").objectReferenceValue = Spikes(root, "Spikes",
                Living("ice-spike", Art(Ice + "ice-spike-a__ai_v1.png"), shake: new Vector3(0.035f, 22f, 0.35f)), 0.65f, true);
            fx.FindProperty("_sideSpikes").objectReferenceValue = Spikes(root, "SideSpikes",
                Living("ice-side-spike", Art(Ice + "ice-spike-b__ai_v1.png"), shake: new Vector3(0.03f, 24f, 0.45f)), 0.55f, false);
            fx.FindProperty("_cluster").objectReferenceValue = Cluster(root,
                Living("ice-cluster", Art(Ice + "ice-spike-cluster__ai_v1.png"), shake: new Vector3(0.05f, 18f, 0.3f)));
            fx.FindProperty("_chunks").objectReferenceValue = Debris(root, "Chunks",
                Living("ice-chunk", Art(Ice + "ice-ice-chunk__ai_v1.png"), tumble: 1.2f), new Vector2(0.55f, 0.8f), 2f);
            fx.FindProperty("_shards").objectReferenceValue = Debris(root, "Shards",
                Living("ice-shard", Art(Ice + "ice-shard-a__ai_v1.png"), tumble: 1.6f), new Vector2(0.45f, 0.7f), 1.6f);
            fx.FindProperty("_frost").objectReferenceValue = Frost(root,
                Living("ice-frost", Art(Ice + "ice-frost-puff__ai_v1.png"), sway: new Vector4(0.05f, 0f, 0.5f, 0f)));
            fx.FindProperty("_snow").objectReferenceValue = Snow(root,
                Living("ice-snow", Art(Ice + "ice-snowflake__ai_v1.png"), sway: new Vector4(0.15f, 0f, 0.7f, 0f)));
            fx.FindProperty("_sparkles").objectReferenceValue = Sparkles(root, Drawing("ice-sparkle", Ice + "ice-spark__ai_v1.png"));
        });

        public static string BuildEarthWall() => Save<RockWallFx>("Earth's wall", EarthWallPath, EarthElement, (root, fx) =>
        {
            Material rock = Living("earth-rock", Strip(RockStripPath, new[]
                {
                    Earth + "earth-rock-a__ai_v1.png", Earth + "earth-rock-b__ai_v1.png", Earth + "earth-rock-c__ai_v1.png",
                }, 4), frames: 3f, flip: true, shake: new Vector3(0.025f, 20f, 0.35f));
            Material crest = Living("earth-crest", Art(Earth + "earth-pillar-b__ai_v1.png"), flip: true, shake: new Vector3(0.035f, 18f, 0.3f));
            Material spire = Living("earth-spire", Art(Earth + "earth-pillar-a__ai_v1.png"), flip: true, shake: new Vector3(0.035f, 18f, 0.3f));
            Material chips = Living("earth-chips", Art(Earth + "earth-spark__ai_v1.png"), rate: new Vector2(12f, 12f), flip: true);
            Material pebble = Living("earth-pebble", Art(Earth + "earth-pebble__ai_v1.png"), tumble: 1.5f);
            Material dust = Living("earth-dust", Art(Earth + "earth-dust-puff__ai_v1.png"), sway: new Vector4(0.05f, 0f, 0.5f, 0f));
            fx.FindProperty("_burst").objectReferenceValue = Chips(root, chips);
            fx.FindProperty("_spire").objectReferenceValue = Stone(root, "Spire", spire, 0, 0.5f - 39f / 512f);
            fx.FindProperty("_crest").objectReferenceValue = Stone(root, "Crest", crest, 1, 0.5f - 70f / 512f);
            fx.FindProperty("_rocks").objectReferenceValue = Stone(root, "Rocks", rock, 2, 0.5f - 4f / 512f);
            fx.FindProperty("_sideRocks").objectReferenceValue = Stone(root, "SideRocks", rock, 3, 0.5f - 4f / 512f);
            ParticleSystem pebbles = Debris(root, "Pebbles", pebble, new Vector2(0.55f, 0.8f), 1.2f);
            pebbles.GetComponent<ParticleSystemRenderer>().sortingOrder = 3;
            fx.FindProperty("_pebbles").objectReferenceValue = pebbles;
            fx.FindProperty("_dust").objectReferenceValue = Dust(root, dust);
        });

        public static string BuildAirGust() => Save<AirGustFx>("Air's gust", AirGustPath, AirElement, (root, fx) =>
        {
            Material swoosh = Living("air-swoosh", Strip(SwooshStripPath, new[]
                {
                    Air + "air-swoosh-a__ai_v1.png", Air + "air-swoosh-c__ai_v1.png",
                }, 76), frames: 2f, jitter: new Vector2(0.05f, 5f));
            fx.FindProperty("_burst").objectReferenceValue = Burst(root, Living("air-spark", Art(Air + "air-spark__ai_v1.png")));
            fx.FindProperty("_swooshes").objectReferenceValue = Swooshes(root, swoosh);
            fx.FindProperty("_lines").objectReferenceValue = Lines(root, Living("air-line", Art(Air + "air-speed-line__ai_v1.png")));
            fx.FindProperty("_spiral").objectReferenceValue = Rising(root, "Spiral", Living("air-spiral", Art(Air + "air-spiral__ai_v1.png")),
                0.6f, new AnimationCurve(new Keyframe(0f, 0.5f), new Keyframe(0.2f, 1.05f), new Keyframe(1f, 1.35f)),
                new AnimationCurve(new Keyframe(0f, 0.5f), new Keyframe(0.2f, 1.05f), new Keyframe(1f, 1.35f)));
            fx.FindProperty("_crescent").objectReferenceValue = Rising(root, "Crescent",
                Living("air-crescent", Art(Air + "air-swoosh-b__ai_v1.png")), 0.42f,
                new AnimationCurve(new Keyframe(0f, 0.7f), new Keyframe(0.2f, 1f), new Keyframe(1f, 0.75f)),
                new AnimationCurve(new Keyframe(0f, 0.4f), new Keyframe(0.2f, 1.1f), new Keyframe(1f, 1.5f)));
            ParticleSystem leaves = Debris(root, "Leaves", Living("air-leaf", Art(Air + "air-leaf__ai_v1.png"), tumble: 1.2f),
                new Vector2(1f, 1.4f), 0.25f);
            ParticleSystem.MainModule leafMain = leaves.main;
            leafMain.startSize = new ParticleSystem.MinMaxCurve(0.2f, 0.32f);
            ParticleSystem.RotationOverLifetimeModule flutter = leaves.rotationOverLifetime;
            flutter.z = new ParticleSystem.MinMaxCurve(-3f, 3f);
            ParticleSystem.LimitVelocityOverLifetimeModule drag = leaves.limitVelocityOverLifetime;
            drag.enabled = true;
            drag.limit = 100f;
            drag.drag = 2f;
            drag.multiplyDragByParticleSize = false;
            drag.multiplyDragByParticleVelocity = false;
            leaves.GetComponent<ParticleSystemRenderer>().sortingOrder = 3;
            fx.FindProperty("_leaves").objectReferenceValue = leaves;
        });

        /// <summary>Builds an effect's prefab in a preview scene: <paramref name="fill"/> makes its materials and
        /// systems under the root and sets the component's fields; the element it draws is set here.</summary>
        private static string Save<T>(string what, string path, string element, System.Action<Transform, SerializedObject> fill)
            where T : MonoBehaviour
        {
            AssetDatabase.Refresh();
            RoomKitBuilder.EnsureFolder(MaterialFolder);
            Scene stage = EditorSceneManager.NewPreviewScene();
            try
            {
                var root = new GameObject(Path.GetFileNameWithoutExtension(path));
                SceneManager.MoveGameObjectToScene(root, stage);
                var fx = new SerializedObject(root.AddComponent<T>());
                fx.FindProperty("_element").objectReferenceValue = AssetDatabase.LoadAssetAtPath<ElementDefinition>(element);
                fill(root.transform, fx);
                fx.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, path, out bool saved);
                AssetDatabase.SaveAssets();
                return saved ? $"{what} -> {path}" : $"FAILED to save {path}";
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(stage);
            }
        }

        private static Material Drawing(string name, string art) =>
            TavernEffectsBuilder.TransparentMaterial($"{MaterialFolder}/{name}.mat", Art(art));

        private static Texture2D Art(string path) => RoomKitBuilder.ImportTexture(path, TextureWrapMode.Clamp);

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

        /// <summary>The three drawn tongues side by side, each moved so its base sits on one row and its middle
        /// on its cell's, so a flame cycling through them stays rooted where it stands.</summary>
        private static Texture2D TongueStrip() => Strip(TongueStripPath, new[]
        {
            $"{Fire}fire-flame-tongue-a__ai_v1.png", $"{Fire}fire-flame-tongue-b__ai_v1.png", $"{Fire}fire-flame-tongue-c__ai_v1.png",
        }, 46);

        /// <summary>Drawings side by side in square cells, each moved so its base sits <paramref name="baseRow"/>
        /// pixels up and its middle on its cell's, written to <paramref name="path"/> and imported.</summary>
        private static Texture2D Strip(string path, string[] drawings, int baseRow)
        {
            const int Cell = 512;
            var strip = new Texture2D(Cell * drawings.Length, Cell, TextureFormat.RGBA32, false);
            strip.SetPixels32(new Color32[strip.width * strip.height]);
            for (int i = 0; i < drawings.Length; i++)
            {
                var drawing = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                drawing.LoadImage(File.ReadAllBytes(drawings[i]));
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
            return Art(path);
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

        /// <summary>An emitter that never runs by itself: the line emits each flame where it stands.</summary>
        private static ParticleSystem OnCall(Transform parent, string name, Material material, int order)
        {
            ParticleSystem system = TavernEffectsBuilder.Emitter(parent, name, material, ParticleSystemRenderMode.Billboard);
            ParticleSystem.MainModule main = system.main;
            main.loop = false;
            main.prewarm = false;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startSpeed = 0f;
            main.maxParticles = 96;
            ParticleSystem.EmissionModule emission = system.emission;
            emission.rateOverTime = 0f;
            ParticleSystem.ShapeModule shape = system.shape;
            shape.enabled = false;
            ParticleSystemRenderer renderer = system.GetComponent<ParticleSystemRenderer>();
            renderer.sortingOrder = order;
            if (material.shader.name == LivingShader)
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

            return system;
        }

        /// <summary>The wide low flame each tongue stands in: it rises flat out of the floor, burns, and sinks back.</summary>
        private static ParticleSystem Beds(Transform parent, Material material)
        {
            ParticleSystem beds = OnCall(parent, "Beds", material, 0);
            ParticleSystem.MainModule main = beds.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 0.8f);
            main.startSize = new ParticleSystem.MinMaxCurve(1.05f, 1.25f);
            ParticleSystem.SizeOverLifetimeModule size = beds.sizeOverLifetime;
            size.enabled = true;
            size.separateAxes = true;
            size.x = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.6f), new Keyframe(0.15f, 1.15f), new Keyframe(1f, 1f)));
            size.y = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0f), new Keyframe(0.15f, 0.95f), new Keyframe(0.6f, 0.8f), new Keyframe(1f, 0.2f)));
            size.z = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Constant(0f, 1f, 1f));
            TavernEffectsBuilder.Fade(beds, 0.04f, 0.65f);
            beds.GetComponent<ParticleSystemRenderer>().pivot = new Vector3(0f, 0.28f, 0f);
            return beds;
        }

        /// <summary>The tall flame: it rises out of nothing, burns rooted where it stands (its drawings, sway and
        /// flicker are the shader's), then dies down short and fades.</summary>
        private static ParticleSystem Tongues(Transform parent, Material material)
        {
            ParticleSystem tongues = OnCall(parent, "Tongues", material, 1);
            ParticleSystem.MainModule main = tongues.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 0.8f);
            main.startSize = new ParticleSystem.MinMaxCurve(1.0f, 1.25f);
            main.startRotation = new ParticleSystem.MinMaxCurve(-0.05f, 0.05f);
            ParticleSystem.SizeOverLifetimeModule size = tongues.sizeOverLifetime;
            size.enabled = true;
            size.separateAxes = true;
            size.x = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.5f), new Keyframe(0.15f, 1.05f), new Keyframe(0.3f, 1f), new Keyframe(0.75f, 0.95f), new Keyframe(1f, 0.5f)));
            size.y = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0f), new Keyframe(0.18f, 1.1f), new Keyframe(0.3f, 1f), new Keyframe(0.7f, 0.95f), new Keyframe(1f, 0.15f)));
            size.z = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Constant(0f, 1f, 1f));
            TavernEffectsBuilder.Fade(tongues, 0.05f, 0.7f);
            tongues.GetComponent<ParticleSystemRenderer>().pivot = new Vector3(0f, 0.41f, 0f);
            return tongues;
        }

        /// <summary>The flash the fire leaves the hand in: it bursts open, holds a beat and fades.</summary>
        private static ParticleSystem Burst(Transform parent, Material material)
        {
            ParticleSystem burst = OnCall(parent, "Burst", material, 3);
            ParticleSystem.MainModule main = burst.main;
            main.startLifetime = 0.32f;
            main.startSize = 1f;
            main.maxParticles = 8;
            ParticleSystem.SizeOverLifetimeModule size = burst.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.3f), new Keyframe(0.25f, 1.1f), new Keyframe(0.5f, 1f), new Keyframe(1f, 0.85f)));
            TavernEffectsBuilder.Fade(burst, 0.02f, 0.45f);
            return burst;
        }

        /// <summary>A spike standing on its base: it erupts out of the floor past its height and settles in about a
        /// tenth of a second, shaking as it lands, then melts down from the top. The main spikes' drawing is
        /// twice as tall as wide, so they are sized in 3D; the side spikes come a beat after the spike they
        /// flank and lean, half of them one way and half the other.</summary>
        private static ParticleSystem Spikes(Transform parent, string name, Material material, float life, bool tall)
        {
            ParticleSystem spikes = OnCall(parent, name, material, 0);
            ParticleSystem.MainModule main = spikes.main;
            main.startLifetime = life;
            main.startSize3D = tall;
            main.maxParticles = 160;
            float late = tall ? 0f : 0.08f;
            ParticleSystem.SizeOverLifetimeModule size = spikes.sizeOverLifetime;
            size.enabled = true;
            size.separateAxes = true;
            size.x = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.5f), new Keyframe(late + 0.09f, 1.15f), new Keyframe(late + 0.155f, 1f), new Keyframe(0.7f, 1f), new Keyframe(1f, 0.6f)));
            size.y = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0f), new Keyframe(late, 0f), new Keyframe(late + 0.09f, 1.15f), new Keyframe(late + 0.155f, 1f), new Keyframe(0.7f, 1f), new Keyframe(1f, 0f)));
            size.z = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Constant(0f, 1f, 1f));
            TavernEffectsBuilder.Fade(spikes, 0f, 0.85f);
            ParticleSystemRenderer renderer = spikes.GetComponent<ParticleSystemRenderer>();
            renderer.pivot = new Vector3(0f, 0.5f, 0f);
            if (!tall)
            {
                renderer.flip = new Vector3(0.5f, 0f, 0f);
            }

            return spikes;
        }

        /// <summary>The big finish around the target, one piece per stage: each erupts past its height, settles,
        /// shakes, holds, then melts down like the spikes.</summary>
        private static ParticleSystem Cluster(Transform parent, Material material)
        {
            ParticleSystem cluster = OnCall(parent, "Cluster", material, 0);
            ParticleSystem.MainModule main = cluster.main;
            main.startLifetime = 1f;
            main.startSize3D = true;
            main.maxParticles = 8;
            ParticleSystem.SizeOverLifetimeModule size = cluster.sizeOverLifetime;
            size.enabled = true;
            size.separateAxes = true;
            size.x = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.6f), new Keyframe(0.06f, 1.1f), new Keyframe(0.1f, 1f), new Keyframe(0.75f, 1f), new Keyframe(1f, 0.7f)));
            size.y = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0f), new Keyframe(0.06f, 1.15f), new Keyframe(0.1f, 1f), new Keyframe(0.75f, 1f), new Keyframe(1f, 0f)));
            size.z = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Constant(0f, 1f, 1f));
            TavernEffectsBuilder.Fade(cluster, 0f, 0.85f);
            cluster.GetComponent<ParticleSystemRenderer>().pivot = new Vector3(0f, 0.5f, 0f);
            return cluster;
        }

        /// <summary>Pale cracks lying flat on the floor where the wave lands, drawn out from the hit (the shader's
        /// reveal) and fading.</summary>
        private static ParticleSystem Cracks(Transform parent, Material material)
        {
            ParticleSystem cracks = OnCall(parent, "Cracks", material, -1);
            ParticleSystem.MainModule main = cracks.main;
            main.startLifetime = 1.6f;
            main.startSize3D = true;
            main.maxParticles = 8;
            TavernEffectsBuilder.Fade(cracks, 0f, 0.45f);
            cracks.GetComponent<ParticleSystemRenderer>().renderMode = ParticleSystemRenderMode.HorizontalBillboard;
            return cracks;
        }

        /// <summary>Bits of ice thrown up and out, spinning and tumbling, falling and fading.</summary>
        private static ParticleSystem Debris(Transform parent, string name, Material material, Vector2 life, float gravity)
        {
            ParticleSystem debris = OnCall(parent, name, material, 1);
            ParticleSystem.MainModule main = debris.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(life.x, life.y);
            main.startSize = new ParticleSystem.MinMaxCurve(0.16f, 0.28f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.gravityModifier = gravity;
            main.maxParticles = 128;
            ParticleSystem.RotationOverLifetimeModule spin = debris.rotationOverLifetime;
            spin.enabled = true;
            spin.z = new ParticleSystem.MinMaxCurve(-8f, 8f);
            TavernEffectsBuilder.Fade(debris, 0f, 0.7f);
            return debris;
        }

        /// <summary>Mist: a soft puff that swells fast, then slower, drifting as it fades.</summary>
        private static ParticleSystem Frost(Transform parent, Material material)
        {
            ParticleSystem frost = OnCall(parent, "Frost", material, 1);
            ParticleSystem.MainModule main = frost.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.9f, 1.3f);
            main.startRotation = new ParticleSystem.MinMaxCurve(-0.3f, 0.3f);
            ParticleSystem.SizeOverLifetimeModule size = frost.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.5f), new Keyframe(0.25f, 1.1f), new Keyframe(1f, 1.5f)));
            TavernEffectsBuilder.Fade(frost, 0.1f, 0.3f, 0.8f);
            return frost;
        }

        /// <summary>Snowflakes drifting down after the burst, swaying and turning slowly as they fade.</summary>
        private static ParticleSystem Snow(Transform parent, Material material)
        {
            ParticleSystem snow = OnCall(parent, "Snow", material, 1);
            ParticleSystem.MainModule main = snow.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 1.8f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.22f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            ParticleSystem.RotationOverLifetimeModule spin = snow.rotationOverLifetime;
            spin.enabled = true;
            spin.z = new ParticleSystem.MinMaxCurve(-2f, 2f);
            TavernEffectsBuilder.Fade(snow, 0.15f, 0.6f);
            return snow;
        }

        /// <summary>A stone standing on the floor: it erupts out of it tall and narrow past its height in under a tenth
        /// of a second, squashes wide as it lands and settles (shaking, the shader's), stands, then crumbles down
        /// into the floor, spreading as it sinks. <paramref name="pivot"/> puts its drawing's base on the floor,
        /// a little sunk into it.</summary>
        private static ParticleSystem Stone(Transform parent, string name, Material material, int order, float pivot)
        {
            ParticleSystem stone = OnCall(parent, name, material, order);
            ParticleSystem.MainModule main = stone.main;
            main.maxParticles = 64;
            ParticleSystem.SizeOverLifetimeModule size = stone.sizeOverLifetime;
            size.enabled = true;
            size.separateAxes = true;
            size.x = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.7f), new Keyframe(0.1f, 0.9f), new Keyframe(0.16f, 1.06f), new Keyframe(0.22f, 1f),
                new Keyframe(0.6f, 1f), new Keyframe(1f, 1.15f)));
            size.y = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0f), new Keyframe(0.1f, 1.15f), new Keyframe(0.16f, 0.94f), new Keyframe(0.22f, 1f),
                new Keyframe(0.6f, 1f), new Keyframe(1f, 0f)));
            size.z = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Constant(0f, 1f, 1f));
            TavernEffectsBuilder.Fade(stone, 0f, 0.9f);
            stone.GetComponent<ParticleSystemRenderer>().pivot = new Vector3(0f, pivot - 0.03f, 0f);
            return stone;
        }

        /// <summary>The chips the earth leaves the hand in: they burst open, hold a beat and fade as they drop.</summary>
        private static ParticleSystem Chips(Transform parent, Material material)
        {
            ParticleSystem chips = OnCall(parent, "Burst", material, 4);
            ParticleSystem.MainModule main = chips.main;
            main.startLifetime = 0.32f;
            main.startSize = 0.9f;
            main.gravityModifier = 0.3f;
            main.maxParticles = 8;
            ParticleSystem.SizeOverLifetimeModule size = chips.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.3f), new Keyframe(0.25f, 1.1f), new Keyframe(0.5f, 1f), new Keyframe(1f, 0.85f)));
            TavernEffectsBuilder.Fade(chips, 0.02f, 0.45f);
            return chips;
        }

        /// <summary>Pale dust: a puff that swells fast, then slower, drifting up as it fades.</summary>
        private static ParticleSystem Dust(Transform parent, Material material)
        {
            ParticleSystem dust = OnCall(parent, "Dust", material, 3);
            ParticleSystem.MainModule main = dust.main;
            main.startRotation = new ParticleSystem.MinMaxCurve(-0.3f, 0.3f);
            main.maxParticles = 128;
            ParticleSystem.SizeOverLifetimeModule size = dust.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.5f), new Keyframe(0.25f, 1.05f), new Keyframe(1f, 1.3f)));
            TavernEffectsBuilder.Fade(dust, 0.1f, 0.3f, 0.7f);
            return dust;
        }

        /// <summary>A swoosh of wind: it sets off fast and grows, slows as it reaches its rest (it curls up with the lift
        /// and spin the gust gives it), then stretches long and thin as it fades.</summary>
        private static ParticleSystem Swooshes(Transform parent, Material material)
        {
            ParticleSystem swooshes = OnCall(parent, "Swooshes", material, 2);
            ParticleSystem.MainModule main = swooshes.main;
            main.startLifetime = 0.45f;
            main.startSize3D = true;
            main.gravityModifier = -0.35f;
            main.maxParticles = 64;
            ParticleSystem.VelocityOverLifetimeModule velocity = swooshes.velocityOverLifetime;
            velocity.enabled = true;
            velocity.speedModifier = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 1f), new Keyframe(0.35f, 0.9f), new Keyframe(0.6f, 0.25f), new Keyframe(1f, 0.1f)));
            ParticleSystem.SizeOverLifetimeModule size = swooshes.sizeOverLifetime;
            size.enabled = true;
            size.separateAxes = true;
            size.x = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.55f), new Keyframe(0.25f, 1f), new Keyframe(0.7f, 1.1f), new Keyframe(1f, 1.5f)));
            size.y = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.6f), new Keyframe(0.25f, 1f), new Keyframe(0.7f, 0.9f), new Keyframe(1f, 0.35f)));
            size.z = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Constant(0f, 1f, 1f));
            TavernEffectsBuilder.Fade(swooshes, 0.04f, 0.6f);
            return swooshes;
        }

        /// <summary>Speed lines: each streaks past, stretching out and thinning as it fades.</summary>
        private static ParticleSystem Lines(Transform parent, Material material)
        {
            ParticleSystem lines = OnCall(parent, "Lines", material, 4);
            ParticleSystem.MainModule main = lines.main;
            main.startLifetime = 0.2f;
            main.startSize3D = true;
            main.maxParticles = 32;
            ParticleSystem.SizeOverLifetimeModule size = lines.sizeOverLifetime;
            size.enabled = true;
            size.separateAxes = true;
            size.x = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.5f), new Keyframe(0.4f, 1.1f), new Keyframe(1f, 1.4f)));
            size.y = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.4f));
            size.z = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Constant(0f, 1f, 1f));
            TavernEffectsBuilder.Fade(lines, 0.05f, 0.4f);
            return lines;
        }

        /// <summary>The lift at the reach: a piece that rises skyward faster as it goes, opening out as it fades.</summary>
        private static ParticleSystem Rising(Transform parent, string name, Material material, float life, AnimationCurve width,
            AnimationCurve height)
        {
            ParticleSystem rising = OnCall(parent, name, material, 1);
            ParticleSystem.MainModule main = rising.main;
            main.startLifetime = life;
            main.startSize3D = true;
            main.gravityModifier = -0.3f;
            main.maxParticles = 8;
            ParticleSystem.SizeOverLifetimeModule size = rising.sizeOverLifetime;
            size.enabled = true;
            size.separateAxes = true;
            size.x = new ParticleSystem.MinMaxCurve(1f, width);
            size.y = new ParticleSystem.MinMaxCurve(1f, height);
            size.z = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Constant(0f, 1f, 1f));
            TavernEffectsBuilder.Fade(rising, 0.03f, 0.5f);
            return rising;
        }

        /// <summary>Tiny twinkles: each swells in and shrinks away.</summary>
        private static ParticleSystem Sparkles(Transform parent, Material material)
        {
            ParticleSystem sparkles = OnCall(parent, "Sparkles", material, 2);
            ParticleSystem.MainModule main = sparkles.main;
            main.startLifetime = 0.6f;
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            ParticleSystem.SizeOverLifetimeModule size = sparkles.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.3f), new Keyframe(0.3f, 1.2f), new Keyframe(1f, 0f)));
            return sparkles;
        }

        /// <summary>Sparks rising off the flames the whole time they burn, drifting and flickering, shrinking as they fade.</summary>
        private static ParticleSystem Embers(Transform parent, Material material)
        {
            ParticleSystem embers = OnCall(parent, "Embers", material, 2);
            ParticleSystem.MainModule main = embers.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.15f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.gravityModifier = -0.08f;
            main.maxParticles = 192;
            ParticleSystem.RotationOverLifetimeModule spin = embers.rotationOverLifetime;
            spin.enabled = true;
            spin.z = new ParticleSystem.MinMaxCurve(-3f, 3f);
            ParticleSystem.SizeOverLifetimeModule size = embers.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.4f));
            TavernEffectsBuilder.Fade(embers, 0.05f, 0.55f);
            return embers;
        }
    }
}
