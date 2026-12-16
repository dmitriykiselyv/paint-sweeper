using System;
using System.Threading;
using App.Core.Board;
using App.Gameplay.Config;
using App.Gameplay.Level;
using App.Gameplay.Level.Signals;
using App.Modules.UIScenarioSystem.UiScenario.Concrete;
using App.UI.Lose;
using App.UI.Win;
using Core.UiScenario.Interface;
using Cysharp.Threading.Tasks;
using Zenject;

namespace App.UI
{
    /// <summary>Opens the win or the lose screen, once the player has seen what led to it.</summary>
    public class LevelResultPresenter : IInitializable, IDisposable
    {
        private readonly IWindowHandler _windows;
        private readonly ILevelSessionService _session;
        private readonly ILevelFlowService _flow;
        private readonly FeelConfigSO.ScreenFeel _feel;
        private readonly SignalBus _signalBus;

        private CancellationTokenSource _pending;

        public LevelResultPresenter(IWindowHandler windows, ILevelSessionService session, ILevelFlowService flow,
            FeelConfigSO feel, SignalBus signalBus)
        {
            _windows = windows;
            _session = session;
            _flow = flow;
            _feel = feel.Screens;
            _signalBus = signalBus;
        }

        public void Initialize()
        {
            _signalBus.Subscribe<LevelStartedSignal>(CancelPending);
            _signalBus.Subscribe<LevelCompletedSignal>(HandleCompleted);
            _signalBus.Subscribe<LevelFailedSignal>(HandleFailed);
        }

        public void Dispose()
        {
            _signalBus.TryUnsubscribe<LevelStartedSignal>(CancelPending);
            _signalBus.TryUnsubscribe<LevelCompletedSignal>(HandleCompleted);
            _signalBus.TryUnsubscribe<LevelFailedSignal>(HandleFailed);
            CancelPending();
        }

        private void HandleCompleted() =>
            OpenAfterAsync(_feel.WinDelay, WindowType.Win, new WinOpenData(_session.Entry.VictoryArt)).Forget();

        private void HandleFailed()
        {
            BoardState board = _session.Board;
            float progress = 1f - (float)board.EmptyCount / board.PaintableCount;
            OpenAfterAsync(_feel.LoseDelay, WindowType.Lose, new LoseOpenData(_flow.IsReviveFree, progress)).Forget();
        }

        private async UniTask OpenAfterAsync(float delay, WindowType window, object data)
        {
            CancelPending();
            _pending = new CancellationTokenSource();
            await UniTask.Delay(TimeSpan.FromSeconds(delay), cancellationToken: _pending.Token);
            _windows.OpenWindow(window, data);
        }

        private void CancelPending()
        {
            _pending?.Cancel();
            _pending?.Dispose();
            _pending = null;
        }
    }
}
