using System;
using App.Gameplay.Board;
using App.Gameplay.Config;
using App.Gameplay.Level;
using App.Gameplay.Level.Signals;
using App.UI.Toast;
using UnityEngine;
using Zenject;

namespace App.UI.Hud
{
    public class HudPresenter : IInitializable, IDisposable
    {
        private readonly HudView _view;
        private readonly ILevelSessionService _session;
        private readonly ILevelFlowService _flow;
        private readonly IBoardCameraController _camera;
        private readonly IToastView _toast;
        private readonly IGameConfigProvider _config;
        private readonly FeelConfigSO _feel;
        private readonly SignalBus _signalBus;

        public HudPresenter(HudView view, ILevelSessionService session, ILevelFlowService flow,
            IBoardCameraController camera, IToastView toast, IGameConfigProvider config, FeelConfigSO feel, SignalBus signalBus)
        {
            _view = view;
            _session = session;
            _flow = flow;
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

            _view.ZoomClicked += HandleZoomClicked;
            _view.ColorClicked += _session.SelectColor;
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

            _view.ZoomClicked -= HandleZoomClicked;
            _view.ColorClicked -= _session.SelectColor;
            _view.PreviousLevelClicked -= HandlePreviousLevelClicked;
            _view.NextLevelClicked -= HandleNextLevelClicked;
        }

        private void HandleLevelStarted(LevelStartedSignal signal)
        {
            LevelPaletteSO palette = _session.Entry.Palette;
            _view.SetHeartsAndToolsVisible(!_session.Entry.IsTutorial);
            _view.ShowLevelName(_session.LevelNumber, palette.Ink);
            _view.ShowHearts(_session.Hearts, Math.Max(_session.Hearts, _config.Config.MaxHearts));
            _view.ShowPalette(palette.Colors, _session.Board.Level.ColorCount, palette.Ink);
            _view.SelectColor(_session.SelectedColor);

            bool hasProgress = _session.Board.EmptyCount < _session.Board.PaintableCount;
            if (signal.IsResumed && hasProgress)
                _toast.Show("Welcome back — your progress is saved", _feel.Screens.WelcomeBackDelay);
        }

        private void HandleRevived(LevelRevivedSignal signal) =>
            _toast.Show(signal.IsFree ? "Free life — keep going!" : "+1 life — keep going!");

        private void HandleHeartsChanged(HeartsChangedSignal signal) =>
            _view.PlayHeartsChange(signal.Previous, signal.Current);

        private void HandleColorSelected(ColorSelectedSignal signal) => _view.SelectColor(signal.Color);

        private void HandleZoomClicked()
        {
            if (_session.IsPlaying)
                _camera.ToggleOverview();
        }

        private void HandlePreviousLevelClicked() => _flow.OpenLevel(_session.LevelIndex - 1);
        private void HandleNextLevelClicked() => _flow.OpenLevel(_session.LevelIndex + 1);
    }
}
