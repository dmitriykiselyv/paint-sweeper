namespace App.UI.Lose
{
    public class LoseOpenData
    {
        public LoseOpenData(bool isReviveFree, float progress, int streak)
        {
            IsReviveFree = isReviveFree;
            Progress = progress;
            Streak = streak;
        }

        public bool IsReviveFree { get; }

        /// <summary>The painted part of the level, from 0 to 1.</summary>
        public float Progress { get; }

        /// <summary>What a restart will burn.</summary>
        public int Streak { get; }
    }
}
