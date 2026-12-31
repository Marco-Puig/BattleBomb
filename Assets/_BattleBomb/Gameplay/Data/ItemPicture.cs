using System.Collections.Generic;
using BattleBomb.Core.Items;
using UnityEngine;

namespace BattleBomb.Gameplay.Data
{
    /// <summary>
    /// An item's drawing and what its quality does to it. The low ranks are dull, dark and stained, Clean is as drawn, and from there it is
    /// cleaner and richer, with a shine passing over the best. A drawing made for its own ranks says all that itself and has no look.
    /// </summary>
    public readonly struct ItemPicture
    {
        private static readonly int Quality = Shader.PropertyToID("_Quality");
        private static readonly Dictionary<QualityRank, Material> Looks = new Dictionary<QualityRank, Material>();
        private static readonly Dictionary<(Texture, Material), RenderTexture> Worn = new Dictionary<(Texture, Material), RenderTexture>();

        public readonly Sprite Drawing;
        public readonly Material Look;

        internal ItemPicture(Sprite drawing, Material look)
        {
            Drawing = drawing;
            Look = look;
        }

        internal static Material LookOf(QualityRank rank)
        {
            if (!Looks.TryGetValue(rank, out Material look) || look == null)
            {
                look = Looks[rank] = new Material(Resources.Load<Material>("ItemLook")) { name = $"ItemLook {rank}" };
                look.SetFloat(Quality, Mathf.Clamp((rank - QualityRank.Clean) / (float)(QualityRank.Mythical - QualityRank.Clean), -1f, 1f));
            }

            return look;
        }

        /// <summary>The drawing with its look laid on it once, for a card that has a material of its own: a weapon in a hand, which is lit
        /// and flashes. The shine does not pass over it.</summary>
        public Texture Laid()
        {
            Texture2D from = Drawing.texture;
            if (Look == null)
            {
                return from;
            }

            if (!Worn.TryGetValue((from, Look), out RenderTexture laid) || laid == null)
            {
                laid = Worn[(from, Look)] = new RenderTexture(from.width, from.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB)
                {
                    name = $"{from.name} {Look.name}", useMipMap = true, wrapMode = TextureWrapMode.Clamp,
                };
            }

            if (!laid.IsCreated())
            {
                Graphics.Blit(from, laid, Look, 1);
            }

            return laid;
        }
    }
}
