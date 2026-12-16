using App.Core.Board;
using App.Gameplay.Level;
using UnityEngine;

namespace App.UI.Win
{
    public class WinOpenData
    {
        public WinOpenData(BoardState board, LevelEntry level, int streak, bool isStreakMilestone)
        {
            Board = board;
            Palette = level.Palette;
            Art = level.VictoryArt;
            Streak = streak;
            IsStreakMilestone = isStreakMilestone;
        }

        public BoardState Board { get; }
        public LevelPaletteSO Palette { get; }

        /// <summary>Null when the level has no picture: the mosaic of the board stays then.</summary>
        public Sprite Art { get; }

        /// <summary>Empty when the level keeps it to itself.</summary>
        public string PictureName => Board.Level.IsNameHidden ? string.Empty : Board.Level.Name;

        /// <summary>Wins in a row with this one. 0 on tutorial levels: they do not count, and the streak is not shown.</summary>
        public int Streak { get; }

        public bool IsStreakMilestone { get; }
    }
}
