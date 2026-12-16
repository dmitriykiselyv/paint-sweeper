using System.Threading;
using App.Gameplay.Config;
using App.Gateways.Ads;
using App.Services.Ads.Signals;
using Cysharp.Threading.Tasks;
using Zenject;

namespace App.Services.Ads
{
    public class AdsService : IAdsService
    {
        private readonly IAdsGateway _gateway;
        private readonly InterstitialPolicy _policy;
        private readonly IGameConfigProvider _config;
        private readonly SignalBus _signalBus;

        public AdsService(IAdsGateway gateway, InterstitialPolicy policy, IGameConfigProvider config, SignalBus signalBus)
        {
            _gateway = gateway;
            _policy = policy;
            _config = config;
            _signalBus = signalBus;
        }

        public async UniTask ShowInterstitialAsync(string placement, int levelNumber, CancellationToken token)
        {
            if (!_policy.CanShow(levelNumber) || !_gateway.IsInterstitialReady)
                return;

            ReportShown(AdFormat.Interstitial, placement);
            await _gateway.ShowInterstitialAsync(placement, token);
            _policy.RegisterInterstitial();
        }

        public async UniTask<RewardedResult> ShowRewardedAsync(string placement, CancellationToken token)
        {
            if (!_gateway.IsRewardedReady)
                return RewardedResult.NotReady;

            ReportShown(AdFormat.Rewarded, placement);
            bool isRewarded = await _gateway.ShowRewardedAsync(placement, token);
            _policy.RegisterRewarded();
            return isRewarded ? RewardedResult.Granted : RewardedResult.Skipped;
        }

        public void UpdateBanner(int levelNumber) =>
            _gateway.SetBannerVisible(levelNumber >= _config.Config.Ads.BannerFromLevel);

        private void ReportShown(AdFormat format, string placement) =>
            _signalBus.Fire(new AdShownSignal { Format = format, Placement = placement });
    }
}
