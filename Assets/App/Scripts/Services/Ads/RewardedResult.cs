namespace App.Services.Ads
{
    public enum RewardedResult
    {
        /// <summary>No ad to show: nothing has happened and nothing is granted.</summary>
        NotReady,

        /// <summary>The player closed the ad before the reward.</summary>
        Skipped,

        Granted,
    }
}
