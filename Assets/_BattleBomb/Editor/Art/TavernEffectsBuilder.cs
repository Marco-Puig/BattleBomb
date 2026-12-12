using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace BattleBomb.Editor.Art
{
    /// <summary>
    /// Builds the tavern's room life (the pilot, spec 2026-12-03 §4) as particle prefabs the room kit places: the
    /// hearth's fire, a candle, and dust in the window light. Light and smoke rise or fade; embers fall (EFFECTS
    /// weight rule 3). Every light flickers through a particle Lights module and casts no shadow, so the floor's
    /// darkest thing stays a character's shadow (bible §4). Re-run it to retune; the prefabs keep their GUIDs.
    /// </summary>
    public static class TavernEffectsBuilder
    {
        public const string PrefabFolder = "Assets/_BattleBomb/Prefabs/Effects/Tavern";
        private const string MaterialFolder = "Assets/_BattleBomb/Data/Materials/Effects/Tavern";
        private const string Fire = "Assets/_BattleBomb/Art/effects/fire/AI/";
        private const string Tavern = "Assets/_BattleBomb/Art/effects/tavern/AI/";

        [MenuItem("BattleBomb/Art/Rebuild tavern effects")]
        private static void Rebuild() => Debug.Log(Build());

        public static string Build()
        {
            RoomKitBuilder.EnsureFolder(MaterialFolder);
            RoomKitBuilder.EnsureFolder(PrefabFolder);

            Material upright = Particle("flame-tongue-a", Fire + "fire-flame-tongue-a__ai_v1.png");
            Material low = Particle("flame-tongue-c", Fire + "fire-flame-tongue-c__ai_v1.png");
            Material single = Particle("burn-flame", Fire + "fire-burn-flame__ai_v1.png");
            Material ember = Particle("ember", Fire + "fire-ember__ai_v1.png");
            Material candle = Particle("candle-flame", Tavern + "tavern-candle-flame-a__ai_v1.png");
            Material bent = Particle("candle-flame-bent", Tavern + "tavern-candle-flame-b__ai_v1.png");
            Material mote = Particle("dust-mote", Tavern + "tavern-dust-mote__ai_v1.png");

            SavePrefab($"{PrefabFolder}/HearthFire.prefab", root => HearthFire(root, low, upright, single, ember));
            SavePrefab($"{PrefabFolder}/Candle.prefab", root => Candle(root, candle));
            SavePrefab($"{PrefabFolder}/CandleBent.prefab", root => Candle(root, bent));
            SavePrefab($"{PrefabFolder}/DustMotes.prefab", root => DustMotes(root, mote));
            AssetDatabase.SaveAssets();
            return $"Tavern effects: HearthFire, Candle, CandleBent, DustMotes -> {PrefabFolder}";
        }

        /// <summary>A bed of low flame along the logs, tall tongues above it, and a bright single flame at the heart,
        /// drawn in that order so the yellow core sits in front.</summary>
        private static void HearthFire(GameObject root, Material low, Material upright, Material single, Material ember)
        {
            ParticleSystem bed = Emitter(root.transform, "flames-bed", low, ParticleSystemRenderMode.VerticalBillboard);
            Tongues(bed, 1.9f, 2.5f, new Vector3(0.9f, 0.02f, 0.04f), 0.04f, 0.14f, 0);
            ParticleSystem body = Emitter(root.transform, "flames-body", upright, ParticleSystemRenderMode.VerticalBillboard);
            Tongues(body, 1.35f, 3.5f, new Vector3(0.8f, 0.02f, 0.04f), 0.3f, 0.5f, 1);
            ParticleSystem core = Emitter(root.transform, "flames-core", single, ParticleSystemRenderMode.VerticalBillboard);
            Tongues(core, 1.45f, 5f, new Vector3(0.45f, 0.02f, 0.02f), 0.25f, 0.4f, 2);
            core.transform.localPosition = new Vector3(0f, 0f, -0.06f);

            ParticleSystem sparks = Emitter(root.transform, "embers", ember, ParticleSystemRenderMode.Billboard);
            sparks.GetComponent<ParticleSystemRenderer>().sortingOrder = 3;
            ParticleSystem.MainModule main = sparks.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.7f, 1.1f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.3f, 2.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.09f, 0.15f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.gravityModifier = 0.45f;
            main.maxParticles = 40;
            ParticleSystem.EmissionModule emission = sparks.emission;
            emission.rateOverTime = 3f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0.4f, 2, 5, 0, 1.7f) });
            ParticleSystem.ShapeModule shape = sparks.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 28f;
            shape.radius = 0.25f;
            shape.rotation = new Vector3(-100f, 0f, 0f);
            ParticleSystem.RotationOverLifetimeModule spin = sparks.rotationOverLifetime;
            spin.enabled = true;
            spin.z = new ParticleSystem.MinMaxCurve(-4f, 4f);
            Fade(sparks, 0f, 0.7f);

            Flicker(root.transform, new Color(1f, 0.58f, 0.28f), 3.6f, 2.2f, new Vector3(0.5f, 0.25f, 0.1f));
        }

        private static void Candle(GameObject root, Material candle)
        {
            ParticleSystem flame = Emitter(root.transform, "flame", candle, ParticleSystemRenderMode.VerticalBillboard);
            Tongues(flame, 0.42f, 4f, new Vector3(0.01f, 0.01f, 0.01f), 0.02f, 0.06f, 0);

            Flicker(root.transform, new Color(1f, 0.72f, 0.42f), 1.8f, 0.9f, new Vector3(0.04f, 0.04f, 0.02f));
        }

        private static void DustMotes(GameObject root, Material mote)
        {
            ParticleSystem motes = Emitter(root.transform, "motes", mote, ParticleSystemRenderMode.Billboard);
            ParticleSystem.MainModule main = motes.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(6f, 9f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.1f);
            main.startColor = new Color(1f, 0.96f, 0.86f, 1f);
            main.maxParticles = 40;
            ParticleSystem.EmissionModule emission = motes.emission;
            emission.rateOverTime = 2.5f;
            ParticleSystem.ShapeModule shape = motes.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.position = new Vector3(0f, -1.1f, -0.25f);
            shape.scale = new Vector3(1.1f, 2.6f, 0.5f);
            ParticleSystem.VelocityOverLifetimeModule drift = motes.velocityOverLifetime;
            drift.enabled = true;
            drift.space = ParticleSystemSimulationSpace.Local;
            drift.x = new ParticleSystem.MinMaxCurve(-0.03f, 0.03f);
            drift.y = new ParticleSystem.MinMaxCurve(-0.05f, 0.01f);
            drift.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            ParticleSystem.NoiseModule noise = motes.noise;
            noise.enabled = true;
            noise.strength = 0.06f;
            noise.frequency = 0.35f;
            noise.scrollSpeed = 0.08f;
            noise.quality = ParticleSystemNoiseQuality.Medium;
            Fade(motes, 0.25f, 0.75f, 0.6f);
        }

        /// <summary>Flame tongues squash wide and short at birth, then stretch tall and narrow as they rise.</summary>
        private static void Tongues(ParticleSystem flames, float width, float rate, Vector3 box, float riseMin, float riseMax,
            int order)
        {
            ParticleSystem.MainModule main = flames.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 0.8f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(width * 0.8f, width);
            main.startRotation = new ParticleSystem.MinMaxCurve(-0.06f, 0.06f);
            main.maxParticles = 24;
            ParticleSystem.EmissionModule emission = flames.emission;
            emission.rateOverTime = rate;
            ParticleSystem.ShapeModule shape = flames.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = box;
            ParticleSystem.VelocityOverLifetimeModule rise = flames.velocityOverLifetime;
            rise.enabled = true;
            rise.space = ParticleSystemSimulationSpace.Local;
            rise.x = new ParticleSystem.MinMaxCurve(-0.04f, 0.04f);
            rise.y = new ParticleSystem.MinMaxCurve(riseMin, riseMax);
            rise.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            ParticleSystem.SizeOverLifetimeModule size = flames.sizeOverLifetime;
            size.enabled = true;
            size.separateAxes = true;
            size.x = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 1.35f), new Keyframe(0.3f, 1f), new Keyframe(1f, 0.55f)));
            size.y = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.45f), new Keyframe(0.3f, 1.05f), new Keyframe(1f, 1.3f)));
            size.z = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Constant(0f, 1f, 1f));
            Fade(flames, 0.08f, 0.7f);
            var renderer = flames.GetComponent<ParticleSystemRenderer>();
            renderer.pivot = new Vector3(0f, 0.5f, 0f);
            renderer.sortingOrder = order;
        }

        /// <summary>
        /// A warm light that hops between short-lived, unseen particles, each at its own brightness: the Lights module
        /// carries it, so the flicker is the particles' and needs no script.
        /// </summary>
        private static void Flicker(Transform parent, Color colour, float range, float intensity, Vector3 jitter)
        {
            var template = new GameObject("flicker-light");
            template.transform.SetParent(parent, false);
            var light = template.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = colour;
            light.range = range;
            light.intensity = intensity;
            light.shadows = LightShadows.None;
            light.enabled = false;

            ParticleSystem carrier = Emitter(parent, "flicker", null, ParticleSystemRenderMode.None);
            ParticleSystem.MainModule main = carrier.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.08f, 0.22f);
            main.startSpeed = 0f;
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 1f, 1f, 0.72f), Color.white);
            main.maxParticles = 4;
            ParticleSystem.EmissionModule emission = carrier.emission;
            emission.rateOverTime = 12f;
            ParticleSystem.ShapeModule shape = carrier.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = jitter;
            ParticleSystem.LightsModule lights = carrier.lights;
            lights.enabled = true;
            lights.light = light;
            lights.ratio = 1f;
            lights.maxLights = 1;
            lights.useParticleColor = false;
            lights.alphaAffectsIntensity = true;
            lights.sizeAffectsRange = false;
            lights.intensityMultiplier = 1f;
            lights.rangeMultiplier = 1f;
        }

        internal static void Fade(ParticleSystem system, float fullAt, float fadeFrom, float alpha = 1f)
        {
            ParticleSystem.ColorOverLifetimeModule colour = system.colorOverLifetime;
            colour.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[]
                {
                    new GradientAlphaKey(fullAt > 0f ? 0f : alpha, 0f), new GradientAlphaKey(alpha, Mathf.Max(fullAt, 0.001f)),
                    new GradientAlphaKey(alpha, fadeFrom), new GradientAlphaKey(0f, 1f),
                });
            colour.color = gradient;
        }

        internal static ParticleSystem Emitter(Transform parent, string name, Material material, ParticleSystemRenderMode mode)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var system = go.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = system.main;
            main.duration = 2f;
            main.loop = true;
            main.prewarm = true;
            main.playOnAwake = true;
            main.startColor = Color.white;
            main.gravityModifier = 0f;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = mode;
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return system;
        }

        private static Material Particle(string name, string texturePath) =>
            TransparentMaterial($"{MaterialFolder}/{name}.mat", RoomKitBuilder.ImportTexture(texturePath, TextureWrapMode.Clamp));

        /// <summary>An unlit, alpha-blended material showing one drawing, made or refreshed at <paramref name="path"/>.</summary>
        internal static Material TransparentMaterial(string path, Texture2D texture)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }

            material.shader = shader;
            material.SetTexture("_BaseMap", texture);
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            material.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f);
            material.SetOverrideTag("RenderType", "Transparent");
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>Builds a prefab from nothing and saves it over whatever was at <paramref name="path"/>.</summary>
        internal static void SavePrefab(string path, Action<GameObject> build)
        {
            Scene stage = EditorSceneManager.NewPreviewScene();
            try
            {
                var root = new GameObject(Path.GetFileNameWithoutExtension(path));
                SceneManager.MoveGameObjectToScene(root, stage);
                build(root);
                PrefabUtility.SaveAsPrefabAsset(root, path, out bool saved);
                if (!saved)
                {
                    throw new InvalidOperationException($"Could not save {path}.");
                }
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(stage);
            }
        }
    }
}
