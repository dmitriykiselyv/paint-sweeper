using App.Core.Board;
using App.Gameplay.Level;

namespace App.UI.Lose
{
    public class LoseOpenData
    {
        public LoseOpenData(BoardState board, LevelPaletteSO palette, bool isReviveFree, int reviveHearts, int streak)
        {
            Board = board;
            Palette = palette;
            IsReviveFree = isReviveFree;
            ReviveHearts = reviveHearts;
            Streak = streak;
        }

        public BoardState Board { get; }
        public LevelPaletteSO Palette { get; }
        public bool IsReviveFree { get; }
        public int ReviveHearts { get; }

        /// <summary>The painted part of the level, from 0 to 1.</summary>
        public float Progress => 1f - (float)Board.EmptyCount / Board.PaintableCount;

        /// <summary>What a restart will burn.</summary>
        public int Streak { get; }
    }
}
