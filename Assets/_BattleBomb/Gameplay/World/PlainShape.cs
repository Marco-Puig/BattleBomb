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

        public static void Tint(this MeshRenderer shape, Color color)
        {
            _tint ??= new MaterialPropertyBlock();
            _tint.SetColor(BaseColor, color);
            shape.SetPropertyBlock(_tint);
        }
    }
}
