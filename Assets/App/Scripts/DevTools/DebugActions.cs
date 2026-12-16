#if UNITY_EDITOR || DEVELOPMENT_BUILD || DEBUG_MENU
using System;
using System.Collections.Generic;
using System.Threading;
using App.Core.Board;
using App.Core.Hints;
using App.Gameplay.Config;
using App.Gameplay.Hints;
using App.Gameplay.Hints.Signals;
using App.Gameplay.Level;
using App.Gateways.Ads;
using App.Gateways.User;
using App.Modules.UIScenarioSystem.UiScenario.Concrete;
using App.Services.Ads;
using Core.UiScenario.Interface;
using Cysharp.Threading.Tasks;
using UnityEngine.SceneManagement;
using Zenject;

namespace App.DevTools
{
    /// <summary>
    /// What the debug menu can do. Moves go through the session like those of a player, so everything that follows from them
    /// - signals, windows, the streak, the save - is real.
    /// </summary>
    public class DebugActions : IDisposable
    {
        private readonly ILevelSessionService _session;
        private readonly ILevelFlowService _flow;
        private readonly IHintService _hints;
        private readonly IUserGateway _user;
        private readonly StubAdsGateway _ads;
        private readonly InterstitialPolicy _interstitials;
        private readonly IGameConfigProvider _config;
        private readonly IWindowHandler _windows;
        private readonly SignalBus _signalBus;
        private readonly CancellationTokenSource _lifetime = new CancellationTokenSource();

        public DebugActions(ILevelSessionService session, ILevelFlowService flow, IHintService hints, IUserGateway user,
            StubAdsGateway ads, InterstitialPolicy interstitials, IGameConfigProvider config, IWindowHandler windows,
            SignalBus signalBus)
        {
            _session = session;
            _flow = flow;
            _hints = hints;
            _user = user;
            _ads = ads;
            _interstitials = interstitials;
            _config = config;
            _windows = windows;
            _signalBus = signalBus;
        }

        public bool IsPlaying => _session.IsPlaying;
        public bool HasHearts => !_session.Entry.IsTutorial;
        public int LevelNumber => _session.LevelNumber;
        public int WinStreak => _user.Profile.WinStreak;
        public int HintsLeft => _hints.HintsLeft;

        public bool? ForcedAds
        {
            get => _ads.ForcedReady;
            set => _ads.ForcedReady = value;
        }

        public string InterstitialStatus
        {
            get
            {
                if (_session.LevelNumber < _config.Config.Ads.InterstitialFromLevel)
                    return $"Interstitial: from level {_config.Config.Ads.InterstitialFromLevel} on";

                float left = _interstitials.SecondsLeft;
                return left > 0f ? $"Interstitial: not for {left:F0} s more" : "Interstitial: after this level";
            }
        }

        public void Dispose()
        {
            _lifetime.Cancel();
            _lifetime.Dispose();
        }

        /// <summary>
        /// From the beginning, even when it is the level being played: a lost one would come back with its lose screen.
        /// The result screens close only from their own buttons, so here it has to be done for them.
        /// </summary>
        public void OpenLevel(int number)
        {
            _windows.CloseWindow(WindowType.Win);
            _windows.CloseWindow(WindowType.Lose);
            _user.Profile.Snapshot = new LevelSnapshot();
            _flow.OpenLevel(number - 1);
        }

        public void PaintAllBut(int count)
        {
            BoardState board = _session.Board;
            for (int cell = 0; cell < board.Level.CellCount && board.EmptyCount > count; cell++)
            {
                if (board.Level.IsInside(cell) && board.IsEmpty(cell))
                    Paint(cell);
            }
        }

        public void LoseAllHeartsBut(int count)
        {
            BoardState board = _session.Board;
            int cell = 0;
            while (!board.Level.IsInside(cell) || !board.IsEmpty(cell))
                cell++;

            _session.SelectColor((board.Level.SolutionAt(cell) + 1) % board.Level.ColorCount);
            for (int hearts = _session.Hearts; hearts > count && _session.IsPlaying; hearts--)
                _session.Paint(cell);
        }

        /// <summary>Plays on until the next hint is a move of several cells, and asks for that hint.</summary>
        /// <returns>False when the rest of the level has no such move.</returns>
        public bool ShowLongHint()
        {
            BoardState board = _session.Board;
            Hint hint = HintProcessor.FindHint(board);
            while (hint != null && hint.Cells.Count < 2)
            {
                // The last cell would win the level.
                if (board.EmptyCount <= 1)
                    return false;

                Paint(hint.Cells[0]);
                hint = HintProcessor.FindHint(board);
            }

            if (hint == null)
                return false;

            if (_hints.HintsLeft <= 0)
                SetHints(1);
            _hints.RequestAsync().Forget();
            return true;
        }

        public void SetHints(int count)
        {
            _user.Profile.HintsLeft = count;
            _user.Save();
            _signalBus.Fire(new HintCountChangedSignal { Count = count });
        }

        public void SetStreak(int streak)
        {
            _user.Profile.WinStreak = streak;
            _user.Save();
        }

        public void ForgetShownAds() => _interstitials.Reset();

        public void ShowInterstitial() => _ads.ShowInterstitialAsync("debug_menu", _lifetime.Token).Forget();

        /// <summary>The same as closing the app and opening it again: everything is created anew and reads the save.</summary>
        public void RestartApp() => SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);

        public void EraseProgress()
        {
            UserProfile profile = _user.Profile;
            profile.LevelIndex = 0;
            profile.WinStreak = 0;
            profile.HintsLeft = UserProfile.HintsUntouched;
            profile.Attempts = new List<LevelAttempts>();
            _user.Save();
            _interstitials.Reset();
            _signalBus.Fire(new HintCountChangedSignal { Count = _hints.HintsLeft });
            OpenLevel(1);
        }

        private void Paint(int cell)
        {
            _session.SelectColor(_session.Board.Level.SolutionAt(cell));
            _session.Paint(cell);
        }
    }
}
#endif
