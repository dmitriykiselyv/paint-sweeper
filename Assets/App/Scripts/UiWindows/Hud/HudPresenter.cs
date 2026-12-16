using System;
using App.Gameplay.Board;
using App.Gameplay.Config;
using App.Gameplay.Hints;
using App.Gameplay.Hints.Signals;
using App.Gameplay.Level;
using App.Gameplay.Level.Signals;
using App.Gameplay.Tutorial;
using App.UI.Common;
using App.UI.Toast;
using Cysharp.Threading.Tasks;
using UnityEngine;
using Zenject;

namespace App.UI.Hud
{
    public class HudPresenter : IInitializable, IDisposable
    {
        private readonly HudView _view;
        private readonly ILevelSessionService _session;
        private readonly ILevelFlowService _flow;
        private readonly IHintService _hints;
        private readonly ITutorialService _tutorial;
        private readonly IBoardCameraController _camera;
        private readonly IToastView _toast;
        private readonly IGameConfigProvider _config;
        private readonly FeelConfigSO _feel;
        private readonly SignalBus _signalBus;

        public HudPresenter(HudView view, ILevelSessionService session, ILevelFlowService flow,
            IHintService hints, ITutorialService tutorial, IBoardCameraController camera, IToastView toast,
            IGameConfigProvider config, FeelConfigSO feel, SignalBus signalBus)
        {
            _view = view;
            _session = session;
            _flow = flow;
            _hints = hints;
            _tutorial = tutorial;
            _camera = camera;
            _toast = toast;
            _config = config;
            _feel = feel;
            _signalBus = signalBus;
        }

        public void Initialize()
        {
            _signalBus.Subscribe<LevelStartedSignal>(HandleLevelStarted);
            _signalBus.Subscribe<HeartsChangedSignal>(HandleHeartsChanged);
            _signalBus.Subscribe<ColorSelectedSignal>(HandleColorSelected);
            _signalBus.Subscribe<LevelRevivedSignal>(HandleRevived);
            _signalBus.Subscribe<HintCountChangedSignal>(HandleHintCountChanged);

            _view.ZoomClicked += HandleZoomClicked;
            _view.HintClicked += HandleHintClicked;
            _view.ColorClicked += HandleColorClicked;
            _view.PreviousLevelClicked += HandlePreviousLevelClicked;
            _view.NextLevelClicked += HandleNextLevelClicked;
            _view.SetLevelSwitchVisible(Debug.isDebugBuild);
        }

        public void Dispose()
        {
            _signalBus.TryUnsubscribe<LevelStartedSignal>(HandleLevelStarted);
            _signalBus.TryUnsubscribe<HeartsChangedSignal>(HandleHeartsChanged);
            _signalBus.TryUnsubscribe<ColorSelectedSignal>(HandleColorSelected);
            _signalBus.TryUnsubscribe<LevelRevivedSignal>(HandleRevived);
            _signalBus.TryUnsubscribe<HintCountChangedSignal>(HandleHintCountChanged);

            _view.ZoomClicked -= HandleZoomClicked;
            _view.HintClicked -= HandleHintClicked;
            _view.ColorClicked -= HandleColorClicked;
            _view.PreviousLevelClicked -= HandlePreviousLevelClicked;
            _view.NextLevelClicked -= HandleNextLevelClicked;
        }

        private void HandleLevelStarted(LevelStartedSignal signal)
        {
            LevelPaletteSO palette = _session.Entry.Palette;
            _view.SetHeartsAndToolsVisible(!_session.Entry.IsTutorial);
            _view.ShowLevelName(_session.LevelNumber);
            _view.ShowColors(palette.Ink, palette.Accent);
            _view.ShowHints(_hints.HintsLeft);
            _view.ShowHearts(_session.Hearts, Math.Max(_session.Hearts, _config.Config.MaxHearts));
            _view.ShowPalette(palette.Colors, _session.Board.Level.ColorCount, palette.Ink);
            _view.SelectColor(_session.SelectedColor);

            // Over the lose screen the greeting would cover what the player is about to lose.
            if (signal.IsResumed && _session.IsPlaying && _session.Board.HasMoves)
                _toast.Show("Welcome back — your progress is saved", _feel.Screens.WelcomeBackDelay);
        }

        private void HandleRevived(LevelRevivedSignal signal) =>
            _toast.Show(signal.IsFree ? "Free life — keep going!" : $"{LivesText.Gain(_config.Config.Revive.Hearts)} — keep going!");

        private void HandleHeartsChanged(HeartsChangedSignal signal) =>
            _view.PlayHeartsChange(signal.Previous, signal.Current);

        private void HandleColorClicked(int color)
        {
            if (_tutorial.AllowsColor(color))
                _session.SelectColor(color);
        }

        private void HandleColorSelected(ColorSelectedSignal signal) => _view.SelectColor(signal.Color);

        private void HandleHintCountChanged(HintCountChangedSignal signal) => _view.ShowHints(signal.Count);

        private void HandleHintClicked() => RequestHintAsync().Forget();

        private async UniTask RequestHintAsync()
        {
            HintRequestResult result = await _hints.RequestAsync();
            if (result == HintRequestResult.AdNotReady)
                _toast.Show("Ad is not ready — try again later");
            else if (result == HintRequestResult.NoMove)
                _toast.Show("No logical move found");
        }

        private void HandleZoomClicked()
        {
            if (_session.IsPlaying)
                _camera.ToggleOverview();
        }

        private void HandlePreviousLevelClicked() => _flow.OpenLevel(_session.LevelIndex - 1);
        private void HandleNextLevelClicked() => _flow.OpenLevel(_session.LevelIndex + 1);
    }
}
