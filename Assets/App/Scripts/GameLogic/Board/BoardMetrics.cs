using System.Collections.Generic;
using UnityEngine;

namespace App.Gameplay.Board
{
    /// <summary>Board geometry in world units. One unit is one CSS pixel of the prototype at scale 1.</summary>
    public static class BoardMetrics
    {
        public const float CellSize = 44f;
        public const float Gap = 3f;
        public const float Step = CellSize + Gap;

        public static float LengthOf(int cells) => cells * Step - Gap;
        public static float CenterOf(float coordinate) => coordinate * Step + CellSize * .5f;

        public static Vector2 CenterOfCell(int cell, int boardWidth) =>
            new Vector2(CenterOf(cell % boardWidth), CenterOf(cell / boardWidth));

        /// <summary>The smallest rectangle around all the cells, with a margin on every side.</summary>
        public static Rect AreaOf(IEnumerable<int> cells, int boardWidth, float margin)
        {
            var min = new Vector2(float.MaxValue, float.MaxValue);
            var max = new Vector2(float.MinValue, float.MinValue);
            foreach (int cell in cells)
            {
                Vector2 center = CenterOfCell(cell, boardWidth);
                min = Vector2.Min(min, center);
                max = Vector2.Max(max, center);
            }

            Vector2 border = Vector2.one * (CellSize * .5f + margin);
            return new Rect(min - border, max - min + border * 2f);
        }
    }
}
