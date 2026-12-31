using BattleBomb.Presentation.Characters;
using BattleBomb.Presentation.Effects;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace BattleBomb.Editor.Art
{
    /// <summary>
    /// Puts the sword trail (EFFECTS "Weapon trails") on the player prefab: one tileable slash
    /// strip under a panning mask, drawn by <see cref="SlashTrail"/> round the puppet's shoulder. Re-run it when
    /// the strip or the mask is redrawn.
    /// </summary>
    public static class SlashTrailBuilder
    {
        private const string Prefab = "Assets/_BattleBomb/Prefabs/Player.prefab";
        private const string Strip = "Assets/_BattleBomb/Art/effects/melee/AI/melee-slash-strip__ai_v1.png";
        private const string Mask = "Assets/_BattleBomb/Art/effects/melee/AI/melee-slash-mask__ai_v1.png";
        private const string Folder = "Assets/_BattleBomb/Data/Materials/Effects/Melee";
        private const string MaterialPath = Folder + "/SlashTrail.mat";

        [MenuItem("BattleBomb/Art/Rebuild slash trail")]
        private static void Rebuild() => Debug.Log(Build());

        public static string Build()
        {
            AssetDatabase.Refresh();
            Texture2D strip = RoomKitBuilder.ImportTexture(Strip, TextureWrapMode.Repeat);
            Texture2D mask = RoomKitBuilder.ImportTexture(Mask, TextureWrapMode.Repeat);
            if (AssetImporter.GetAtPath(Mask) is TextureImporter maskImporter && maskImporter.sRGBTexture)
            {
                // The mask is a strength, not a colour: read as sRGB its greys would come out darker.
                maskImporter.sRGBTexture = false;
                maskImporter.SaveAndReimport();
                mask = AssetDatabase.LoadAssetAtPath<Texture2D>(Mask);
            }

            RoomKitBuilder.EnsureFolder(Folder);
            Material material = RoomKitBuilder.MaterialAt(MaterialPath, "BattleBomb/SlashTrail");
            material.SetTexture("_BaseMap", strip);
            material.SetTexture("_MaskMap", mask);
            EditorUtility.SetDirty(material);

            PropCardBuilder.Edit(Prefab, player =>
            {
                Transform visual = player.transform.Find("Visual");
                HeroPuppet puppet = visual.GetComponentInChildren<HeroPuppet>(true);
                if (puppet == null)
                {
                    throw new MissingReferenceException("The player has no hero puppet. Run Rebuild hero puppet first.");
                }

                GameObject trail = PropCardBuilder.Fresh(visual, "SlashTrail").gameObject;
                trail.AddComponent<MeshFilter>();
                var renderer = trail.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                renderer.lightProbeUsage = LightProbeUsage.Off;
                renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
                renderer.enabled = false;

                var serialized = new SerializedObject(trail.AddComponent<SlashTrail>());
                serialized.FindProperty("_puppet").objectReferenceValue = puppet;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            });

            AssetDatabase.SaveAssets();
            return $"Slash trail: on the player prefab, {MaterialPath}.";
        }
    }
}
