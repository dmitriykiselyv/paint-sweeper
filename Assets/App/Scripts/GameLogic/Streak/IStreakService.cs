namespace App.Gameplay.Streak
{
    /// <summary>
    /// How many levels in a row were won without a loss. A lost level only puts the streak at risk: a revive keeps it, a
    /// restart burns it. Tutorial levels do not count.
    /// </summary>
    public interface IStreakService
    {
        int Current { get; }

        /// <summary>The streak has reached a round number.</summary>
        bool IsMilestone { get; }

        /// <summary>The player has given the level up.</summary>
        void Burn();
    }
}
