using System.Collections.Generic;
using BattleBomb.Presentation.Characters;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace BattleBomb.Editor.Art
{
    /// <summary>
    /// Builds the hero puppet into the player prefab: the template's cut-out parts
    /// (HERO_TEMPLATE) as lit, alpha-clipped cards on a joint hierarchy, joints where §3 puts them,
    /// pivots where §4 does, stacked in §6's order a few millimetres apart. The capsule stays as the
    /// shadow caster only (D47). Re-run it when a part's drawing changes.
    /// </summary>
    public static class HeroPuppetBuilder
    {
        private const string Prefab = "Assets/_BattleBomb/Prefabs/Player.prefab";
        private const string Parts = "Assets/_BattleBomb/Art/rig/hero-template/AI/hero-template-";
        private const string Sword = "Assets/_BattleBomb/Art/weapons/sword/AI/sword__ai_v1.png";
        private const string KoStar = "Assets/_BattleBomb/Art/effects/feedback/AI/feedback-ko-star__ai_v1.png";
        private const string Materials = "Assets/_BattleBomb/Data/Materials/Hero";

        // The template is drawn at H = 1600 px; the hero stands as tall as the 2-unit capsule.
        private const float Unit = 2f / 1600f;
        private const float LayerStep = 0.004f;

        private static readonly Vector2 Grip = new Vector2(-20f, -80f);

        [MenuItem("BattleBomb/Art/Rebuild hero puppet")]
        private static void Rebuild() => Debug.Log(Build());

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

                cards.Add(Part(armBack, "arm-back-default", new Vector2(352f, 448f), new Vector2(0.504f, 0.667f), 1));
                Renderer freeHand = Part(wristBack, "hand-back-open", new Vector2(320f, 320f), new Vector2(0.522f, 0.778f), 2);
                cards.Add(freeHand);
                cards.Add(Part(legBack, "leg-back-default", new Vector2(320f, 384f), new Vector2(0.394f, 0.573f), 3));
                cards.Add(Part(legFront, "leg-front-default", new Vector2(320f, 384f), new Vector2(0.394f, 0.573f), 4));
                Renderer torso = Part(hips, "torso-default", new Vector2(544f, 576f), new Vector2(0.5f, 0.214f), 5);
                Renderer head = Part(neck, "head-neutral", new Vector2(1440f, 1280f), new Vector2(0.534f, 0.142f), 7);
                cards.Add(head);
                cards.Add(Part(armFront, "arm-front-default", new Vector2(352f, 448f), new Vector2(0.504f, 0.667f), 8));
                cards.Add(Card(weapon, Sword, "sword", new Vector2(512f, 1152f), new Vector2(0.5f, 0.2f), 9));
                cards.Add(Part(wristFront, "hand-front-grip", new Vector2(320f, 320f), new Vector2(0.522f, 0.778f), 10));

                var rig = new SerializedObject(puppet.gameObject.AddComponent<HeroPuppet>());
                rig.FindProperty("_lean").objectReferenceValue = lean;
                rig.FindProperty("_root").objectReferenceValue = hips;
                rig.FindProperty("_armFront").objectReferenceValue = armFront;
                rig.FindProperty("_armBack").objectReferenceValue = armBack;
                rig.FindProperty("_legFront").objectReferenceValue = legFront;
                rig.FindProperty("_legBack").objectReferenceValue = legBack;
                rig.FindProperty("_weapon").objectReferenceValue = weapon;
                rig.FindProperty("_weaponTip").objectReferenceValue = tip;
                rig.FindProperty("_head").objectReferenceValue = head;
                rig.FindProperty("_freeHand").objectReferenceValue = freeHand;
                rig.FindProperty("_koStars").objectReferenceValue = KoStars(puppet);
                Fill(rig.FindProperty("_heads"), "head-neutral", "head-attack", "head-hurt", "head-ko");
                Fill(rig.FindProperty("_freeHands"), "hand-back-open", "hand-back-fist", "hand-back-grip");
                rig.ApplyModifiedPropertiesWithoutUndo();

                var flash = new SerializedObject(visual.GetComponent<HitFlash>());
                flash.FindProperty("_renderer").objectReferenceValue = torso;
                SerializedProperty parts = flash.FindProperty("_parts");
                parts.arraySize = cards.Count;
                for (int i = 0; i < cards.Count; i++)
                {
                    parts.GetArrayElementAtIndex(i).objectReferenceValue = cards[i];
                }

                flash.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(player, Prefab);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(player);
            }

            AssetDatabase.SaveAssets();
            return $"Hero puppet: {cards.Count + 1} cards on the player prefab.";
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

        private static string Drawing(string part) => $"{Parts}{part}__ai_{(part.StartsWith("head-") ? "v2" : "v1")}.png";

        private static Renderer Part(Transform joint, string drawing, Vector2 canvasPx, Vector2 pivot, int layer) =>
            Card(joint, Drawing(drawing), "hero-" + drawing, canvasPx, pivot, layer);

        private static Renderer Card(Transform joint, string art, string materialName, Vector2 sizePx, Vector2 pivot, int layer)
        {
            Texture2D texture = RoomKitBuilder.ImportTexture(art, TextureWrapMode.Clamp);
            Vector2 size = sizePx * Unit;
            GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = materialName;
            Object.DestroyImmediate(quad.GetComponent<Collider>());
            quad.transform.SetParent(joint, false);
            quad.transform.localPosition = new Vector3(
                (0.5f - pivot.x) * size.x, (0.5f - pivot.y) * size.y, -layer * LayerStep);
            quad.transform.localScale = new Vector3(size.x, size.y, 1f);
            var renderer = quad.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = Washable($"{Materials}/{materialName}.mat", texture);
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return renderer;
        }

        private static void Fill(SerializedProperty array, params string[] drawings)
        {
            array.arraySize = drawings.Length;
            for (int i = 0; i < drawings.Length; i++)
            {
                Texture2D texture = RoomKitBuilder.ImportTexture(Drawing(drawings[i]), TextureWrapMode.Clamp);
                array.GetArrayElementAtIndex(i).objectReferenceValue = Washable($"{Materials}/hero-{drawings[i]}.mat", texture);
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
