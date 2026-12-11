using BattleBomb.Gameplay.Data;
using BattleBomb.Presentation.Effects;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BattleBomb.Editor.Art
{
    /// <summary>
    /// Builds the signature casts' effects: Fire's line (tavern pilot N7), flame beds and tongues that
    /// erupt along it with embers that spray out and fall; and Ice's wave (N8), spikes, side spikes,
    /// the cluster, pale cracks, chunks, shards, frost, snow and sparkles. Every system only ever
    /// emits when told, in world space, so one instance of each under the Gameplay scene's cast
    /// tells draws every caster's.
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

        [MenuItem("BattleBomb/Art/Rebuild cast effects")]
        private static void Rebuild() => Debug.Log(BuildFireLine() + "; " + BuildIceWave());

        public static string BuildFireLine()
        {
            AssetDatabase.Refresh();
            RoomKitBuilder.EnsureFolder(MaterialFolder);
            Material bed = Drawing("fire-bed", Fire + "fire-flame-tongue-c__ai_v1.png");
            Material tongue = Drawing("fire-tongue", Fire + "fire-flame-tongue-a__ai_v1.png");
            Material ember = Drawing("fire-ember", Fire + "fire-ember__ai_v1.png");

            Scene stage = EditorSceneManager.NewPreviewScene();
            try
            {
                var root = new GameObject("FireLine");
                SceneManager.MoveGameObjectToScene(root, stage);
                ParticleSystem beds = Beds(root.transform, bed);
                ParticleSystem tongues = Tongues(root.transform, tongue);
                ParticleSystem embers = Embers(root.transform, ember);

                var fx = new SerializedObject(root.AddComponent<LineEruptionFx>());
                fx.FindProperty("_element").objectReferenceValue = AssetDatabase.LoadAssetAtPath<ElementDefinition>(FireElement);
                fx.FindProperty("_beds").objectReferenceValue = beds;
                fx.FindProperty("_tongues").objectReferenceValue = tongues;
                fx.FindProperty("_embers").objectReferenceValue = embers;
                fx.ApplyModifiedPropertiesWithoutUndo();

                PrefabUtility.SaveAsPrefabAsset(root, FireLinePath, out bool saved);
                AssetDatabase.SaveAssets();
                return saved ? $"Fire's line -> {FireLinePath}" : $"FAILED to save {FireLinePath}";
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(stage);
            }
        }

        public static string BuildIceWave()
        {
            AssetDatabase.Refresh();
            RoomKitBuilder.EnsureFolder(MaterialFolder);
            Scene stage = EditorSceneManager.NewPreviewScene();
            try
            {
                var root = new GameObject("IceWave");
                SceneManager.MoveGameObjectToScene(root, stage);
                var fx = new SerializedObject(root.AddComponent<SpikeWaveFx>());
                fx.FindProperty("_element").objectReferenceValue = AssetDatabase.LoadAssetAtPath<ElementDefinition>(IceElement);
                fx.FindProperty("_cracks").objectReferenceValue = Cracks(root.transform, Drawing("ice-crack", Ice + "ice-floor-crack__ai_v1.png"));
                fx.FindProperty("_spikes").objectReferenceValue = Spikes(root.transform, "Spikes",
                    Drawing("ice-spike", Ice + "ice-spike-a__ai_v1.png"), 0.65f, true);
                fx.FindProperty("_sideSpikes").objectReferenceValue = Spikes(root.transform, "SideSpikes",
                    Drawing("ice-side-spike", Ice + "ice-spike-b__ai_v1.png"), 0.55f, false);
                fx.FindProperty("_cluster").objectReferenceValue = Cluster(root.transform, Drawing("ice-cluster", Ice + "ice-spike-cluster__ai_v1.png"));
                fx.FindProperty("_chunks").objectReferenceValue = Debris(root.transform, "Chunks",
                    Drawing("ice-chunk", Ice + "ice-ice-chunk__ai_v1.png"), new Vector2(0.55f, 0.8f), 2f);
                fx.FindProperty("_shards").objectReferenceValue = Debris(root.transform, "Shards",
                    Drawing("ice-shard", Ice + "ice-shard-a__ai_v1.png"), new Vector2(0.45f, 0.7f), 1.6f);
                fx.FindProperty("_frost").objectReferenceValue = Frost(root.transform, Drawing("ice-frost", Ice + "ice-frost-puff__ai_v1.png"));
                fx.FindProperty("_snow").objectReferenceValue = Snow(root.transform, Drawing("ice-snow", Ice + "ice-snowflake__ai_v1.png"));
                fx.FindProperty("_sparkles").objectReferenceValue = Sparkles(root.transform, Drawing("ice-sparkle", Ice + "ice-spark__ai_v1.png"));
                fx.ApplyModifiedPropertiesWithoutUndo();

                PrefabUtility.SaveAsPrefabAsset(root, IceWavePath, out bool saved);
                AssetDatabase.SaveAssets();
                return saved ? $"Ice's wave -> {IceWavePath}" : $"FAILED to save {IceWavePath}";
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(stage);
            }
        }

        private static Material Drawing(string name, string art) =>
            TavernEffectsBuilder.TransparentMaterial(
                $"{MaterialFolder}/{name}.mat", RoomKitBuilder.ImportTexture(art, TextureWrapMode.Clamp));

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
            system.GetComponent<ParticleSystemRenderer>().sortingOrder = order;
            return system;
        }

        /// <summary>The wide low flame each tongue rises out of: it flares up flat and sinks back.</summary>
        private static ParticleSystem Beds(Transform parent, Material material)
        {
            ParticleSystem beds = OnCall(parent, "Beds", material, 0);
            ParticleSystem.MainModule main = beds.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.42f, 0.52f);
            main.startSize = new ParticleSystem.MinMaxCurve(1.05f, 1.25f);
            ParticleSystem.SizeOverLifetimeModule size = beds.sizeOverLifetime;
            size.enabled = true;
            size.separateAxes = true;
            size.x = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.6f), new Keyframe(0.15f, 1.15f), new Keyframe(1f, 1f)));
            size.y = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.2f), new Keyframe(0.15f, 0.95f), new Keyframe(0.5f, 0.8f), new Keyframe(1f, 0.3f)));
            size.z = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Constant(0f, 1f, 1f));
            TavernEffectsBuilder.Fade(beds, 0.02f, 0.55f);
            beds.GetComponent<ParticleSystemRenderer>().pivot = new Vector3(0f, 0.28f, 0f);
            return beds;
        }

        /// <summary>The tall flame: born squashed wide and short, held a beat, then leaping up tall and narrow.</summary>
        private static ParticleSystem Tongues(Transform parent, Material material)
        {
            ParticleSystem tongues = OnCall(parent, "Tongues", material, 1);
            ParticleSystem.MainModule main = tongues.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 0.65f);
            main.startSize = new ParticleSystem.MinMaxCurve(1.0f, 1.25f);
            main.startRotation = new ParticleSystem.MinMaxCurve(-0.08f, 0.08f);
            ParticleSystem.VelocityOverLifetimeModule rise = tongues.velocityOverLifetime;
            rise.enabled = true;
            rise.space = ParticleSystemSimulationSpace.World;
            rise.x = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Constant(0f, 1f, 0f));
            rise.y = new ParticleSystem.MinMaxCurve(2.2f, new AnimationCurve(
                new Keyframe(0f, 0f), new Keyframe(0.12f, 0f), new Keyframe(0.2f, 1f), new Keyframe(1f, 0.35f)));
            rise.z = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Constant(0f, 1f, 0f));
            ParticleSystem.SizeOverLifetimeModule size = tongues.sizeOverLifetime;
            size.enabled = true;
            size.separateAxes = true;
            size.x = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 1.45f), new Keyframe(0.12f, 1.5f), new Keyframe(0.25f, 0.95f), new Keyframe(1f, 0.55f)));
            size.y = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.3f), new Keyframe(0.12f, 0.4f), new Keyframe(0.3f, 1.25f), new Keyframe(1f, 0.9f)));
            size.z = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Constant(0f, 1f, 1f));
            TavernEffectsBuilder.Fade(tongues, 0.03f, 0.65f);
            tongues.GetComponent<ParticleSystemRenderer>().pivot = new Vector3(0f, 0.41f, 0f);
            return tongues;
        }

        /// <summary>A spike standing on its base: it pops up past its height, settles, then melts down
        /// from the top. The main spikes' drawing is twice as tall as wide, so they are sized in 3D;
        /// the side spikes lean, half of them one way and half the other.</summary>
        private static ParticleSystem Spikes(Transform parent, string name, Material material, float life, bool tall)
        {
            ParticleSystem spikes = OnCall(parent, name, material, 0);
            ParticleSystem.MainModule main = spikes.main;
            main.startLifetime = life;
            main.startSize3D = tall;
            main.maxParticles = 160;
            ParticleSystem.SizeOverLifetimeModule size = spikes.sizeOverLifetime;
            size.enabled = true;
            size.separateAxes = true;
            size.x = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.5f), new Keyframe(0.1f, 1.15f), new Keyframe(0.2f, 1f), new Keyframe(0.7f, 1f), new Keyframe(1f, 0.6f)));
            size.y = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.1f), new Keyframe(0.1f, 1.2f), new Keyframe(0.2f, 1f), new Keyframe(0.7f, 1f), new Keyframe(1f, 0f)));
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

        /// <summary>The big finish around the target: it erupts tall, holds, then melts down like the spikes.</summary>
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
                new Keyframe(0f, 0.6f), new Keyframe(0.08f, 1.1f), new Keyframe(0.18f, 1f), new Keyframe(0.75f, 1f), new Keyframe(1f, 0.7f)));
            size.y = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.05f), new Keyframe(0.08f, 1.25f), new Keyframe(0.18f, 1f), new Keyframe(0.75f, 1f), new Keyframe(1f, 0f)));
            size.z = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Constant(0f, 1f, 1f));
            TavernEffectsBuilder.Fade(cluster, 0f, 0.85f);
            cluster.GetComponent<ParticleSystemRenderer>().pivot = new Vector3(0f, 0.5f, 0f);
            return cluster;
        }

        /// <summary>Pale cracks lying flat on the floor where the wave lands, spreading out and fading.</summary>
        private static ParticleSystem Cracks(Transform parent, Material material)
        {
            ParticleSystem cracks = OnCall(parent, "Cracks", material, -1);
            ParticleSystem.MainModule main = cracks.main;
            main.startLifetime = 1.6f;
            main.startSize3D = true;
            main.maxParticles = 8;
            ParticleSystem.SizeOverLifetimeModule size = cracks.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.4f), new Keyframe(0.1f, 1f), new Keyframe(1f, 1.05f)));
            TavernEffectsBuilder.Fade(cracks, 0.03f, 0.45f);
            cracks.GetComponent<ParticleSystemRenderer>().renderMode = ParticleSystemRenderMode.HorizontalBillboard;
            return cracks;
        }

        /// <summary>Bits of ice thrown up and out, spinning, falling and fading.</summary>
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

        /// <summary>Mist: a soft puff that swells and fades.</summary>
        private static ParticleSystem Frost(Transform parent, Material material)
        {
            ParticleSystem frost = OnCall(parent, "Frost", material, 1);
            ParticleSystem.MainModule main = frost.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.9f, 1.3f);
            main.startRotation = new ParticleSystem.MinMaxCurve(-0.3f, 0.3f);
            ParticleSystem.SizeOverLifetimeModule size = frost.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.7f, 1f, 1.3f));
            TavernEffectsBuilder.Fade(frost, 0.1f, 0.3f, 0.8f);
            return frost;
        }

        /// <summary>Snowflakes drifting down after the burst, turning slowly as they fade.</summary>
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

        /// <summary>Sparks of the flame thrown up and out, falling and fading before they land.</summary>
        private static ParticleSystem Embers(Transform parent, Material material)
        {
            ParticleSystem embers = OnCall(parent, "Embers", material, 2);
            ParticleSystem.MainModule main = embers.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 0.95f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.1f, 0.18f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.gravityModifier = 1.2f;
            ParticleSystem.RotationOverLifetimeModule spin = embers.rotationOverLifetime;
            spin.enabled = true;
            spin.z = new ParticleSystem.MinMaxCurve(-6f, 6f);
            TavernEffectsBuilder.Fade(embers, 0f, 0.6f);
            return embers;
        }
    }
}
