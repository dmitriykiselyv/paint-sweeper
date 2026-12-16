using App.Core.Hints;
using App.Gameplay.Level;
using UnityEngine;

namespace App.Gameplay.Board
{
    /// <summary>The hint on the board: the veil over the rest of it, the frame and the marks on the cells.</summary>
    public interface IBoardHintView
    {
        /// <param name="area">What the frame goes around, in board units.</param>
        void Show(Rect area, LevelPaletteSO palette);

        void ShowMarks(HintHighlight highlight, int color, int boardWidth);
        void Hide();
    }
}
