using BattleBomb.Core.Items;
using BattleBomb.Gameplay.Data;
using BattleBomb.Gameplay.World;
using UnityEngine;

namespace BattleBomb.Gameplay.Loot
{
    /// <summary>
    /// A dropped item in the world (D23/D30): spawned at the corpse carrying its generated
    /// <see cref="ItemInstance"/>, tinted by quality, free for whichever player takes it first —
    /// the driver resolves grabs inside the fixed step, so a simultaneous couch dive has one
    /// deterministic winner.
    ///
    /// Its presentation is the loop made legible: it pops out
    /// of the corpse with a small arc instead of appearing, and it glows *from beneath* in its
    /// quality colour — subtle at the bottom of the ladder, a real light source at the top — so
    /// a good drop is readable across the arena without a beam announcing it. What pops is the item's own picture, or a
    /// spinning cube for one that has none. A boss's own item (D23) does not pop: it stands point down where the boss fell.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DropPickup : MonoBehaviour
    {
        /// <summary>Resting height of the token above the ground.</summary>
        private const float RestHeight = 0.35f;

        /// <summary>How much bigger than in a hand a signature item stands. Its point is under the ground, which hides it.</summary>
        private const float SignatureScale = 2.2f;

        /// <summary>How tall a drop's picture is, and how far its middle is above the token's.</summary>
        private const float PictureSize = 1.15f;
        private const float PictureLift = 0.32f;

        /// <summary>How high the pop arcs, and how long it takes to settle.</summary>
        private const float BounceHeight = 0.85f;
        private const float BounceSeconds = 0.45f;

        /// <summary>Light range and brightness at the very bottom and top of D33's ladder.</summary>
        private const float GlowRangeLow = 1.1f;
        private const float GlowRangeHigh = 3.4f;
        private const float GlowIntensityLow = 0.5f;
        private const float GlowIntensityHigh = 5.5f;

        private ItemInstance _item;
        private Transform _token;
        private Vector3 _rest;
        private Vector3 _from;
        private float _age;
        private float _spin;
        private bool _isPicture;

        public ItemInstance Item => _item;

        /// <summary>This drop's id on the wire, unique for the launch.</summary>
        public int NetId { get; private set; }

        public Vector3 Position => _rest;

        /// <summary>A boss's own item, standing where it fell.</summary>
        internal bool IsSignature { get; private set; }

        internal static DropPickup Spawn(Vector3 corpse, in ItemInstance item, int netId = 0, ItemIconLibrary pictures = null)
        {
            // The root never moves: the driver grabs from here, and the HUD projects from here.
            // Only the token child bounces and spins, so the animation is pure decoration.
            var root = new GameObject("Drop");
            root.transform.position = new Vector3(corpse.x, RestHeight, corpse.z);

            Color quality = QualityColors.For(item.Quality);
            float fraction = RankFraction(item.Quality);
            Sprite picture = pictures?.For(item.DefinitionId);
            bool isStanding = picture != null && pictures.IsSignature(item.DefinitionId);
            Transform token = isStanding ? null : Token(root.transform, quality, picture);
            float glowHeight = 0.08f;
            float glowShare = 1f;
            if (isStanding)
            {
                glowHeight = 0.9f;
                glowShare = 0.4f;
                Transform sword = Picture("Signature", root.transform, picture, SignatureScale, 0.25f);
                sword.RotateAround(root.transform.position + Vector3.up * 0.25f, Vector3.forward, 180f);
            }

            // The glow sits *under* the item, so what the player reads is the ground lighting up
            // like a light source.
            var glow = new GameObject("Glow");
            glow.transform.SetParent(root.transform, false);
            glow.transform.localPosition = new Vector3(0f, -RestHeight + glowHeight, 0f);
            var light = glow.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = quality;
            light.range = Mathf.Lerp(GlowRangeLow, GlowRangeHigh, fraction);
            light.intensity = glowShare * Mathf.Lerp(GlowIntensityLow, GlowIntensityHigh, fraction);
            light.shadows = LightShadows.None;

            DropPickup pickup = root.AddComponent<DropPickup>();
            pickup._item = item;
            pickup._rest = root.transform.position;
            pickup._from = new Vector3(corpse.x, corpse.y + 0.2f, corpse.z);
            pickup._token = token;
            pickup._isPicture = picture != null;
            if (token != null)
            {
                token.position = pickup._from;
            }

            pickup.NetId = netId;
            pickup.IsSignature = isStanding;
            return pickup;
        }

        /// <summary>A drawing with its middle this high, whatever its pivot.</summary>
        private static Transform Picture(string name, Transform parent, Sprite drawing, float scale, float height)
        {
            var picture = new GameObject(name).AddComponent<SpriteRenderer>();
            picture.sprite = drawing;
            picture.transform.SetParent(parent, false);
            picture.transform.localScale = Vector3.one * scale;
            picture.transform.localPosition = Vector3.up * height - drawing.bounds.center * scale;
            return picture.transform;
        }

        private static Transform Token(Transform root, Color quality, Sprite picture)
        {
            if (picture != null)
            {
                var held = new GameObject("Token").transform;
                held.SetParent(root, false);
                Picture("Picture", held, picture, PictureSize / Mathf.Max(picture.bounds.size.x, picture.bounds.size.y), PictureLift);
                return held;
            }

            MeshRenderer token = PlainShape.Create(PrimitiveType.Cube, "Token", root, castsShadow: true);
            token.transform.localScale = new Vector3(0.4f, 0.4f, 0.4f);
            token.Tint(quality);
            return token.transform;
        }

        /// <summary>Where this rank sits on the ladder, 0 at the bottom and 1 at the top rung.</summary>
        private static float RankFraction(QualityRank rank) =>
            Mathf.Clamp01((int)rank / (float)(QualityTable.RankCount - 1));

        private void Update()
        {
            if (_token == null)
            {
                return;
            }

            if (!_isPicture)
            {
                _spin += Time.deltaTime * 40f;
                _token.rotation = Quaternion.Euler(45f, 45f + _spin, 0f);
            }

            if (_age >= BounceSeconds)
            {
                _token.position = _rest;
                return;
            }

            // The pop: an arc from the corpse to the resting spot, settling as it lands.
            // Deliberately presentation-only — the simulation grabs from the root the instant
            // the drop exists, so the animation can never cost the player a pickup.
            _age = Mathf.Min(BounceSeconds, _age + Time.deltaTime);
            float t = _age / BounceSeconds;
            Vector3 flat = Vector3.Lerp(_from, _rest, t);
            flat.y += BounceHeight * Mathf.Sin(t * Mathf.PI);
            _token.position = flat;
        }
    }
}
