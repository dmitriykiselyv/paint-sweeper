using System;

namespace App.Core.Board
{
    /// <summary>What the player has done on the board, in a form that can be saved.</summary>
    [Serializable]
    public class BoardSnapshot
    {
        /// <summary>Only right colours stay on the board, so the cells are enough: the level knows the colours.</summary>
        public int[] PaintedCells = Array.Empty<int>();

        public int[] CrossedCells = Array.Empty<int>();

        /// <summary>Crosses of the cell at the same place in <see cref="CrossedCells"/>, a bit per colour.</summary>
        public int[] CrossColors = Array.Empty<int>();
    }
}
