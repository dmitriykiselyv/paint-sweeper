using App.Gameplay.Config;
using App.Services.Clock;
using UnityEngine;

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

        /// <summary>Until the pauses after the last ads are over. 0 when they are.</summary>
        public float SecondsLeft => Mathf.Max(
            Remaining(_lastInterstitial, _config.Config.Ads.InterstitialCooldown),
            Remaining(_lastRewarded, _config.Config.Ads.InterstitialDelayAfterRewarded));

        public bool CanShow(int levelNumber) =>
            levelNumber >= _config.Config.Ads.InterstitialFromLevel && SecondsLeft <= 0f;

        /// <summary>Call it when the ad is closed: the cooldown counts play time, not the ad itself.</summary>
        public void RegisterInterstitial() => _lastInterstitial = _time.Now;

        public void RegisterRewarded() => _lastRewarded = _time.Now;

        /// <summary>As if no ad had been shown yet.</summary>
        public void Reset()
        {
            _lastInterstitial = null;
            _lastRewarded = null;
        }

        private float Remaining(double? since, float seconds) =>
            since.HasValue ? Mathf.Max(0f, (float)(since.Value + seconds - _time.Now)) : 0f;
    }
}
