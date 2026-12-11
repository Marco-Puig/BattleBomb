using BattleBomb.Gameplay.Data;
using BattleBomb.Presentation.Effects;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BattleBomb.Editor.Art
{
    /// <summary>
    /// Builds Fire's signature line (tavern pilot N7): flame beds and tongues that erupt along the
    /// line, and embers that spray out and fall. Every system only ever emits when told, in world
    /// space, so one instance under the Gameplay scene's cast tells draws every caster's line.
    /// </summary>
    public static class CastFxBuilder
    {
        public const string FireLinePath = "Assets/_BattleBomb/Prefabs/Effects/FireLine.prefab";
        private const string MaterialFolder = "Assets/_BattleBomb/Data/Materials/Effects/Cast";
        private const string Fire = "Assets/_BattleBomb/Art/effects/fire/AI/";
        private const string FireElement = "Assets/_BattleBomb/Data/Elements/Fire.asset";

        [MenuItem("BattleBomb/Art/Rebuild cast effects")]
        private static void Rebuild() => Debug.Log(Build());

        public static string Build()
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
                return saved ? $"Cast effects -> {FireLinePath}" : $"FAILED to save {FireLinePath}";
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
