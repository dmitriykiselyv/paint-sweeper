using App.Core.Board;
using App.Gameplay.Level;
using UnityEngine;

namespace App.Gameplay.Board
{
    /// <summary>What a hint and the tutorial draw on the board: a veil over the rest of it, a frame and marks on the cells.</summary>
    public interface IBoardHighlightView
    {
        void ShowVeil(float alpha);

        /// <param name="area">In board units.</param>
        void ShowFrame(Rect area, Color color);

        /// <param name="color">The colour of the palette the marks are about.</param>
        void ShowMarks(BoardHighlight highlight, int color, LevelPaletteSO palette, int boardWidth);

        void Hide();
    }
}
