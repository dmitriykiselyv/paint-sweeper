using System.Collections.Generic;
using System.Threading;
using App.Services.Ads;
using Cysharp.Threading.Tasks;

namespace App.Tests
{
    internal class FakeAdsService : IAdsService
    {
        public List<string> Shown { get; } = new List<string>();
        public RewardedResult Rewarded { get; set; } = RewardedResult.Granted;

        /// <summary>Keeps an ad on the screen until it is completed.</summary>
        public UniTaskCompletionSource Hold { get; set; }

        public async UniTask ShowInterstitialAsync(string placement, int levelNumber, CancellationToken token)
        {
            Shown.Add(placement);
            if (Hold != null)
                await Hold.Task;
        }

        public async UniTask<RewardedResult> ShowRewardedAsync(string placement, CancellationToken token)
        {
            Shown.Add(placement);
            if (Hold != null)
                await Hold.Task;
            return Rewarded;
        }

        public void UpdateBanner(int levelNumber)
        {
        }
    }
}
