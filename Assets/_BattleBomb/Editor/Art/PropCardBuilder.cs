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
    /// Gives the chest, the tavern's people, and the training dummy their drawings:
    /// lit, alpha-clipped cards standing on the pivots their feel components move. The chest and the
    /// dummy are Art's cut parts on shared canvases, each placed by the canvas point it turns about;
    /// the barkeep and the patrons are hero-template bodies (HERO_TEMPLATE §10) on joints their
    /// NpcLife turns. The old box and capsule stay, as shadow casters only (D47). Re-run it when a
    /// drawing changes.
    /// </summary>
    public static class PropCardBuilder
    {
        private const string Prefabs = "Assets/_BattleBomb/Prefabs";
        private const string Materials = "Assets/_BattleBomb/Data/Materials/Props";
        private const string ChestArt = "Assets/_BattleBomb/Art/props/chest/AI/chest-";
        private const string DummyArt = "Assets/_BattleBomb/Art/props/training-dummy/AI/training-dummy-";
        private const string Barkeep = "castle-barkeep";

        private const float ChestWidth = 1.0f;
        private const float ChestDrawnPixels = 525f;
        private static readonly Vector2 LidHinge = new Vector2(0.5f, 0.523f);

        private const float DummyHeight = 1.9f;
        private const float DummyDrawnPixels = 870f;
        private static readonly Vector2 PostFoot = new Vector2(0.505f, 0.079f);
        private const float StrawHeight = 1.1f;

        // H = 1600 px stands 2 u, as a hero does.
        internal const float BodyPixel = 2f / 1600f;
        // A hidden step behind the bar: seen from the camera, the bar's edge crosses his belly.
        private const float BarkeepStep = 1.12f;
        private static readonly Vector2 ArmPivot = new Vector2(0.504f, 0.667f);
        private static readonly Vector2 HandPivot = new Vector2(0.522f, 0.778f);
        private static readonly Vector2 LegPivot = new Vector2(0.394f, 0.573f);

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
            BuildPatron("castle-patron-1", "CastlePatron1", false);
            BuildPatron("castle-patron-2", "CastlePatron2", true);
            BuildDummy();
            AssetDatabase.SaveAssets();
            return "Prop cards rebuilt: chest, barkeep, two patrons, training dummy.";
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
                // He stands on a hidden step behind the bar, so a capsule shadow from the floor would only
                // land on the counter's lip as a dark blot.
                root.GetComponent<MeshRenderer>().enabled = false;
                Transform visual = Fresh(root.transform, "Visual");
                StandOnTheFloor(visual, root.transform);
                Transform life = Fresh(visual, "Life");
                life.localPosition = new Vector3(0f, BarkeepStep, 0f);
                var barkeep = life.gameObject.AddComponent<NpcLife>();

                // His back arm is drawn last: it polishes in front of him (§10).
                Transform hips = Body(barkeep, Barkeep, true, 11, "hand-back-cloth", "head-neutral", "head-blink", "head-greet", "head-cheer");
                Part(Joint(hips, "BackPiece", new Vector2(-60f, 330f)), Barkeep, "back-piece-default", new Vector2(0.588f, 0.871f), 0);
                Part(Joint(hips, "LegBack", new Vector2(-75f, -10f)), Barkeep, "leg-back-default", LegPivot, 3);
                Part(Joint(hips, "LegFront", new Vector2(70f, -10f)), Barkeep, "leg-front-default", LegPivot, 4);
                Part(Joint(hips, "WaistPiece", new Vector2(20f, 20f)), Barkeep, "waist-piece-default", new Vector2(0.455f, 0.701f), 6);

                var rig = new SerializedObject(barkeep);
                rig.FindProperty("_clothHand").objectReferenceValue = NpcMaterial(Barkeep, "hand-back-cloth");
                rig.FindProperty("_openHand").objectReferenceValue = NpcMaterial(Barkeep, "hand-back-open");
                rig.ApplyModifiedPropertiesWithoutUndo();
            });
        }

        /// <summary>A patron at the table, its root where the feet would be: no legs, the back arm down
        /// behind the torso, and the mug arm at rest, sipping, or raised in a toast.</summary>
        private static void BuildPatron(string skin, string prefab, bool facesLeft)
        {
            TavernEffectsBuilder.SavePrefab($"{Prefabs}/RoomKits/{prefab}.prefab", root =>
            {
                var patron = root.AddComponent<NpcLife>();
                Body(patron, skin, facesLeft, 1, "hand-back-open", "head-neutral", null, null, "head-cheer");

                var life = new SerializedObject(patron);
                float[] mug = { 50f, 165f, 50f, 140f };
                for (int i = 0; i < mug.Length; i++)
                {
                    life.FindProperty("_mugAngles").GetArrayElementAtIndex(i).floatValue = mug[i];
                }

                life.FindProperty("_sway").floatValue = 1.5f;
                life.FindProperty("_polishAngle").floatValue = 0f;
                life.FindProperty("_polishSwing").floatValue = 2f;
                life.FindProperty("_polishSeconds").floatValue = 3.4f;
                life.FindProperty("_blinkSeconds").floatValue = 1.6f;
                life.FindProperty("_blinkGap").vector2Value = new Vector2(5f, 11f);
                life.FindProperty("_cheerSeconds").floatValue = 1.4f;
                life.FindProperty("_armStiffness").floatValue = 90f;
                life.FindProperty("_armDamping").floatValue = 14f;
                life.ApplyModifiedPropertiesWithoutUndo();
            });
        }

        /// <summary>What every body in the tavern shares: a torso, a head and two arms on §3's joints in
        /// §6's layers, the barkeep's mug in the front hand, and the life that moves them. A null face is
        /// one this skin has no drawing for. Returns the hips, for the parts only one of them has.</summary>
        private static Transform Body(NpcLife life, string skin, bool facesLeft, int backArmLayer, string backHand, params string[] faces)
        {
            Transform puppet = Joint(life.transform, "Puppet", Vector2.zero);
            puppet.localScale = new Vector3(facesLeft ? -1f : 1f, 1f, 1f);
            Transform hips = Joint(puppet, "Root", new Vector2(0f, 176f));
            Transform armFront = Joint(hips, "ArmFront", new Vector2(150f, 290f));
            Transform wristFront = Joint(armFront, "WristFront", new Vector2(0f, -190f));
            Transform grip = Joint(wristFront, "Grip", new Vector2(-20f, -80f));
            Transform armBack = Joint(hips, "ArmBack", new Vector2(-165f, 300f));
            Transform wristBack = Joint(armBack, "WristBack", new Vector2(0f, -190f));

            Part(hips, skin, "torso-default", new Vector2(0.5f, 0.214f), 5);
            Renderer head = Part(Joint(hips, "Neck", new Vector2(0f, 368f)), skin, faces[0], new Vector2(0.534f, 0.142f), 7);
            Part(armFront, skin, "arm-front-default", ArmPivot, 8);
            Part(grip, Barkeep, "mug", new Vector2(0.30f, 0.50f), 9);
            Part(wristFront, skin, "hand-front-grip", HandPivot, 10);
            Part(armBack, skin, "arm-back-default", ArmPivot, backArmLayer);
            Renderer hand = Part(wristBack, skin, backHand, HandPivot, backArmLayer + 1);

            var rig = new SerializedObject(life);
            rig.FindProperty("_armFront").objectReferenceValue = armFront;
            rig.FindProperty("_armBack").objectReferenceValue = armBack;
            rig.FindProperty("_mugGrip").objectReferenceValue = grip;
            rig.FindProperty("_head").objectReferenceValue = head;
            rig.FindProperty("_backHand").objectReferenceValue = hand;
            for (int i = 0; i < faces.Length; i++)
            {
                rig.FindProperty("_faces").GetArrayElementAtIndex(i).objectReferenceValue =
                    faces[i] != null ? NpcMaterial(skin, faces[i]) : null;
            }

            rig.ApplyModifiedPropertiesWithoutUndo();
            return hips;
        }

        internal static Transform Joint(Transform parent, string name, Vector2 offsetPx)
        {
            var joint = new GameObject(name).transform;
            joint.SetParent(parent, false);
            joint.localPosition = new Vector3(offsetPx.x * BodyPixel, offsetPx.y * BodyPixel, 0f);
            return joint;
        }

        private static string NpcArt(string skin, string drawing) =>
            $"Assets/_BattleBomb/Art/npcs/{skin}/AI/{skin}-{drawing}__ai_v1.png";

        private static Renderer Part(Transform joint, string skin, string drawing, Vector2 pivot, int layer) =>
            Card(joint, drawing, NpcArt(skin, drawing), BodyPixel, pivot, layer);

        private static Material NpcMaterial(string skin, string drawing)
        {
            string art = NpcArt(skin, drawing);
            return CardMaterial($"{Materials}/{Path.GetFileNameWithoutExtension(art)}.mat",
                RoomKitBuilder.ImportTexture(art, TextureWrapMode.Clamp));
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
                Washable(body.sharedMaterial);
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

        /// <summary>Changes the prefab at <paramref name="path"/> and saves it.</summary>
        internal static void Edit(string path, Action<GameObject> build)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                build(root);
                PrefabUtility.SaveAsPrefabAsset(root, path, out bool saved);
                if (!saved)
                {
                    throw new InvalidOperationException($"Could not save {path}.");
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        /// <summary>An empty child in place of any that had this name.</summary>
        internal static Transform Fresh(Transform parent, string name)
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
            Vector2Int drawn = ArtImport.DrawnSize(texture);
            Material material = CardMaterial($"{Materials}/{Path.GetFileNameWithoutExtension(art)}.mat", texture);
            return Card(parent, name, material, new Vector2(drawn.x * pixel, drawn.y * pixel), pivot, layer);
        }

        internal static Renderer Card(Transform parent, string name, Material material, Vector2 size, Vector2 pivot, int layer)
        {
            GameObject quad = RoomKitBuilder.Quad(parent, name, material);
            quad.transform.localPosition = new Vector3(
                (0.5f - pivot.x) * size.x, (0.5f - pivot.y) * size.y, -layer * LayerStep);
            quad.transform.localScale = new Vector3(size.x, size.y, 1f);
            var renderer = quad.GetComponent<MeshRenderer>();
            // The prop's own shadow caster stands around the card and would shade it.
            renderer.receiveShadows = false;
            return renderer;
        }

        /// <summary>Emission on and black, so an emptied dummy, a downed hero or a dying enemy can be
        /// washed pale. URP keeps the keyword only on a material flagged emissive, and marks a baked one
        /// with black emission as black, so the flag is realtime.</summary>
        internal static void Washable(Material material)
        {
            material.SetColor("_EmissionColor", Color.black);
            material.EnableKeyword("_EMISSION");
            material.globalIlluminationFlags =
                MaterialGlobalIlluminationFlags.RealtimeDirectEmission | MaterialGlobalIlluminationFlags.RealtimeIndirectEmission;
            EditorUtility.SetDirty(material);
        }

        /// <summary>A lit, alpha-clipped material showing one drawing, made or refreshed at <paramref name="path"/>.</summary>
        internal static Material CardMaterial(string path, Texture2D texture)
        {
            Material material = RoomKitBuilder.MaterialAt(path, "Universal Render Pipeline/Lit");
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
