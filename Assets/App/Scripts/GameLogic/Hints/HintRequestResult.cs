namespace App.Gameplay.Hints
{
    public enum HintRequestResult
    {
        /// <summary>Not a moment for hints, or the previous request is still under way.</summary>
        Ignored,

        Shown,

        /// <summary>Logic gives no next move. Nothing is spent.</summary>
        NoMove,

        /// <summary>No hints left and no ad to earn one.</summary>
        AdNotReady,

        /// <summary>The player closed the ad before the reward.</summary>
        AdSkipped,
    }
}
