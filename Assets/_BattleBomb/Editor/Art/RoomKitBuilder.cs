using System.IO;
using BattleBomb.Gameplay.World.Markers;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace BattleBomb.Editor.Art
{
    /// <summary>
    /// Builds a room kit prefab from its layout JSON (the tavern pilot, spec 2026-12-03): one
    /// lit, alpha-clipped quad per drawing, plus a tiled floor and the dark it stands in. Re-run it whenever a drawing or
    /// the layout changes; the prefab keeps its GUID, so a placed kit updates in place.
    /// </summary>
    public static class RoomKitBuilder
    {
        public const string TavernLayout = "ArtSource/environments/castle-tavern/layout.json";

        [MenuItem("BattleBomb/Art/Rebuild castle tavern kit")]
        private static void RebuildTavern() => Debug.Log(Build(TavernLayout));

        /// <summary>Builds the kit described at <paramref name="layoutPath"/> (relative to the project folder).</summary>
        public static string Build(string layoutPath)
        {
            string project = Path.GetDirectoryName(Application.dataPath);
            RoomKitLayout layout = RoomKitLayout.Parse(File.ReadAllText(Path.Combine(project, layoutPath)));
            AssetDatabase.Refresh();
            EnsureFolder(layout.MaterialFolder);
            EnsureFolder(Path.GetDirectoryName(layout.PrefabPath).Replace('\\', '/'));

            Scene stage = EditorSceneManager.NewPreviewScene();
            try
            {
                var root = new GameObject(layout.Kit);
                SceneManager.MoveGameObjectToScene(root, stage);

                foreach (RoomKitCard card in layout.Cards)
                {
                    Place(layout, root.transform, card);
                }

                string floorNote = string.Empty;
                if (layout.Floor != null && !string.IsNullOrEmpty(layout.Floor.File))
                {
                    Place(layout, root.transform, layout.Floor);
                    floorNote = " and a floor";
                }

                string surroundNote = string.Empty;
                if (layout.Surround.Any)
                {
                    RoomKitSurround surround = layout.Surround;
                    Material shadow = FlatMaterial(layout, "surround-shadow", surround.Shadow, true);
                    GameObject back = Quad(root.transform, "surround-back", shadow);
                    back.transform.localPosition = new Vector3(surround.CentreX, (surround.Height - surround.Drop) * 0.5f, surround.Back);
                    back.transform.localScale = new Vector3(surround.Width, surround.Height + surround.Drop, 1f);

                    GameObject ground = Quad(root.transform, "surround-ground",
                        FlatMaterial(layout, "surround-ground", surround.Ground, false));
                    ground.transform.localPosition = new Vector3(surround.GroundCentreX, 0.001f, 0f);
                    ground.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    ground.transform.localScale = new Vector3(surround.GroundWidth, surround.Depth, 1f);

                    GameObject front = Quad(root.transform, "surround-front",
                        FlatMaterial(layout, "surround-front", surround.Front, false));
                    front.transform.localPosition = new Vector3(surround.GroundCentreX, -surround.FrontDrop * 0.5f, -surround.Depth * 0.5f);
                    front.transform.localScale = new Vector3(surround.GroundWidth, surround.FrontDrop, 1f);
                    surroundNote = ", a surround";
                }

                foreach (RoomKitEffect effect in layout.Effects)
                {
                    var placed = (GameObject)PrefabUtility.InstantiatePrefab(PrefabOf(effect), stage);
                    placed.transform.SetParent(root.transform, false);
                    placed.transform.localPosition = effect.Position;
                }

                foreach (RoomKitEffect sitter in layout.Seats)
                {
                    GameObject prefab = PrefabOf(sitter);
                    var seat = new GameObject("Seat " + prefab.name);
                    seat.transform.SetParent(root.transform, false);
                    seat.transform.localPosition = sitter.Position;
                    var marker = new SerializedObject(seat.AddComponent<SeatMarker>());
                    marker.FindProperty("_sitter").objectReferenceValue = prefab;
                    marker.ApplyModifiedPropertiesWithoutUndo();
                }

                PrefabUtility.SaveAsPrefabAsset(root, layout.PrefabPath, out bool saved);
                AssetDatabase.SaveAssets();
                return saved
                    ? $"{layout.Kit}: {layout.Cards.Length} cards{floorNote}{surroundNote}, {layout.Effects.Length} effects, {layout.Seats.Length} seats -> {layout.PrefabPath}"
                    : $"{layout.Kit}: FAILED to save {layout.PrefabPath}";
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(stage);
            }
        }

        private static GameObject PrefabOf(RoomKitEffect effect)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(effect.Prefab);
            return prefab != null
                ? prefab
                : throw new FileNotFoundException(
                    $"No prefab at {effect.Prefab}. Build it first, from the BattleBomb/Art menu.", effect.Prefab);
        }

        private static void Place(RoomKitLayout layout, Transform parent, RoomKitCard card)
        {
            // An upright drawing repeats along the room only: its top edge must not borrow its bottom's colour.
            Texture2D texture = ImportTexture($"{layout.ArtFolder}/{card.File}",
                card.Repeats ? TextureWrapMode.Repeat : TextureWrapMode.Clamp,
                card.Repeats && card.Flat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp);
            Vector3 scale = RoomKitLayout.CardScale(card, texture.width, texture.height);
            GameObject quad = Quad(parent, card.Piece, MaterialFor(layout, card.Piece, texture, !card.Repeats,
                RoomKitLayout.CardTiling(card, scale, texture.width, texture.height)));
            quad.transform.localPosition = RoomKitLayout.CardCentre(card, scale);
            quad.transform.localRotation = card.Flat ? Quaternion.Euler(90f, 0f, 0f) : Quaternion.identity;
            quad.transform.localScale = scale;
        }

        internal static Texture2D ImportTexture(string assetPath, TextureWrapMode wrap) => ImportTexture(assetPath, wrap, wrap);

        private static Texture2D ImportTexture(string assetPath, TextureWrapMode across, TextureWrapMode up)
        {
            if (!(AssetImporter.GetAtPath(assetPath) is TextureImporter importer))
            {
                throw new FileNotFoundException(
                    $"No texture at {assetPath}. Run prepare.py --unity first.", assetPath);
            }

            // A drawing keeps its own size: scaled to a power of two, its width and height would no
            // longer give the card its shape.
            if (importer.textureType != TextureImporterType.Default || !importer.alphaIsTransparency ||
                importer.wrapModeU != across || importer.wrapModeV != up || importer.maxTextureSize != 2048 || !importer.mipmapEnabled ||
                importer.npotScale != TextureImporterNPOTScale.None)
            {
                importer.textureType = TextureImporterType.Default;
                importer.alphaIsTransparency = true;
                importer.wrapModeU = across;
                importer.wrapModeV = up;
                importer.maxTextureSize = 2048;
                importer.mipmapEnabled = true;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.sRGBTexture = true;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
        }

        private static Material MaterialFor(RoomKitLayout layout, string name, Texture2D texture, bool cutout, Vector2 tiling)
        {
            string path = $"{layout.MaterialFolder}/{name}.mat";
            Shader shader = Shader.Find(layout.Unlit ? "Universal Render Pipeline/Unlit" : "Universal Render Pipeline/Lit");
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }

            material.shader = shader;
            material.SetTexture("_BaseMap", texture);
            material.SetTextureScale("_BaseMap", tiling);
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_Smoothness", 0f);
            material.SetFloat("_AlphaClip", cutout ? 1f : 0f);
            material.SetFloat("_Cutoff", 0.5f);
            if (cutout)
            {
                material.EnableKeyword("_ALPHATEST_ON");
                material.renderQueue = (int)RenderQueue.AlphaTest;
            }
            else
            {
                material.DisableKeyword("_ALPHATEST_ON");
                material.renderQueue = -1;
            }

            EditorUtility.SetDirty(material);
            return material;
        }

        private static Material FlatMaterial(RoomKitLayout layout, string name, Color colour, bool unlit)
        {
            string path = $"{layout.MaterialFolder}/{name}.mat";
            Shader shader = Shader.Find(unlit ? "Universal Render Pipeline/Unlit" : "Universal Render Pipeline/Lit");
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }

            material.shader = shader;
            material.SetColor("_BaseColor", colour);
            material.SetFloat("_Smoothness", 0f);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static GameObject Quad(Transform parent, string name, Material material)
        {
            GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = name;
            Object.DestroyImmediate(quad.GetComponent<Collider>());
            quad.transform.SetParent(parent, false);
            var renderer = quad.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = true;
            return quad;
        }

        internal static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder))
            {
                return;
            }

            string parent = Path.GetDirectoryName(folder).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
        }
    }
}
