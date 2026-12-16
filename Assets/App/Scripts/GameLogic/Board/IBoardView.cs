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

        /// <summary>The finished shape swells in a wave that starts from the last cell.</summary>
        /// <param name="boardScale">The rings around the cell keep their size on the screen whatever the zoom is.</param>
        void PlayWave(int lastCell, float boardScale);

        /// <summary>Until the next level is built.</summary>
        void Hide();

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
