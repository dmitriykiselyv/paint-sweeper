using App.Gameplay.Config;
using App.Services.Clock;

namespace App.Services.Ads
{
    /// <summary>
    /// When an interstitial may interrupt the player: not on the first levels, not too often, and not right after a
    /// rewarded video. The rules are those of the prototype's APK; its HTML version does not have them.
    /// </summary>
    public class InterstitialPolicy
    {
        private readonly IGameConfigProvider _config;
        private readonly ITimeProvider _time;

        private double? _lastInterstitial;
        private double? _lastRewarded;

        public InterstitialPolicy(IGameConfigProvider config, ITimeProvider time)
        {
            _config = config;
            _time = time;
        }

        public bool CanShow(int levelNumber)
        {
            GameConfig.AdsConfig ads = _config.Config.Ads;
            return levelNumber >= ads.InterstitialFromLevel
                   && HasPassed(_lastInterstitial, ads.InterstitialCooldown)
                   && HasPassed(_lastRewarded, ads.InterstitialDelayAfterRewarded);
        }

        /// <summary>Call it when the ad is closed: the cooldown counts play time, not the ad itself.</summary>
        public void RegisterInterstitial() => _lastInterstitial = _time.Now;

        public void RegisterRewarded() => _lastRewarded = _time.Now;

        private bool HasPassed(double? since, float seconds) => !since.HasValue || _time.Now - since.Value >= seconds;
    }
}
