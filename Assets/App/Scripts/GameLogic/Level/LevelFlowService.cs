using System;
using System.Threading;
using App.Core.Levels;
using App.Gameplay.Config;
using App.Gameplay.Streak;
using App.Gateways.User;
using App.Services.Ads;
using Cysharp.Threading.Tasks;
using UnityEngine;
using Zenject;

namespace App.Gameplay.Level
{
    public class LevelFlowService : ILevelFlowService, IInitializable, IDisposable
    {
        private readonly ILevelSessionService _session;
        private readonly ILevelProgressService _progress;
        private readonly IStreakService _streak;
        private readonly IAdsService _ads;
        private readonly IGameConfigProvider _config;
        private readonly LevelCatalogSO _catalog;
        private readonly CancellationTokenSource _lifetime = new CancellationTokenSource();

        // One gate for Next, Restart and Revive: two of them tapped together must not both run over the same ad.
        private bool _isBusy;

        public LevelFlowService(ILevelSessionService session, ILevelProgressService progress, IStreakService streak,
            IAdsService ads, IGameConfigProvider config, LevelCatalogSO catalog)
        {
            _session = session;
            _progress = progress;
            _streak = streak;
            _ads = ads;
            _config = config;
            _catalog = catalog;
        }

        public bool IsReviveFree => _session.LevelNumber <= _config.Config.Revive.FreeUpToLevel;

        public void Initialize() => OpenLevel(_progress.CurrentLevelIndex);

        public void Dispose()
        {
            _lifetime.Cancel();
            _lifetime.Dispose();
        }

        public void OpenLevel(int index) => Open(index, isFresh: false);

        public async UniTask<bool> GoToNextLevelAsync()
        {
            if (_isBusy || !_session.Board.IsSolved)
                return false;

            _isBusy = true;
            try
            {
                await _ads.ShowInterstitialAsync(AdPlacement.LevelComplete, _session.LevelNumber, _lifetime.Token);
                Open(_progress.CurrentLevelIndex, isFresh: true);
                return true;
            }
            finally
            {
                _isBusy = false;
            }
        }

        public async UniTask<bool> RestartAsync()
        {
            if (_isBusy)
                return false;

            _isBusy = true;
            try
            {
                await _ads.ShowInterstitialAsync(AdPlacement.Restart, _session.LevelNumber, _lifetime.Token);
                _streak.Burn();
                Open(_session.LevelIndex, isFresh: true);
                return true;
            }
            finally
            {
                _isBusy = false;
            }
        }

        public async UniTask<RewardedResult?> ReviveAsync()
        {
            if (_isBusy)
                return null;

            _isBusy = true;
            try
            {
                bool isFree = IsReviveFree;
                RewardedResult result = isFree
                    ? RewardedResult.Granted
                    : await _ads.ShowRewardedAsync(AdPlacement.Revive, _lifetime.Token);
                if (result == RewardedResult.Granted)
                    _session.Revive(isFree);
                return result;
            }
            finally
            {
                _isBusy = false;
            }
        }

        private void Open(int index, bool isFresh)
        {
            index = Mathf.Clamp(index, 0, _catalog.Levels.Count - 1);
            string id = LevelParser.Parse(_catalog.Levels[index].Level.text).Id;
            LevelSnapshot snapshot = isFresh ? null : _progress.FindSnapshot(id);
            if (snapshot == null)
                _progress.BeginAttempt(index, id);

            _session.StartLevel(index, snapshot);
            _ads.UpdateBanner(_session.LevelNumber);
        }
    }
}
