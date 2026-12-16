using System;
using System.Threading;
using App.Gameplay.Config;
using App.Gameplay.Level;
using App.Gameplay.Level.Signals;
using App.Gameplay.Streak;
using App.Modules.UIScenarioSystem.UiScenario.Concrete;
using App.Services.Audio;
using App.UI.Lose;
using App.UI.Win;
using Core.UiScenario.Interface;
using Cysharp.Threading.Tasks;
using UnityEngine;
using Zenject;

namespace App.UI
{
    /// <summary>Opens the win or the lose screen, once the player has seen what led to it.</summary>
    public class LevelResultPresenter : IInitializable, IDisposable
    {
        private readonly IWindowHandler _windows;
        private readonly ILevelSessionService _session;
        private readonly ILevelFlowService _flow;
        private readonly IStreakService _streak;
        private readonly IGameConfigProvider _config;
        private readonly IAudioManager _audio;
        private readonly FeelConfigSO _feel;
        private readonly SignalBus _signalBus;

        private CancellationTokenSource _pending;

        public LevelResultPresenter(IWindowHandler windows, ILevelSessionService session, ILevelFlowService flow,
            IStreakService streak, IGameConfigProvider config, IAudioManager audio, FeelConfigSO feel, SignalBus signalBus)
        {
            _windows = windows;
            _session = session;
            _flow = flow;
            _streak = streak;
            _config = config;
            _audio = audio;
            _feel = feel;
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
            OpenAfterAsync(_feel.Screens.WinDelay, WindowType.Win, CreateWinData, _feel.Sounds.Win, _feel.Sounds.WinVolume).Forget();

        private void HandleFailed() =>
            OpenAfterAsync(_feel.Screens.LoseDelay, WindowType.Lose, CreateLoseData, _feel.Sounds.Lose, _feel.Sounds.LoseVolume).Forget();

        private object CreateWinData() => _session.Entry.IsTutorial
            ? new WinOpenData(_session.Board, _session.Entry, 0, false)
            : new WinOpenData(_session.Board, _session.Entry, _streak.Current, _streak.IsMilestone);

        private object CreateLoseData() =>
            new LoseOpenData(_session.Board, _session.Entry.Palette, _flow.IsReviveFree, _config.Config.Revive.Hearts, _streak.Current);

        /// <param name="createData">
        /// Called when the window opens: by then everyone has reacted to the end of the level, the streak included.
        /// </param>
        private async UniTask OpenAfterAsync(float delay, WindowType window, Func<object> createData, AudioClip sound, float volume)
        {
            CancelPending();
            _pending = new CancellationTokenSource();
            await UniTask.Delay(TimeSpan.FromSeconds(delay), cancellationToken: _pending.Token);
            _audio.PlaySound(sound, volume);
            _windows.OpenWindow(window, createData());
        }

        private void CancelPending()
        {
            _pending?.Cancel();
            _pending?.Dispose();
            _pending = null;
        }
    }
}
