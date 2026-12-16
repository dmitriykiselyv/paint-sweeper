using System;
using App.Gameplay.Level.Signals;
using App.Gameplay.Streak;
using App.Services.Ads;
using App.Services.Ads.Signals;
using App.Services.Analytics;
using App.Services.Clock;
using UnityEngine;
using Zenject;

namespace App.Gameplay.Level
{
    /// <summary>Reports the level events under the names and parameters of the prototype, so the dashboards stay the same.
    /// The streak is new in this game, and so is its event.</summary>
    public class LevelAnalyticsHandler : IInitializable, IDisposable
    {
        private readonly IAnalyticsService _analytics;
        private readonly ILevelSessionService _session;
        private readonly ILevelProgressService _progress;
        private readonly ILevelFlowService _flow;
        private readonly ITimeProvider _time;
        private readonly SignalBus _signalBus;

        private double _startedAt;

        public LevelAnalyticsHandler(IAnalyticsService analytics, ILevelSessionService session, ILevelProgressService progress,
            ILevelFlowService flow, ITimeProvider time, SignalBus signalBus)
        {
            _analytics = analytics;
            _session = session;
            _progress = progress;
            _flow = flow;
            _time = time;
            _signalBus = signalBus;
        }

        private (string, object) LevelNumber => ("level_number", _session.LevelNumber);
        private (string, object) AttemptNumber => ("attempt_number", _progress.AttemptsOf(_session.Board.Level.Id));

        public void Initialize()
        {
            _signalBus.Subscribe<LevelStartedSignal>(HandleStarted);
            _signalBus.Subscribe<LevelCompletedSignal>(HandleCompleted);
            _signalBus.Subscribe<LevelFailedSignal>(HandleFailed);
            _signalBus.Subscribe<AdShownSignal>(HandleAdShown);
            _signalBus.Subscribe<StreakChangedSignal>(HandleStreakChanged);
        }

        public void Dispose()
        {
            _signalBus.TryUnsubscribe<LevelStartedSignal>(HandleStarted);
            _signalBus.TryUnsubscribe<LevelCompletedSignal>(HandleCompleted);
            _signalBus.TryUnsubscribe<LevelFailedSignal>(HandleFailed);
            _signalBus.TryUnsubscribe<AdShownSignal>(HandleAdShown);
            _signalBus.TryUnsubscribe<StreakChangedSignal>(HandleStreakChanged);
        }

        private void HandleStarted(LevelStartedSignal signal)
        {
            _startedAt = _time.Now;
            if (!signal.IsResumed)
                _analytics.Track("game_start_level", LevelNumber, AttemptNumber);
        }

        private void HandleCompleted() => _analytics.Track("game_complete_level", LevelNumber, AttemptNumber,
            ("level_playtime", Mathf.RoundToInt((float)(_time.Now - _startedAt))));

        private void HandleFailed(LevelFailedSignal signal)
        {
            if (!signal.IsResumed)
                _analytics.Track("game_fail_level", LevelNumber, AttemptNumber, ("free_revive", _flow.IsReviveFree ? 1 : 0));
        }

        private void HandleStreakChanged(StreakChangedSignal signal) => _analytics.Track("win_streak_change", LevelNumber,
            ("streak", signal.Current), ("previous_streak", signal.Previous));

        private void HandleAdShown(AdShownSignal signal)
        {
            bool isRewarded = signal.Format == AdFormat.Rewarded;
            _analytics.Track(isRewarded ? "ad_rw_show_sdk" : "ad_inter_show_sdk", LevelNumber, AttemptNumber,
                ("placement", signal.Placement), ("ad_format", isRewarded ? "rewarded" : "interstitial"));
        }
    }
}
