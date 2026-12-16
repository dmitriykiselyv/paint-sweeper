using System;
using System.Threading;
using App.Gameplay.Level.Signals;
using Cysharp.Threading.Tasks;
using UnityEngine;
using Zenject;

namespace App.Gameplay.Level
{
    /// <summary>
    /// Runs the levels one after another. For now a win goes straight to the next level and a loss restarts it;
    /// the windows, ads and saved progress come between them later.
    /// </summary>
    public class LevelFlowService : ILevelFlowService, IInitializable, IDisposable
    {
        private const float NextLevelDelay = 1.8f;
        private const float RestartDelay = 1.2f;

        private readonly ILevelSessionService _session;
        private readonly LevelCatalogSO _catalog;
        private readonly SignalBus _signalBus;

        private CancellationTokenSource _pending = new CancellationTokenSource();

        public LevelFlowService(ILevelSessionService session, LevelCatalogSO catalog, SignalBus signalBus)
        {
            _session = session;
            _catalog = catalog;
            _signalBus = signalBus;
        }

        public int LevelCount => _catalog.Levels.Count;

        public void Initialize()
        {
            _signalBus.Subscribe<LevelCompletedSignal>(HandleCompleted);
            _signalBus.Subscribe<LevelFailedSignal>(HandleFailed);
            GoToLevel(0);
        }

        public void Dispose()
        {
            _signalBus.TryUnsubscribe<LevelCompletedSignal>(HandleCompleted);
            _signalBus.TryUnsubscribe<LevelFailedSignal>(HandleFailed);
            CancelPending();
        }

        public void GoToLevel(int index)
        {
            CancelPending();
            _pending = new CancellationTokenSource();
            _session.StartLevel(Mathf.Clamp(index, 0, LevelCount - 1));
        }

        private void HandleCompleted(LevelCompletedSignal signal) =>
            GoToLevelAfterAsync(signal.LevelIndex + 1, NextLevelDelay, _pending.Token).Forget();

        private void HandleFailed(LevelFailedSignal signal) =>
            GoToLevelAfterAsync(signal.LevelIndex, RestartDelay, _pending.Token).Forget();

        private async UniTask GoToLevelAfterAsync(int index, float delay, CancellationToken token)
        {
            await UniTask.Delay(TimeSpan.FromSeconds(delay), cancellationToken: token);
            GoToLevel(index);
        }

        private void CancelPending()
        {
            _pending.Cancel();
            _pending.Dispose();
        }
    }
}
