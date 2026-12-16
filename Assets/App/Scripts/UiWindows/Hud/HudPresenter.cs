using System;
using App.Gameplay.Board;
using App.Gameplay.Level;
using App.Gameplay.Level.Signals;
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
        private readonly SignalBus _signalBus;

        public HudPresenter(HudView view, ILevelSessionService session, ILevelFlowService flow,
            IBoardCameraController camera, SignalBus signalBus)
        {
            _view = view;
            _session = session;
            _flow = flow;
            _camera = camera;
            _signalBus = signalBus;
        }

        public void Initialize()
        {
            _signalBus.Subscribe<LevelStartedSignal>(HandleLevelStarted);
            _signalBus.Subscribe<HeartsChangedSignal>(HandleHeartsChanged);
            _signalBus.Subscribe<ColorSelectedSignal>(HandleColorSelected);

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

            _view.ZoomClicked -= HandleZoomClicked;
            _view.ColorClicked -= _session.SelectColor;
            _view.PreviousLevelClicked -= HandlePreviousLevelClicked;
            _view.NextLevelClicked -= HandleNextLevelClicked;
        }

        private void HandleLevelStarted()
        {
            LevelPaletteSO palette = _session.Entry.Palette;
            _view.SetHeartsAndToolsVisible(!_session.Entry.IsTutorial);
            _view.ShowLevelName(_session.LevelNumber, palette.Ink);
            _view.ShowHearts(_session.Hearts, _session.Hearts);
            _view.ShowPalette(palette.Colors, _session.Board.Level.ColorCount, palette.Ink);
            _view.SelectColor(_session.SelectedColor);
        }

        private void HandleHeartsChanged(HeartsChangedSignal signal) =>
            _view.PlayHeartsChange(signal.Previous, signal.Current);

        private void HandleColorSelected(ColorSelectedSignal signal) => _view.SelectColor(signal.Color);

        private void HandleZoomClicked()
        {
            if (_session.IsPlaying)
                _camera.ToggleOverview();
        }

        private void HandlePreviousLevelClicked() => _flow.GoToLevel(_session.LevelIndex - 1);
        private void HandleNextLevelClicked() => _flow.GoToLevel(_session.LevelIndex + 1);
    }
}
