using BattleBomb.Presentation.Effects;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BattleBomb.Editor.Art
{
    /// <summary>
    /// Builds the hit-impact prefab (tavern pilot N5): the spark drawings as alpha-blended materials
    /// and a debris emitter that only ever bursts. The Gameplay scene holds one instance.
    /// </summary>
    public static class ImpactFxBuilder
    {
        public const string PrefabPath = "Assets/_BattleBomb/Prefabs/Effects/ImpactFx.prefab";
        private const string MaterialFolder = "Assets/_BattleBomb/Data/Materials/Effects/Impact";
        private const string Melee = "Assets/_BattleBomb/Art/effects/melee/AI/";
        private const string Earth = "Assets/_BattleBomb/Art/effects/earth/AI/";

        [MenuItem("BattleBomb/Art/Rebuild impact effects")]
        private static void Rebuild() => Debug.Log(Build());

        public static string Build()
        {
            AssetDatabase.Refresh();
            RoomKitBuilder.EnsureFolder(MaterialFolder);
            Material light = Spark("hit-light", Melee + "melee-hit-light__ai_v1.png");
            Material[] sparks =
            {
                light,
                Spark("hit-heavy", Melee + "melee-hit-heavy__ai_v1.png"),
                Spark("hit-crit", Melee + "melee-hit-crit__ai_v1.png"),
                Spark("dust", Melee + "melee-dust-a__ai_v1.png"),
                light,
            };
            Material pebble = Spark("debris", Earth + "earth-pebble__ai_v1.png");

            Scene stage = EditorSceneManager.NewPreviewScene();
            try
            {
                var root = new GameObject("ImpactFx");
                SceneManager.MoveGameObjectToScene(root, stage);
                ParticleSystem debris = Debris(root.transform, pebble);
                var fx = new SerializedObject(root.AddComponent<ImpactFx>());
                SerializedProperty list = fx.FindProperty("_sparks");
                list.arraySize = sparks.Length;
                for (int i = 0; i < sparks.Length; i++)
                {
                    list.GetArrayElementAtIndex(i).objectReferenceValue = sparks[i];
                }

                fx.FindProperty("_debris").objectReferenceValue = debris;
                fx.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath, out bool saved);
                AssetDatabase.SaveAssets();
                return saved ? $"Impact effects -> {PrefabPath}" : $"FAILED to save {PrefabPath}";
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(stage);
            }
        }

        private static Material Spark(string name, string art) =>
            TavernEffectsBuilder.TransparentMaterial(
                $"{MaterialFolder}/{name}.mat", RoomKitBuilder.ImportTexture(art, TextureWrapMode.Clamp));

        private static ParticleSystem Debris(Transform parent, Material material)
        {
            ParticleSystem system = TavernEffectsBuilder.Emitter(parent, "Debris", material, ParticleSystemRenderMode.Billboard);
            ParticleSystem.MainModule main = system.main;
            main.prewarm = false;
            main.loop = false;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.7f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2f, 4f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.16f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.gravityModifier = 1.4f;
            main.maxParticles = 64;

            ParticleSystem.EmissionModule emission = system.emission;
            emission.rateOverTime = 0f;

            ParticleSystem.ShapeModule shape = system.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 35f;
            shape.radius = 0.05f;
            shape.rotation = new Vector3(-90f, 0f, 0f);

            ParticleSystem.RotationOverLifetimeModule spin = system.rotationOverLifetime;
            spin.enabled = true;
            spin.z = new ParticleSystem.MinMaxCurve(-8f, 8f);
            return system;
        }
    }
}
