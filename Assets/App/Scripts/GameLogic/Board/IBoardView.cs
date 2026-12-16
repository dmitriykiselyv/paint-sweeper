using System.Collections.Generic;
using App.Core.Board;
using App.Core.Hints;
using App.Gameplay.Level;

namespace App.Gameplay.Board
{
    public interface IBoardView
    {
        void Build(BoardState board, LevelPaletteSO palette);

        /// <summary>Redraws the cell and its neighbours: their numbers depend on it.</summary>
        void RefreshAround(int cell);

        void PlayPlaced(int cell, bool isNumberRevealed);
        void PlayMistake(int cell, IReadOnlyList<int> brokenClues);

        /// <summary>Lifts the cells of a hint over the veil that covers the rest of the board.</summary>
        void ShowHighlight(HintHighlight highlight);

        void ClearHighlight();

        /// <summary>A ring of the colour grows in the cell while the finger holds it.</summary>
        void ShowHold(int cell, int color);

        void HideHold();
    }
}
