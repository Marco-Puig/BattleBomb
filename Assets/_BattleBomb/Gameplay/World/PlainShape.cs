using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace BattleBomb.Gameplay.World
{
    /// <summary>
    /// The one way play makes a cube, a ball or a card. Unity's own shapes come with a material only the editor has, and a build
    /// draws them bright pink; these wear one that is in the build. Nothing bumps into them.
    /// </summary>
    public static class PlainShape
    {
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly Dictionary<float, Sprite> Discs = new Dictionary<float, Sprite>();
        private static Material _plain;
        private static MaterialPropertyBlock _tint;

        public static MeshRenderer Create(PrimitiveType shape, string name, Transform parent, bool castsShadow = false)
        {
            GameObject made = GameObject.CreatePrimitive(shape);
            made.name = name;
            Object.Destroy(made.GetComponent<Collider>());
            made.transform.SetParent(parent, false);
            MeshRenderer renderer = made.GetComponent<MeshRenderer>();
            _plain = _plain != null ? _plain : Resources.Load<Material>("PlainShape");
            renderer.sharedMaterial = _plain;
            renderer.shadowCastingMode = castsShadow ? ShadowCastingMode.On : ShadowCastingMode.Off;
            return renderer;
        }

        /// <summary>A round one lying on the ground a unit across: a soft-edged disc, or a ring with this share of it cut out.</summary>
        public static SpriteRenderer Disc(string name, Transform parent, float hole, Color color)
        {
            const int Side = 128;
            if (!Discs.TryGetValue(hole, out Sprite round) || round == null)
            {
                var texture = new Texture2D(Side, Side, TextureFormat.RGBA32, mipChain: true) { name = name, wrapMode = TextureWrapMode.Clamp };
                for (int i = 0; i < Side * Side; i++)
                {
                    float reach = new Vector2(i % Side - Side * 0.5f + 0.5f, i / Side - Side * 0.5f + 0.5f).magnitude / (Side * 0.5f);
                    texture.SetPixel(i % Side, i / Side, new Color(1f, 1f, 1f, Mathf.Clamp01((1f - reach) * 8f) * (hole > 0f ? Mathf.Clamp01((reach - hole) * 16f) : 1f)));
                }

                texture.Apply();
                round = Discs[hole] = Sprite.Create(texture, new Rect(0f, 0f, Side, Side), Vector2.one * 0.5f, Side);
            }

            SpriteRenderer disc = new GameObject(name).AddComponent<SpriteRenderer>();
            disc.sprite = round;
            disc.color = color;
            disc.transform.SetParent(parent, false);
            disc.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            return disc;
        }

        public static void Tint(this MeshRenderer shape, Color color)
        {
            _tint ??= new MaterialPropertyBlock();
            _tint.SetColor(BaseColor, color);
            shape.SetPropertyBlock(_tint);
        }
    }
}
