using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BattleBomb.Core.Saves
{
    /// <summary>
    /// The whole screen or a window, and how many pixels. The sizes to choose from come smallest first, the screen's own last. A
    /// window is always smaller than the screen, or its edges would be out of reach.
    /// </summary>
    public readonly struct DisplayChoice : IEquatable<DisplayChoice>
    {
        public readonly bool IsWindow;
        public readonly int Width;
        public readonly int Height;

        public DisplayChoice(bool isWindow, int width, int height)
        {
            IsWindow = isWindow;
            Width = width;
            Height = height;
        }

        /// <summary>False until somebody has chosen: the machine's own way is left alone until then.</summary>
        public bool IsSet => Width > 0 && Height > 0;

        /// <summary>The other of the two: the whole screen in its own size, or the biggest window.</summary>
        public DisplayChoice Turned(IReadOnlyList<Vector2Int> sizes)
        {
            Vector2Int size = Fitting(!IsWindow, sizes).Last();
            return new DisplayChoice(!IsWindow, size.x, size.y);
        }

        /// <summary>The next size up or down, round at both ends.</summary>
        public DisplayChoice Resized(int by, IReadOnlyList<Vector2Int> sizes)
        {
            Vector2Int[] fitting = Fitting(IsWindow, sizes);
            int width = Width;
            int height = Height;
            int at = Array.FindLastIndex(fitting, size => size.x < width || (size.x == width && size.y <= height));
            Vector2Int next = fitting[((Mathf.Max(0, at) + by) % fitting.Length + fitting.Length) % fitting.Length];
            return new DisplayChoice(IsWindow, next.x, next.y);
        }

        private static Vector2Int[] Fitting(bool isWindow, IReadOnlyList<Vector2Int> sizes)
        {
            Vector2Int screen = sizes[sizes.Count - 1];
            Vector2Int[] fitting = sizes.Where(size => !isWindow || (size.x < screen.x && size.y < screen.y)).ToArray();
            return fitting.Length > 0 ? fitting : new[] { screen };
        }

        public bool Equals(DisplayChoice other) => (IsWindow, Width, Height) == (other.IsWindow, other.Width, other.Height);

        public override bool Equals(object other) => other is DisplayChoice choice && Equals(choice);

        public override int GetHashCode() => (IsWindow, Width, Height).GetHashCode();

        public override string ToString() => $"{(IsWindow ? "Window" : "Full screen")} {Width} x {Height}";
    }
}
