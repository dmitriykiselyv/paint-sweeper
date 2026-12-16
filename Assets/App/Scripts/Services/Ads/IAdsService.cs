using System.Threading;
using Cysharp.Threading.Tasks;

namespace App.Services.Ads
{
    public interface IAdsService
    {
        /// <summary>Completes when the ad is closed, or at once when the rules or the network give none.</summary>
        UniTask ShowInterstitialAsync(string placement, int levelNumber, CancellationToken token);

        UniTask<RewardedResult> ShowRewardedAsync(string placement, CancellationToken token);

        void UpdateBanner(int levelNumber);
    }
}
