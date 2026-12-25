using System.Collections.Generic;
using BattleBomb.Gameplay.Data;
using BattleBomb.Presentation.Characters;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace BattleBomb.Editor.Art
{
    /// <summary>
    /// Builds the hero puppet into the player prefab: blank lit, alpha-clipped cards on a joint
    /// hierarchy, joints where HERO_TEMPLATE §3 puts them, pivots where §4 does, stacked in §6's order a few
    /// millimetres apart. Then lists each hero's drawings on their asset, for the puppet to put on. The capsule
    /// stays as the shadow caster only (D47).
    /// </summary>
    public static class HeroPuppetBuilder
    {
        private const string Prefab = "Assets/_BattleBomb/Prefabs/Player.prefab";
        private const string Sword = "Assets/_BattleBomb/Art/weapons/sword/AI/sword__ai_v1.png";
        private const string KoStar = "Assets/_BattleBomb/Art/effects/feedback/AI/feedback-ko-star__ai_v1.png";
        private const string Materials = "Assets/_BattleBomb/Data/Materials/Hero";

        // The template is drawn at H = 1600 px; the hero stands as tall as the 2-unit capsule.
        private const float Unit = 2f / 1600f;
        private const float LayerStep = 0.004f;

        private static readonly Vector2 Grip = new Vector2(-20f, -80f);

        /// <summary>The drawings' file names in HeroDrawing order.</summary>
        private static readonly string[] Files =
        {
            "head-neutral__ai_v2", "head-attack__ai_v2", "head-hurt__ai_v2", "head-ko__ai_v2",
            "hand-back-open__ai_v1", "hand-back-fist__ai_v1", "hand-back-grip__ai_v1", "torso-default__ai_v1",
            "arm-front-default__ai_v1", "arm-back-default__ai_v1", "hand-front-grip__ai_v1", "leg-front-default__ai_v1",
            "leg-back-default__ai_v1", "back-piece-default__ai_v1",
        };

        [MenuItem("BattleBomb/Art/Rebuild hero puppet")]
        private static void Rebuild() => Debug.Log(Build() + " " + SlashTrailBuilder.Build());

        public static string Build()
        {
            AssetDatabase.Refresh();
            RoomKitBuilder.EnsureFolder(Materials);
            var cards = new List<Renderer>();
            GameObject player = PrefabUtility.LoadPrefabContents(Prefab);
            try
            {
                Transform visual = player.transform.Find("Visual");
                visual.Find("ShadowProxy").GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.ShadowsOnly;

                Transform old = visual.Find("Puppet");
                if (old != null)
                {
                    Object.DestroyImmediate(old.gameObject);
                }

                Transform puppet = Joint(visual, "Puppet", Vector2.zero);
                Transform lean = Joint(puppet, "Lean", Vector2.zero);
                Transform hips = Joint(lean, "Root", new Vector2(0f, 176f));
                Transform neck = Joint(hips, "Neck", new Vector2(0f, 293f));
                Transform armFront = Joint(hips, "ArmFront", new Vector2(150f, 290f));
                Transform wristFront = Joint(armFront, "WristFront", new Vector2(0f, -190f));
                Transform weapon = Joint(wristFront, "Weapon", Grip);
                Transform tip = Joint(weapon, "WeaponTip", new Vector2(0f, 772f));
                Transform armBack = Joint(hips, "ArmBack", new Vector2(-165f, 300f));
                Transform wristBack = Joint(armBack, "WristBack", new Vector2(0f, -190f));
                Transform legFront = Joint(hips, "LegFront", new Vector2(70f, -10f));
                Transform legBack = Joint(hips, "LegBack", new Vector2(-75f, -10f));
                Transform back = Joint(hips, "BackPiece", new Vector2(-60f, 330f));

                Material blank = Washable($"{Materials}/hero.mat", null);
                Vector2 limb = new Vector2(352f, 448f), shoulder = new Vector2(0.504f, 0.667f);
                Vector2 palm = new Vector2(320f, 320f), wrist = new Vector2(0.522f, 0.778f);
                Vector2 stub = new Vector2(320f, 384f), hip = new Vector2(0.394f, 0.573f);
                Renderer freeHand = Card(wristBack, blank, "hand-back", palm, wrist, 2);
                Renderer head = Card(neck, blank, "head", new Vector2(1440f, 1280f), new Vector2(0.534f, 0.142f), 7);
                Renderer torso = Card(hips, blank, "torso", new Vector2(544f, 576f), new Vector2(0.5f, 0.214f), 5);
                Renderer[] body =
                {
                    torso,
                    Card(armFront, blank, "arm-front", limb, shoulder, 8),
                    Card(armBack, blank, "arm-back", limb, shoulder, 1),
                    Card(wristFront, blank, "hand-front", palm, wrist, 10),
                    Card(legFront, blank, "leg-front", stub, hip, 4),
                    Card(legBack, blank, "leg-back", stub, hip, 3),
                    Card(back, blank, "back-piece", new Vector2(512f, 512f), new Vector2(0.588f, 0.871f), 0),
                };
                cards.AddRange(body);
                cards.Add(freeHand);
                cards.Add(head);
                Renderer sword = Card(weapon, Washable($"{Materials}/sword.mat", RoomKitBuilder.ImportTexture(Sword, TextureWrapMode.Clamp)),
                    "sword", new Vector2(512f, 1152f), new Vector2(0.5f, 0.2f), 9);
                cards.Add(sword);

                var rig = new SerializedObject(puppet.gameObject.AddComponent<HeroPuppet>());
                rig.FindProperty("_lean").objectReferenceValue = lean;
                rig.FindProperty("_root").objectReferenceValue = hips;
                rig.FindProperty("_armFront").objectReferenceValue = armFront;
                rig.FindProperty("_armBack").objectReferenceValue = armBack;
                rig.FindProperty("_legFront").objectReferenceValue = legFront;
                rig.FindProperty("_legBack").objectReferenceValue = legBack;
                rig.FindProperty("_weapon").objectReferenceValue = weapon;
                rig.FindProperty("_weaponTip").objectReferenceValue = tip;
                rig.FindProperty("_back").objectReferenceValue = back;
                rig.FindProperty("_head").objectReferenceValue = head;
                rig.FindProperty("_freeHand").objectReferenceValue = freeHand;
                rig.FindProperty("_sword").objectReferenceValue = sword;
                rig.FindProperty("_koStars").objectReferenceValue = KoStars(puppet);
                Fill(rig.FindProperty("_body"), body);
                rig.ApplyModifiedPropertiesWithoutUndo();

                var flash = new SerializedObject(visual.GetComponent<HitFlash>());
                flash.FindProperty("_renderer").objectReferenceValue = torso;
                Fill(flash.FindProperty("_parts"), cards.ToArray());
                flash.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(player, Prefab);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(player);
            }

            string[] heroes = AssetDatabase.FindAssets("t:" + nameof(CharacterDefinition));
            foreach (string guid in heroes)
            {
                List(AssetDatabase.LoadAssetAtPath<CharacterDefinition>(AssetDatabase.GUIDToAssetPath(guid)));
            }

            AssetDatabase.SaveAssets();
            return $"Hero puppet: {cards.Count} cards on the player prefab, and the drawings of {heroes.Length} heroes.";
        }

        private static void List(CharacterDefinition hero)
        {
            string name = hero.name.ToLowerInvariant();
            var drawings = new Object[Files.Length];
            for (int i = 0; i < Files.Length; i++)
            {
                string path = $"Assets/_BattleBomb/Art/heroes/{name}/AI/{name}-{Files[i]}.png";
                bool isMissing = i == (int)HeroDrawing.BackPiece && AssetImporter.GetAtPath(path) == null;
                drawings[i] = isMissing ? null : RoomKitBuilder.ImportTexture(path, TextureWrapMode.Clamp);
            }

            var asset = new SerializedObject(hero);
            Fill(asset.FindProperty("_drawings"), drawings);
            asset.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Three stars on a level ring (D64). Each outlives its lap by a few frames, under the star that takes
        /// its place, so the ring never blinks. Each rocks and never spins: its highlight is drawn in.</summary>
        private static GameObject KoStars(Transform puppet)
        {
            const float Lap = 1.8f;
            ParticleSystem stars = TavernEffectsBuilder.Emitter(puppet, "KoStars", TavernEffectsBuilder.TransparentMaterial(
                $"{Materials}/ko-star.mat", RoomKitBuilder.ImportTexture(KoStar, TextureWrapMode.Clamp)), ParticleSystemRenderMode.Billboard);
            stars.GetComponent<ParticleSystemRenderer>().pivot = new Vector3(0f, 0.04f, 0f);
            ParticleSystem.MainModule main = stars.main;
            main.prewarm = false;
            main.scalingMode = ParticleSystemScalingMode.Local;
            main.duration = Lap;
            main.startLifetime = Lap + 0.06f;
            main.startSpeed = 0f;
            main.startSize = 0.47f;
            ParticleSystem.EmissionModule emission = stars.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 3) });
            ParticleSystem.ShapeModule ring = stars.shape;
            ring.shapeType = ParticleSystemShapeType.Circle;
            ring.arcMode = ParticleSystemShapeMultiModeValue.BurstSpread;
            ring.radius = 0.75f;
            ring.radiusThickness = 0f;
            ring.rotation = new Vector3(90f, 0f, 0f);
            ParticleSystem.VelocityOverLifetimeModule circling = stars.velocityOverLifetime;
            circling.enabled = true;
            circling.orbitalY = Mathf.PI * 2f / Lap;
            ParticleSystem.RotationOverLifetimeModule rocking = stars.rotationOverLifetime;
            rocking.enabled = true;
            rocking.z = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 1f), new Keyframe(0.5f, -1f), new Keyframe(1f, 1f)));
            stars.gameObject.SetActive(false);
            return stars.gameObject;
        }

        private static Transform Joint(Transform parent, string name, Vector2 offsetPx)
        {
            var joint = new GameObject(name).transform;
            joint.SetParent(parent, false);
            joint.localPosition = new Vector3(offsetPx.x * Unit, offsetPx.y * Unit, 0f);
            return joint;
        }

        private static Renderer Card(Transform joint, Material material, string name, Vector2 sizePx, Vector2 pivot, int layer)
        {
            Vector2 size = sizePx * Unit;
            GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = name;
            Object.DestroyImmediate(quad.GetComponent<Collider>());
            quad.transform.SetParent(joint, false);
            quad.transform.localPosition = new Vector3(
                (0.5f - pivot.x) * size.x, (0.5f - pivot.y) * size.y, -layer * LayerStep);
            quad.transform.localScale = new Vector3(size.x, size.y, 1f);
            var renderer = quad.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return renderer;
        }

        private static void Fill(SerializedProperty array, Object[] values)
        {
            array.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
            {
                array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            }
        }

        /// <summary>A part's card material, with emission on so HitFlash can wash a downed hero pale.</summary>
        private static Material Washable(string path, Texture2D texture)
        {
            Material material = PropCardBuilder.CardMaterial(path, texture);
            PropCardBuilder.Washable(material);
            return material;
        }
    }
}
