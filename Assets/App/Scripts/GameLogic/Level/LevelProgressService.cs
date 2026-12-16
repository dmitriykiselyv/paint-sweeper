using System;
using App.Gameplay.Board;
using App.Gameplay.Level.Signals;
using App.Gateways.User;
using UnityEngine;
using Zenject;

namespace App.Gameplay.Level
{
    /// <summary>
    /// Saves the level after every move, so it opens where the player left it. Moves in quick succession share one write;
    /// a lost heart, a win and the app going to the background are written at once.
    /// </summary>
    public class LevelProgressService : ILevelProgressService, IInitializable, ITickable, IDisposable
    {
        private const float SaveDelay = .25f;

        private readonly IUserGateway _gateway;
        private readonly ILevelSessionService _session;
        private readonly LevelCatalogSO _catalog;
        private readonly BoardCameraModel _camera;
        private readonly SignalBus _signalBus;

        private float _saveIn;
        private bool _isSavePending;

        public LevelProgressService(IUserGateway gateway, ILevelSessionService session, LevelCatalogSO catalog,
            BoardCameraModel camera, SignalBus signalBus)
        {
            _gateway = gateway;
            _session = session;
            _catalog = catalog;
            _camera = camera;
            _signalBus = signalBus;
        }

        public int CurrentLevelIndex => Mathf.Clamp(_gateway.Profile.LevelIndex, 0, _catalog.Levels.Count - 1);

        public CameraSnapshot SavedView => _gateway.Profile.Snapshot.Camera;

        public void Initialize()
        {
            _signalBus.Subscribe<LevelStartedSignal>(HandleStarted);
            _signalBus.Subscribe<CellPaintedSignal>(ScheduleSave);
            _signalBus.Subscribe<CellCrossedSignal>(ScheduleSave);
            _signalBus.Subscribe<HeartsChangedSignal>(SaveLevel);
            _signalBus.Subscribe<LevelCompletedSignal>(HandleCompleted);
            Application.focusChanged += HandleFocusChanged;
        }

        public void Dispose()
        {
            _signalBus.TryUnsubscribe<LevelStartedSignal>(HandleStarted);
            _signalBus.TryUnsubscribe<CellPaintedSignal>(ScheduleSave);
            _signalBus.TryUnsubscribe<CellCrossedSignal>(ScheduleSave);
            _signalBus.TryUnsubscribe<HeartsChangedSignal>(SaveLevel);
            _signalBus.TryUnsubscribe<LevelCompletedSignal>(HandleCompleted);
            Application.focusChanged -= HandleFocusChanged;
            Flush();
        }

        public void Tick()
        {
            if (!_isSavePending)
                return;

            _saveIn -= Time.unscaledDeltaTime;
            if (_saveIn <= 0f)
                SaveLevel();
        }

        public int AttemptsOf(string levelId) => _gateway.Profile.Attempts.Find(a => a.LevelId == levelId)?.Count ?? 0;

        public LevelSnapshot FindSnapshot(string levelId)
        {
            LevelSnapshot snapshot = _gateway.Profile.Snapshot;
            return snapshot.LevelId == levelId ? snapshot : null;
        }

        public void BeginAttempt(int levelIndex, string levelId)
        {
            UserProfile profile = _gateway.Profile;
            LevelAttempts attempts = profile.Attempts.Find(a => a.LevelId == levelId);
            if (attempts == null)
            {
                attempts = new LevelAttempts { LevelId = levelId };
                profile.Attempts.Add(attempts);
            }

            attempts.Count++;
            profile.LevelIndex = levelIndex;
            ForgetLevel();
            _gateway.Save();
        }

        internal void Flush()
        {
            if (_isSavePending)
                SaveLevel();
        }

        /// <summary>An untouched level is saved too: opening it again after a restart of the app is the same attempt.</summary>
        private void HandleStarted(LevelStartedSignal signal)
        {
            if (!signal.IsResumed)
                ScheduleSave();
        }

        private void ScheduleSave()
        {
            _isSavePending = true;
            _saveIn = SaveDelay;
        }

        private void SaveLevel()
        {
            _isSavePending = false;

            // Tutorial levels are short and always start from the beginning. A won level has nothing to come back to.
            if (_session.Entry.IsTutorial || _session.Board.IsSolved)
                return;

            LevelSnapshot snapshot = _session.CreateSnapshot();
            Vector2 center = _camera.CenterCell();
            snapshot.Camera = new CameraSnapshot { X = center.x, Y = center.y, Scale = _camera.Scale };
            _gateway.Profile.Snapshot = snapshot;
            _gateway.Save();
        }

        /// <summary>
        /// Moves on as soon as the level is won, not on the Next button: if the game is closed on the win screen, it opens
        /// on the next level.
        /// </summary>
        private void HandleCompleted(LevelCompletedSignal signal)
        {
            _gateway.Profile.LevelIndex = LevelAfter(signal.LevelIndex);
            ForgetLevel();
            _gateway.Save();
        }

        /// <summary>After the last level the game goes round, without the tutorial.</summary>
        private int LevelAfter(int index)
        {
            int next = index + 1;
            return next < _catalog.Levels.Count ? next : Mathf.Max(0, _catalog.Levels.FindIndex(static l => !l.IsTutorial));
        }

        private void ForgetLevel()
        {
            _isSavePending = false;
            _gateway.Profile.Snapshot = new LevelSnapshot();
        }

        /// <summary>Saves without a move too: the player may have looked at another part of the board since the last one.</summary>
        internal void HandleFocusChanged(bool hasFocus)
        {
            if (!hasFocus && _session.Board != null)
                SaveLevel();
        }
    }
}
