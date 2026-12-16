using System.Threading;
using App.UI.AdStub;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace App.Gateways.Ads
{
    /// <summary>
    /// Stands in for an ad network: a screen with a countdown. Without internet no ad is ready, like with a real one, so
    /// that path can be checked too.
    /// </summary>
    public class StubAdsGateway : IAdsGateway
    {
        private const int InterstitialSeconds = 2;
        private const int RewardedSeconds = 3;

        private readonly AdStubView _view;

        public StubAdsGateway(AdStubView view)
        {
            _view = view;
        }

        /// <summary>Set by the debug menu: ads are there, or are not, whatever the internet connection is.</summary>
        public bool? ForcedReady { get; set; }

        public bool IsInterstitialReady => ForcedReady ?? IsOnline;
        public bool IsRewardedReady => ForcedReady ?? IsOnline;

        private static bool IsOnline => Application.internetReachability != NetworkReachability.NotReachable;

        public async UniTask ShowInterstitialAsync(string placement, CancellationToken token) =>
            await _view.ShowAsync("Interstitial", placement, InterstitialSeconds, canSkip: false, token);

        public UniTask<bool> ShowRewardedAsync(string placement, CancellationToken token) =>
            _view.ShowAsync("Rewarded video", placement, RewardedSeconds, canSkip: true, token);

        public void SetBannerVisible(bool isVisible) => _view.SetBannerVisible(isVisible);
    }
}
