using UnityEngine;

namespace App.UI.Win
{
    public class WinOpenData
    {
        public WinOpenData(Sprite art, int streak, bool isStreakMilestone)
        {
            Art = art;
            Streak = streak;
            IsStreakMilestone = isStreakMilestone;
        }

        /// <summary>Null on tutorial levels: they have no picture.</summary>
        public Sprite Art { get; }

        /// <summary>Wins in a row with this one. 0 on tutorial levels: they do not count, and the streak is not shown.</summary>
        public int Streak { get; }

        public bool IsStreakMilestone { get; }
    }
}
