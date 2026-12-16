using System.Collections.Generic;
using App.Core.Board;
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

        /// <summary>A soft "not here".</summary>
        void PlayNudge(int cell);

        /// <summary>Lifts the cells over the veil that covers the rest of the board.</summary>
        void ShowHighlight(BoardHighlight highlight);

        void ClearHighlight();

        /// <summary>A ring of the colour grows in the cell while the finger holds it.</summary>
        void ShowHold(int cell, int color);

        void HideHold();
    }
}
