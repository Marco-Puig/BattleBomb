using BattleBomb.Presentation.Effects;
using BattleBomb.Presentation.World;
using UnityEditor;
using UnityEngine;

namespace BattleBomb.Editor.Art
{
    /// <summary>
    /// Gives the shopkeeper prefab a sale's coins (tavern pilot N11): a "Sales" child of the shop's
    /// root holding the ShopSales its keeper and coins listen to, and the coins' two drawings, face
    /// and edge. It hangs off the root, not Visual, because the prop-card build remakes Visual whole.
    /// </summary>
    public static class SaleCoinsBuilder
    {
        private const string ShopkeeperPath = "Assets/_BattleBomb/Prefabs/Shopkeeper.prefab";
        private const string MaterialFolder = "Assets/_BattleBomb/Data/Materials/Effects/Coins";
        private const string Coins = "Assets/_BattleBomb/Art/effects/coins/AI/";

        [MenuItem("BattleBomb/Art/Rebuild sale coins")]
        private static void Rebuild() => Debug.Log(Build());

        public static string Build()
        {
            AssetDatabase.Refresh();
            RoomKitBuilder.EnsureFolder(MaterialFolder);
            Material face = Drawing("coin", Coins + "coins-coin__ai_v1.png");
            Material edge = Drawing("coin-edge", Coins + "coins-coin-edge__ai_v1.png");

            GameObject root = PrefabUtility.LoadPrefabContents(ShopkeeperPath);
            try
            {
                Transform old = root.transform.Find("Sales");
                if (old != null)
                {
                    Object.DestroyImmediate(old.gameObject);
                }

                var sales = new GameObject("Sales").transform;
                sales.SetParent(root.transform, false);
                sales.gameObject.AddComponent<ShopSales>();
                var coins = new SerializedObject(sales.gameObject.AddComponent<SaleCoins>());
                coins.FindProperty("_faces").objectReferenceValue = Drawn(sales, "Coin Faces", face);
                coins.FindProperty("_edges").objectReferenceValue = Drawn(sales, "Coin Edges", edge);
                coins.ApplyModifiedPropertiesWithoutUndo();

                PrefabUtility.SaveAsPrefabAsset(root, ShopkeeperPath, out bool saved);
                AssetDatabase.SaveAssets();
                return saved ? $"Sale coins -> {ShopkeeperPath}" : $"FAILED to save {ShopkeeperPath}";
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static Material Drawing(string name, string art) =>
            TavernEffectsBuilder.TransparentMaterial(
                $"{MaterialFolder}/{name}.mat", RoomKitBuilder.ImportTexture(art, TextureWrapMode.Clamp));

        /// <summary>A system that never emits: SaleCoins places every coin it draws, each frame, standing on
        /// its bottom edge.</summary>
        private static ParticleSystem Drawn(Transform parent, string name, Material material)
        {
            ParticleSystem system = TavernEffectsBuilder.Emitter(parent, name, material, ParticleSystemRenderMode.Billboard);
            ParticleSystem.MainModule main = system.main;
            main.prewarm = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.scalingMode = ParticleSystemScalingMode.Shape;
            main.startSpeed = 0f;
            main.startSize3D = true;
            main.maxParticles = 64;
            ParticleSystem.EmissionModule emission = system.emission;
            emission.rateOverTime = 0f;
            ParticleSystem.ShapeModule shape = system.shape;
            shape.enabled = false;
            var renderer = system.GetComponent<ParticleSystemRenderer>();
            renderer.sortingOrder = 2;
            renderer.pivot = new Vector3(0f, 0.5f, 0f);
            return system;
        }
    }
}
