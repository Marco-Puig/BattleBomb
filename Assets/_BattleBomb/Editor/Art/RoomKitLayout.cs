using System;
using UnityEngine;

namespace BattleBomb.Editor.Art
{
    /// <summary>
    /// A room kit's layout (the tavern pilot, spec 2026-12-03): which drawing stands where. Read
    /// from JSON by <see cref="RoomKitBuilder"/>. Positions are relative to the kit's root, which
    /// sits at the checkpoint room's centre; +z is away from the camera.
    /// </summary>
    [Serializable]
    public sealed class RoomKitLayout
    {
        [SerializeField] private string _kit;
        [SerializeField] private string _artFolder;
        [SerializeField] private string _materialFolder;
        [SerializeField] private string _prefabPath;
        [SerializeField] private bool _unlit;
        [SerializeField] private RoomKitCard _floor;
        [SerializeField] private RoomKitCard[] _cards = new RoomKitCard[0];
        [SerializeField] private RoomKitEffect[] _effects = new RoomKitEffect[0];
        [SerializeField] private RoomKitEffect[] _seats = new RoomKitEffect[0];
        [SerializeField] private RoomKitSurround _surround = new RoomKitSurround();

        public string Kit => _kit;
        public string ArtFolder => _artFolder;
        public string MaterialFolder => _materialFolder;
        public string PrefabPath => _prefabPath;
        public bool Unlit => _unlit;
        public RoomKitCard Floor => _floor;
        public RoomKitCard[] Cards => _cards ?? new RoomKitCard[0];
        public RoomKitEffect[] Effects => _effects ?? new RoomKitEffect[0];
        public RoomKitEffect[] Seats => _seats ?? new RoomKitEffect[0];
        public RoomKitSurround Surround => _surround ?? new RoomKitSurround();

        public static RoomKitLayout Parse(string json)
        {
            RoomKitLayout layout = JsonUtility.FromJson<RoomKitLayout>(json);
            if (layout == null || string.IsNullOrEmpty(layout._kit))
            {
                throw new ArgumentException("A room kit layout needs a \"_kit\" name.");
            }

            return layout;
        }

        /// <summary>A card is as wide as the layout says. A flat one is as deep as it says too; any other
        /// is as tall as its drawing's shape makes it, or makes one repeat of it.</summary>
        public static Vector3 CardScale(RoomKitCard card, int textureWidth, int textureHeight)
        {
            float drawn = card.Repeats ? card.Tile : card.Width;
            return new Vector3(card.Width, card.Flat ? card.Depth : drawn * textureHeight / textureWidth, 1f);
        }

        /// <summary>A card stands on its bottom edge, so a barrel at bottom 0 sits on the floor; a flat one lies there.</summary>
        public static Vector3 CardCentre(RoomKitCard card, Vector3 scale) =>
            new Vector3(card.X, card.Bottom + (card.Flat ? 0f : scale.y * 0.5f), card.Z);

        /// <summary>How often the drawing repeats across the card: once every <c>_tile</c> world units, if it does.</summary>
        public static Vector2 CardTiling(RoomKitCard card, Vector3 scale, int textureWidth, int textureHeight) =>
            card.Repeats
                ? new Vector2(scale.x / card.Tile, scale.y * textureWidth / (card.Tile * textureHeight))
                : Vector2.one;
    }

    /// <summary>One drawing in the room. With a <c>_depth</c> it lies flat (the floor, a rug); with a
    /// <c>_tile</c> it repeats along its width, and along its depth if it lies flat.</summary>
    [Serializable]
    public sealed class RoomKitCard
    {
        [SerializeField] private string _piece;
        [SerializeField] private string _file;
        [SerializeField] private float _x;
        [SerializeField] private float _bottom;
        [SerializeField] private float _z;
        [SerializeField] private float _width = 1f;
        [SerializeField] private float _depth;
        [SerializeField] private float _tile;

        public string Piece => _piece;
        public string File => _file;
        public float X => _x;
        public float Bottom => _bottom;
        public float Z => _z;
        public float Width => _width;
        public float Depth => _depth;
        public float Tile => _tile;
        public bool Flat => _depth > 0f;
        public bool Repeats => _tile > 0f;
    }

    /// <summary>A living thing in the room: a prefab placed in the kit (the hearth's fire, a candle), or the one
    /// who sits at a seat there (a patron).</summary>
    [Serializable]
    public sealed class RoomKitEffect
    {
        [SerializeField] private string _prefab;
        [SerializeField] private float _x;
        [SerializeField] private float _y;
        [SerializeField] private float _z;

        public string Prefab => _prefab;
        public Vector3 Position => new Vector3(_x, _y, _z);
    }

    /// <summary>The dark the room stands in (tavern pilot T1, frame C's shadowed corners): a backdrop behind every
    /// card, a ground strip just above the stage's ground and a face down its front edge, so nothing past the
    /// drawn room shows the bare stage. Spans <c>_left</c>..<c>_right</c> along the room; none when they meet. Its ground
    /// stops at <c>_groundRight</c> when that comes first: past the stage's exit the ground is the next stage's.</summary>
    [Serializable]
    public sealed class RoomKitSurround
    {
        [SerializeField] private float _left;
        [SerializeField] private float _right;
        [SerializeField] private float _groundRight = float.MaxValue;
        [SerializeField] private float _back = 4.5f;
        [SerializeField] private float _height = 30f;
        [SerializeField] private float _depth = 9f;
        [SerializeField] private float _drop = 1f;
        [SerializeField] private float _frontDrop = 1f;
        [SerializeField] private string _shadow = "#2E2242";
        [SerializeField] private string _ground = "#3A2D52";
        [SerializeField] private string _front = "#240F3F";

        public bool Any => _right > _left;
        public float Width => _right - _left;
        public float CentreX => (_left + _right) * 0.5f;
        public float GroundWidth => Mathf.Min(_right, _groundRight) - _left;
        public float GroundCentreX => (_left + Mathf.Min(_right, _groundRight)) * 0.5f;
        public float Back => _back;
        public float Height => _height;
        public float Depth => _depth;
        public float Drop => _drop;
        public float FrontDrop => _frontDrop;
        public Color Shadow => Colour(_shadow);
        public Color Ground => Colour(_ground);
        public Color Front => Colour(_front);

        private static Color Colour(string html) =>
            ColorUtility.TryParseHtmlString(html, out Color colour) ? colour : Color.black;
    }
}
