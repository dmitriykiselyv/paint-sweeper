using System;
using System.Collections.Generic;
using App.Gameplay.Config;
using App.Gameplay.Level;
using App.Gameplay.Level.Signals;
using App.Services.Vibration;
using Zenject;

namespace App.Gameplay.Board
{
    /// <summary>Shows on the board what happens in the level.</summary>
    public class BoardController : IInitializable, IDisposable
    {
        private readonly IBoardView _view;
        private readonly IBoardCameraController _camera;
        private readonly ILevelSessionService _session;
        private readonly ILevelProgressService _progress;
        private readonly IGameConfigProvider _config;
        private readonly IVibrationManager _vibration;
        private readonly FeelConfigSO _feel;
        private readonly SignalBus _signalBus;

        private int _shownLevel = -1;

        public BoardController(IBoardView view, IBoardCameraController camera, ILevelSessionService session,
            ILevelProgressService progress, IGameConfigProvider config, IVibrationManager vibration, FeelConfigSO feel, SignalBus signalBus)
        {
            _view = view;
            _camera = camera;
            _session = session;
            _progress = progress;
            _config = config;
            _vibration = vibration;
            _feel = feel;
            _signalBus = signalBus;
        }

        public void Initialize()
        {
            _signalBus.Subscribe<LevelStartedSignal>(HandleLevelStarted);
            _signalBus.Subscribe<CellPaintedSignal>(HandlePainted);
            _signalBus.Subscribe<CellCrossedSignal>(HandleCrossed);
            _signalBus.Subscribe<MistakeMadeSignal>(HandleMistake);
            _signalBus.Subscribe<LevelCompletedSignal>(HandleCompleted);
            _signalBus.Subscribe<LevelRevivedSignal>(HandleRevived);
        }

        public void Dispose()
        {
            _signalBus.TryUnsubscribe<LevelStartedSignal>(HandleLevelStarted);
            _signalBus.TryUnsubscribe<CellPaintedSignal>(HandlePainted);
            _signalBus.TryUnsubscribe<CellCrossedSignal>(HandleCrossed);
            _signalBus.TryUnsubscribe<MistakeMadeSignal>(HandleMistake);
            _signalBus.TryUnsubscribe<LevelCompletedSignal>(HandleCompleted);
            _signalBus.TryUnsubscribe<LevelRevivedSignal>(HandleRevived);
        }

        /// <summary>
        /// The camera flies to the first move only when the level is new to the player. On a level they know the flight
        /// looks like a jump to a random place: coming back they see what they were looking at, after Restart the whole shape.
        /// </summary>
        private void HandleLevelStarted(LevelStartedSignal signal)
        {
            bool isNew = !signal.IsResumed && signal.LevelIndex != _shownLevel;
            _shownLevel = signal.LevelIndex;
            _view.Build(_session.Board, _session.Entry.Palette);
            _camera.ShowLevel(_session.Board, flyToStart: isNew && !_session.Entry.IsTutorial);
            if (signal.IsResumed)
                _camera.ShowView(_progress.SavedView);
        }

        private void HandlePainted(CellPaintedSignal signal)
        {
            _view.RefreshAround(signal.Cell);
            _view.PlayPlaced(signal.Cell, signal.IsNumberRevealed);
            _vibration.Vibrate(_feel.Haptics.Place);
        }

        private void HandleCrossed(CellCrossedSignal signal) => _view.RefreshAround(signal.Cell);

        private void HandleMistake(MistakeMadeSignal signal)
        {
            // The cross a mistake leaves behind can use up a number nearby.
            _view.RefreshAround(signal.Cell);

            IReadOnlyList<int> brokenClues = _session.LevelNumber <= _config.Config.ShowBrokenCluesUpToLevel
                ? _session.Board.FindBrokenClues(signal.Cell, signal.Color)
                : Array.Empty<int>();
            _view.PlayMistake(signal.Cell, brokenClues);
            _vibration.Vibrate(_feel.Haptics.Mistake);
        }

        private void HandleCompleted(LevelCompletedSignal signal)
        {
            _view.PlayWave(signal.LastCell, _camera.Scale);
            _camera.ShowWhole(_feel.Win.CameraDelay);
            _vibration.Vibrate(_feel.Haptics.Win);
        }

        private void HandleRevived() => _vibration.Vibrate(_feel.Haptics.Heart);
    }
}
