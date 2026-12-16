namespace App.Gameplay.Level.Signals
{
    public struct LevelFailedSignal
    {
        public int LevelIndex;

        /// <summary>The level was lost in an earlier session, and the player has come back to its lose screen.</summary>
        public bool IsResumed;
    }
}
