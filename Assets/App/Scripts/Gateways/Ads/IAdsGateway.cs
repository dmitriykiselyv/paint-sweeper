using System.Threading;
using Cysharp.Threading.Tasks;

namespace App.Gateways.Ads
{
    /// <summary>The ad network. A real SDK takes the place of <see cref="StubAdsGateway"/> behind it.</summary>
    public interface IAdsGateway
    {
        bool IsInterstitialReady { get; }
        bool IsRewardedReady { get; }

        /// <summary>Completes when the ad is closed.</summary>
        UniTask ShowInterstitialAsync(string placement, CancellationToken token);

        /// <returns>Whether the player has earned the reward.</returns>
        UniTask<bool> ShowRewardedAsync(string placement, CancellationToken token);

        void SetBannerVisible(bool isVisible);
    }
}
