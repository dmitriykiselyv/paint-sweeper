namespace App.Gameplay.Level.Signals
{
    public struct LevelStartedSignal
    {
        public int LevelIndex;

        /// <summary>The player has come back to a level left in the middle.</summary>
        public bool IsResumed;
    }
}
