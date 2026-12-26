using BattleBomb.Core.Items;
using BattleBomb.Gameplay.Data;
using BattleBomb.Gameplay.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace BattleBomb.Gameplay.Loot
{
    /// <summary>
    /// A dropped item in the world (D23/D30): spawned at the corpse carrying its generated
    /// <see cref="ItemInstance"/>, tinted by quality, free for whichever player takes it first —
    /// the driver resolves grabs inside the fixed step, so a simultaneous couch dive has one
    /// deterministic winner.
    ///
    /// Its presentation is the loop made legible: it pops out
    /// of the corpse with a small arc instead of appearing. What pops is the item's own picture on a plate rimmed in its quality
    /// colour, bigger the better it is, or a spinning cube for one that has none. A boss's own item (D23) does not pop: it stands point down where the boss fell.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DropPickup : MonoBehaviour
    {
        /// <summary>Resting height of the token above the ground.</summary>
        private const float RestHeight = 0.35f;

        /// <summary>How much bigger than in a hand a signature item stands. Its point is under the ground, which hides it.</summary>
        private const float SignatureScale = 2.2f;

        /// <summary>How tall a drop's picture is, and how far its middle is above the token's.</summary>
        private const float PictureSize = 0.8f;
        private const float PictureLift = 0.3f;

        /// <summary>The plate's side at the very bottom and top of D33's ladder.</summary>
        private const float PlateLow = 0.95f;
        private const float PlateHigh = 1.3f;

        /// <summary>How high the pop arcs, and how long it takes to settle.</summary>
        private const float BounceHeight = 0.85f;
        private const float BounceSeconds = 0.45f;

        /// <summary>The square with the quality's letter on it, in the plate's top left corner.</summary>
        private const float MarkSize = 0.28f;

        private static Sprite _plate;
        private static Sprite _square;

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

            Sprite picture = pictures?.For(item.DefinitionId);
            bool isStanding = picture != null && pictures.IsSignature(item.DefinitionId);
            Transform token = isStanding ? null : Token(root.transform, item.Quality, picture);
            if (isStanding)
            {
                Transform sword = Picture("Signature", root.transform, picture, SignatureScale, 0.25f);
                sword.RotateAround(root.transform.position + Vector3.up * 0.25f, Vector3.forward, 180f);
            }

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

        private static Transform Token(Transform root, QualityRank quality, Sprite picture)
        {
            if (picture != null)
            {
                var held = new GameObject("Token", typeof(SortingGroup)).transform;
                held.SetParent(root, false);
                held.rotation = Camera.main != null ? Camera.main.transform.rotation : Quaternion.identity;
                Transform plate = Picture("Plate", held, Plate(), Mathf.Lerp(PlateLow, PlateHigh, RankFraction(quality)), PictureLift);
                plate.GetComponent<SpriteRenderer>().color = QualityColors.For(quality);
                if (quality != QualityRank.Nothing)
                {
                    Mark(plate, quality);
                }

                Picture("Picture", held, picture, PictureSize / Mathf.Max(picture.bounds.size.x, picture.bounds.size.y), PictureLift)
                    .GetComponent<SpriteRenderer>().sortingOrder = 1;
                return held;
            }

            MeshRenderer token = PlainShape.Create(PrimitiveType.Cube, "Token", root, castsShadow: true);
            token.transform.localScale = new Vector3(0.4f, 0.4f, 0.4f);
            token.Tint(QualityColors.For(quality));
            return token.transform;
        }

        /// <summary>The letter that says the quality without its colour, as on an item's cell in the sack.</summary>
        private static void Mark(Transform plate, QualityRank quality)
        {
            _square = _square != null ? _square : Sprite.Create(Texture2D.whiteTexture, new Rect(0f, 0f, 4f, 4f), Vector2.one * 0.5f, 4f);
            Transform square = Picture("Quality", plate, _square, MarkSize, 0f);
            square.localPosition = new Vector3(MarkSize * 0.5f - 0.5f, 0.5f - MarkSize * 0.5f);
            var back = square.GetComponent<SpriteRenderer>();
            back.color = QualityColors.For(quality);
            back.sortingOrder = 1;
            var letter = new GameObject("Letter").AddComponent<TextMesh>();
            letter.transform.SetParent(square, false);
            letter.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var ink = letter.GetComponent<MeshRenderer>();
            ink.sharedMaterial = back.sharedMaterial;
            var glyphs = new MaterialPropertyBlock();
            glyphs.SetTexture("_MainTex", letter.font.material.mainTexture);
            ink.SetPropertyBlock(glyphs);
            ink.sortingOrder = 2;
            letter.text = QualityColors.MarkFor(quality);
            letter.fontSize = 64;
            letter.characterSize = 0.13f;
            letter.fontStyle = FontStyle.Bold;
            letter.anchor = TextAnchor.MiddleCenter;
            letter.color = Color.black;
        }

        /// <summary>One unit square: a dark line, a white rim for the quality to tint, and dark inside, like an item's cell in the sack.</summary>
        private static Sprite Plate()
        {
            const int Side = 128;
            const float Corner = 24f;
            if (_plate != null)
            {
                return _plate;
            }

            var dark = new Color(0.12f, 0.1f, 0.16f);
            var texture = new Texture2D(Side, Side, TextureFormat.RGBA32, mipChain: true) { name = "Drop Plate", wrapMode = TextureWrapMode.Clamp };
            for (int i = 0; i < Side * Side; i++)
            {
                var past = new Vector2(Mathf.Abs(i % Side - Side * 0.5f + 0.5f), Mathf.Abs(i / Side - Side * 0.5f + 0.5f)) - Vector2.one * (Side * 0.5f - Corner);
                float depth = Corner - Vector2.Max(past, Vector2.zero).magnitude;
                Color shade = Color.Lerp(dark, Color.white, Mathf.Clamp01(depth - 4f) * Mathf.Clamp01(13f - depth));
                shade.a = Mathf.Clamp01(depth);
                texture.SetPixel(i % Side, i / Side, shade);
            }

            texture.Apply();
            return _plate = Sprite.Create(texture, new Rect(0f, 0f, Side, Side), Vector2.one * 0.5f, Side);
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
