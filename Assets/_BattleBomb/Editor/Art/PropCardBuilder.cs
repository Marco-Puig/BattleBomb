using System;
using System.IO;
using BattleBomb.Presentation.Characters;
using BattleBomb.Presentation.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace BattleBomb.Editor.Art
{
    /// <summary>
    /// Gives the chest, the barkeep, and the training dummy their drawings (tavern pilot N3): lit,
    /// alpha-clipped cards standing on the pivots their feel components move. The chest and the dummy
    /// are Art's cut parts on shared canvases, each placed by the canvas point it turns about; the
    /// barkeep is still the frame cut until his parts are rigged. The old box and capsule stay, as
    /// shadow casters only (D47). Re-run it when a drawing changes.
    /// </summary>
    public static class PropCardBuilder
    {
        private const string Prefabs = "Assets/_BattleBomb/Prefabs";
        private const string Materials = "Assets/_BattleBomb/Data/Materials/Props";
        private const string ChestArt = "Assets/_BattleBomb/Art/props/chest/AI/chest-";
        private const string DummyArt = "Assets/_BattleBomb/Art/props/training-dummy/AI/training-dummy-";
        private const string BarkeepArt = "Assets/_BattleBomb/Art/npcs/castle-barkeep/AI/castle-barkeep-framecut__ai_v0.png";

        private const float ChestWidth = 1.0f;
        private const float ChestDrawnPixels = 525f;
        private static readonly Vector2 LidHinge = new Vector2(0.5f, 0.523f);

        private const float DummyHeight = 1.9f;
        private const float DummyDrawnPixels = 870f;
        private static readonly Vector2 PostFoot = new Vector2(0.505f, 0.079f);
        private const float StrawHeight = 1.1f;

        private const float BarkeepWidth = 1.1f;
        private const float BarkeepWaist = 1.36f;

        private const float LayerStep = 0.004f;
        private static readonly Vector2 BottomCentre = new Vector2(0.5f, 0f);

        [MenuItem("BattleBomb/Art/Rebuild prop cards")]
        private static void Rebuild() => Debug.Log(Build());

        public static string Build()
        {
            AssetDatabase.Refresh();
            RoomKitBuilder.EnsureFolder(Materials);
            BuildChest();
            BuildBarkeep();
            BuildDummy();
            AssetDatabase.SaveAssets();
            return "Prop cards rebuilt: chest, barkeep, training dummy.";
        }

        private static void BuildChest()
        {
            Edit($"{Prefabs}/Chest.prefab", root =>
            {
                ShadowsOnly(root.GetComponent<MeshRenderer>());
                Transform visual = Fresh(root.transform, "Visual");
                StandOnTheFloor(visual, root.transform);
                Transform pop = Fresh(visual, "Pop");
                var chest = pop.gameObject.AddComponent<ChestPop>();

                float pixel = ChestWidth / ChestDrawnPixels;
                Card(pop, "Base", ChestArt + "base__ai_v1.png", pixel, BottomCentre, 1);
                Renderer closed = Card(pop, "LidClosed", ChestArt + "lid-closed__ai_v1.png", pixel, BottomCentre, 2);
                Card(pop, "Lock", ChestArt + "lock__ai_v1.png", pixel, BottomCentre, 3);

                Transform hinge = Fresh(pop, "Hinge");
                Renderer open = Card(hinge, "LidOpen", ChestArt + "lid-open__ai_v1.png", pixel, LidHinge, 0);
                Vector2 canvas = open.transform.localScale;
                hinge.localPosition = new Vector3((LidHinge.x - 0.5f) * canvas.x, LidHinge.y * canvas.y, 0f);
                open.enabled = false;

                var lids = new SerializedObject(chest);
                lids.FindProperty("_hinge").objectReferenceValue = hinge;
                lids.FindProperty("_openLid").objectReferenceValue = open;
                lids.FindProperty("_closedLid").objectReferenceValue = closed;
                lids.ApplyModifiedPropertiesWithoutUndo();
            });
        }

        private static void BuildBarkeep()
        {
            Edit($"{Prefabs}/Shopkeeper.prefab", root =>
            {
                ShadowsOnly(root.GetComponent<MeshRenderer>());
                Transform visual = Fresh(root.transform, "Visual");
                StandOnTheFloor(visual, root.transform);
                Transform life = Fresh(visual, "Life");
                life.localPosition = new Vector3(0f, BarkeepWaist, 0f);
                life.gameObject.AddComponent<BarkeepLife>();
                float pixel = BarkeepWidth / RoomKitBuilder.ImportTexture(BarkeepArt, TextureWrapMode.Clamp).width;
                Card(life, "Card", BarkeepArt, pixel, BottomCentre, 0);
            });
        }

        private static void BuildDummy()
        {
            Edit($"{Prefabs}/Dummy.prefab", root =>
            {
                Transform visual = root.transform.Find("Visual");
                ShadowsOnly(visual.Find("ShadowProxy").GetComponent<MeshRenderer>());

                float pixel = DummyHeight / DummyDrawnPixels;
                Transform stand = Fresh(visual, "Stand");
                Renderer standCard = Card(stand, "Card", DummyArt + "stand__ai_v1.png", pixel, BottomCentre, 1);

                Transform rock = Fresh(visual, "Rock");
                var dummy = rock.gameObject.AddComponent<DummyRock>();
                Renderer body = Card(rock, "Body", DummyArt + "body__ai_v1.png", pixel, PostFoot, 0);
                Vector2 canvas = standCard.transform.localScale;
                rock.localPosition = new Vector3((PostFoot.x - 0.5f) * canvas.x, PostFoot.y * canvas.y, 0f);

                Transform straw = Fresh(visual, "Straw");
                straw.localPosition = new Vector3(0f, StrawHeight, -0.05f);
                var rocks = new SerializedObject(dummy);
                SerializedProperty bits = rocks.FindProperty("_straw");
                string[] letters = { "a", "b", "c" };
                bits.arraySize = letters.Length;
                for (int i = 0; i < letters.Length; i++)
                {
                    bits.GetArrayElementAtIndex(i).objectReferenceValue = Straw(straw, letters[i]);
                }

                rocks.ApplyModifiedPropertiesWithoutUndo();

                var flash = new SerializedObject(visual.GetComponent<HitFlash>());
                flash.FindProperty("_renderer").objectReferenceValue = body;
                flash.ApplyModifiedPropertiesWithoutUndo();
            });
        }

        /// <summary>A burst-only emitter of one straw drawing, lit like the dummy it flies off.</summary>
        private static ParticleSystem Straw(Transform parent, string letter)
        {
            string name = $"straw-{letter}";
            Texture2D texture = RoomKitBuilder.ImportTexture($"{DummyArt}{name}__ai_v1.png", TextureWrapMode.Clamp);
            Material material = CardMaterial($"{Materials}/training-dummy-{name}.mat", texture);
            ParticleSystem system = TavernEffectsBuilder.Emitter(parent, name, material, ParticleSystemRenderMode.Billboard);
            ParticleSystem.MainModule main = system.main;
            main.prewarm = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.55f, 0.75f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.24f, 0.34f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.gravityModifier = 1f;
            main.maxParticles = 16;

            ParticleSystem.EmissionModule emission = system.emission;
            emission.rateOverTime = 0f;
            ParticleSystem.ShapeModule shape = system.shape;
            shape.enabled = false;

            ParticleSystem.RotationOverLifetimeModule spin = system.rotationOverLifetime;
            spin.enabled = true;
            spin.z = new ParticleSystem.MinMaxCurve(-8f, 8f);
            ParticleSystem.SizeOverLifetimeModule size = system.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 1f), new Keyframe(0.7f, 1f), new Keyframe(1f, 0f)));
            return system;
        }

        private static void Edit(string path, Action<GameObject> build)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                build(root);
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static Transform Fresh(Transform parent, string name)
        {
            Transform old = parent.Find(name);
            if (old != null)
            {
                UnityEngine.Object.DestroyImmediate(old.gameObject);
            }

            var child = new GameObject(name).transform;
            child.SetParent(parent, false);
            return child;
        }

        /// <summary>The chest and shopkeeper roots are scaled boxes lifted to stand on the floor; undoing
        /// both puts the visual's origin on the floor, in world units.</summary>
        private static void StandOnTheFloor(Transform visual, Transform root)
        {
            Vector3 s = root.localScale;
            visual.localScale = new Vector3(1f / s.x, 1f / s.y, 1f / s.z);
            visual.localPosition = new Vector3(0f, -root.localPosition.y / s.y, 0f);
        }

        private static void ShadowsOnly(Renderer renderer) => renderer.shadowCastingMode = ShadowCastingMode.ShadowsOnly;

        /// <summary>One drawing on a quad the size of its whole canvas, placed so the canvas point
        /// <paramref name="pivot"/> (fractions from its bottom-left) sits on the parent's origin, and
        /// <paramref name="layer"/> steps toward the camera.</summary>
        private static Renderer Card(Transform parent, string name, string art, float pixel, Vector2 pivot, int layer)
        {
            Texture2D texture = RoomKitBuilder.ImportTexture(art, TextureWrapMode.Clamp);
            var scale = new Vector3(texture.width * pixel, texture.height * pixel, 1f);
            GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = name;
            UnityEngine.Object.DestroyImmediate(quad.GetComponent<Collider>());
            quad.transform.SetParent(parent, false);
            quad.transform.localPosition = new Vector3(
                (0.5f - pivot.x) * scale.x, (0.5f - pivot.y) * scale.y, -layer * LayerStep);
            quad.transform.localScale = scale;
            var renderer = quad.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = CardMaterial($"{Materials}/{Path.GetFileNameWithoutExtension(art)}.mat", texture);
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            // The prop's own shadow caster stands around the card and would shade it.
            renderer.receiveShadows = false;
            return renderer;
        }

        /// <summary>A lit, alpha-clipped material showing one drawing, made or refreshed at <paramref name="path"/>.</summary>
        internal static Material CardMaterial(string path, Texture2D texture)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }

            material.shader = shader;
            material.SetTexture("_BaseMap", texture);
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_Smoothness", 0f);
            material.SetFloat("_AlphaClip", 1f);
            material.SetFloat("_Cutoff", 0.5f);
            material.EnableKeyword("_ALPHATEST_ON");
            material.SetFloat("_ReceiveShadows", 0f);
            material.EnableKeyword("_RECEIVE_SHADOWS_OFF");
            material.renderQueue = (int)RenderQueue.AlphaTest;
            EditorUtility.SetDirty(material);
            return material;
        }
    }
}
