namespace App.UI.Lose
{
    public class LoseOpenData
    {
        public LoseOpenData(bool isReviveFree, float progress)
        {
            IsReviveFree = isReviveFree;
            Progress = progress;
        }

        public bool IsReviveFree { get; }

        /// <summary>The painted part of the level, from 0 to 1.</summary>
        public float Progress { get; }
    }
}
