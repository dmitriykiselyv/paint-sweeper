using System;
using UnityEngine;

namespace App.Gameplay.Config
{
    /// <summary>
    /// Balance and monetization in one serializable class, so the whole of it can come from a remote config.
    /// </summary>
    [Serializable]
    public class GameConfig
    {
        [Min(1)] public int MaxHearts = 3;

        [Tooltip("Up to this level a mistake also blinks the numbers it contradicts: it teaches how the two are connected.")]
        [Min(0)] public int ShowBrokenCluesUpToLevel = 15;

        public HintConfig Hints = new HintConfig();
        public ReviveConfig Revive = new ReviveConfig();
        public StreakConfig Streak = new StreakConfig();
        public AdsConfig Ads = new AdsConfig();

        /// <summary>A copy with some values replaced. What the JSON does not mention stays as it is.</summary>
        public GameConfig WithOverrides(string json)
        {
            var result = JsonUtility.FromJson<GameConfig>(JsonUtility.ToJson(this));
            JsonUtility.FromJsonOverwrite(json, result);
            return result;
        }

        [Serializable]
        public class HintConfig
        {
            [Tooltip("Hints a new player has. The next ones are for a rewarded video.")]
            [Min(0)] public int StartCount = 3;

            [Tooltip("Hints for one rewarded video.")]
            [Min(1)] public int RewardCount = 1;
        }

        [Serializable]
        public class ReviveConfig
        {
            [Min(1)] public int Hearts = 1;

            [Tooltip("Up to this level a revive costs nothing: the first levels cannot be lost.")]
            [Min(0)] public int FreeUpToLevel = 5;
        }

        [Serializable]
        public class StreakConfig
        {
            [Tooltip("Every so many wins in a row the win screen celebrates more.")]
            [Min(1)] public int MilestoneEvery = 5;
        }

        [Serializable]
        public class AdsConfig
        {
            [Tooltip("No interstitials before this level, neither after a win nor on a restart.")]
            [Min(1)] public int InterstitialFromLevel = 10;

            [Tooltip("Seconds from the end of one interstitial to the next.")]
            [Min(0)] public float InterstitialCooldown = 90f;

            [Tooltip("Seconds without interstitials after a rewarded video.")]
            [Min(0)] public float InterstitialDelayAfterRewarded = 60f;

            [Tooltip("Its place on the screen is kept on every level, so the board does not jump when the banner appears.")]
            [Min(1)] public int BannerFromLevel = 4;
        }
    }
}
