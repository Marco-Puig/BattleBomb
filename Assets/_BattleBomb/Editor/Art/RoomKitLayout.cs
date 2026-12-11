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
        [SerializeField] private RoomKitFloor _floor;
        [SerializeField] private RoomKitCard[] _cards = new RoomKitCard[0];
        [SerializeField] private RoomKitEffect[] _effects = new RoomKitEffect[0];
        [SerializeField] private RoomKitSurround _surround = new RoomKitSurround();

        public string Kit => _kit;
        public string ArtFolder => _artFolder;
        public string MaterialFolder => _materialFolder;
        public string PrefabPath => _prefabPath;
        public bool Unlit => _unlit;
        public RoomKitFloor Floor => _floor;
        public RoomKitCard[] Cards => _cards ?? new RoomKitCard[0];
        public RoomKitEffect[] Effects => _effects ?? new RoomKitEffect[0];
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

        /// <summary>A card is as wide as the layout says and as tall as its drawing's shape makes it.</summary>
        public static Vector3 CardScale(float width, int textureWidth, int textureHeight) =>
            new Vector3(width, width * textureHeight / (float)textureWidth, 1f);

        /// <summary>A card stands on its bottom edge, so a barrel at bottom 0 sits on the floor.</summary>
        public static Vector3 CardCentre(RoomKitCard card, Vector3 scale) =>
            new Vector3(card.X, card.Bottom + scale.y * 0.5f, card.Z);

        /// <summary>The floor texture repeats once every <c>_tile</c> world units each way.</summary>
        public static Vector2 FloorTiling(RoomKitFloor floor) =>
            new Vector2(floor.Width / floor.Tile, floor.Depth / floor.Tile);
    }

    [Serializable]
    public sealed class RoomKitCard
    {
        [SerializeField] private string _piece;
        [SerializeField] private string _file;
        [SerializeField] private float _x;
        [SerializeField] private float _bottom;
        [SerializeField] private float _z;
        [SerializeField] private float _width = 1f;

        public string Piece => _piece;
        public string File => _file;
        public float X => _x;
        public float Bottom => _bottom;
        public float Z => _z;
        public float Width => _width;
    }

    [Serializable]
    public sealed class RoomKitFloor
    {
        [SerializeField] private string _file;
        [SerializeField] private float _width = 10f;
        [SerializeField] private float _depth = 6f;
        [SerializeField] private float _x;
        [SerializeField] private float _z;
        [SerializeField] private float _tile = 2.5f;

        public string File => _file;
        public float Width => _width;
        public float Depth => _depth;
        public float X => _x;
        public float Z => _z;
        public float Tile => _tile;
    }

    /// <summary>A living thing in the room (the hearth's fire, a candle, dust in the window light): a prefab placed
    /// in the kit, so a rebuild keeps it.</summary>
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
    /// card, a ground strip just above the stage's ground and a face over its front edge, so nothing past the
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
        [SerializeField] private string _shadow = "#2E2242";
        [SerializeField] private string _ground = "#3A2D52";

        public bool Any => _right > _left;
        public float Width => _right - _left;
        public float CentreX => (_left + _right) * 0.5f;
        public float GroundWidth => Mathf.Min(_right, _groundRight) - _left;
        public float GroundCentreX => (_left + Mathf.Min(_right, _groundRight)) * 0.5f;
        public float Back => _back;
        public float Height => _height;
        public float Depth => _depth;
        public float Drop => _drop;
        public Color Shadow => Colour(_shadow);
        public Color Ground => Colour(_ground);

        private static Color Colour(string html) =>
            ColorUtility.TryParseHtmlString(html, out Color colour) ? colour : Color.black;
    }
}
