using System;
using System.Collections.Generic;
using App.Core.Tutorial;
using App.Gameplay.Board;
using App.Gameplay.Config;
using App.Gameplay.Hints.Signals;
using App.Gameplay.Level;
using App.Gameplay.Level.Signals;
using UnityEngine;
using Zenject;

namespace App.UI.Tutorial
{
    /// <summary>
    /// The card about gestures on the first usual level. It goes away after a while or as soon as the player moves the board
    /// or makes a move: whoever does that already knows how.
    /// </summary>
    public class LevelTipPresenter : IInitializable, ITickable, IDisposable
    {
        private readonly ILevelSessionService _session;
        private readonly ILevelProgressService _progress;
        private readonly IBoardCameraController _camera;
        private readonly ITutorialCardView _card;
        private readonly LevelCatalogSO _catalog;
        private readonly FeelConfigSO _feel;
        private readonly SignalBus _signalBus;

        private float _timeLeft;

        public LevelTipPresenter(ILevelSessionService session, ILevelProgressService progress, IBoardCameraController camera,
            ITutorialCardView card, LevelCatalogSO catalog, FeelConfigSO feel, SignalBus signalBus)
        {
            _session = session;
            _progress = progress;
            _camera = camera;
            _card = card;
            _catalog = catalog;
            _feel = feel;
            _signalBus = signalBus;
        }

        public void Initialize()
        {
            _signalBus.Subscribe<LevelStartedSignal>(HandleLevelStarted);
            _signalBus.Subscribe<CellPaintedSignal>(Hide);
            _signalBus.Subscribe<CellCrossedSignal>(Hide);
            _signalBus.Subscribe<MistakeMadeSignal>(Hide);
            _signalBus.Subscribe<HintShownSignal>(Hide);
            _camera.MovedByHand += Hide;
        }

        public void Dispose()
        {
            _signalBus.TryUnsubscribe<LevelStartedSignal>(HandleLevelStarted);
            _signalBus.TryUnsubscribe<CellPaintedSignal>(Hide);
            _signalBus.TryUnsubscribe<CellCrossedSignal>(Hide);
            _signalBus.TryUnsubscribe<MistakeMadeSignal>(Hide);
            _signalBus.TryUnsubscribe<HintShownSignal>(Hide);
            _camera.MovedByHand -= Hide;
        }

        public void Tick()
        {
            if (_timeLeft <= 0f)
                return;

            _timeLeft -= Time.deltaTime;
            if (_timeLeft <= 0f)
                _card.Hide();
        }

        private void HandleLevelStarted()
        {
            Hide();

            // A player who starts the level again has seen it.
            if (FindTip() is not { } tip || _progress.AttemptsOf(_session.Board.Level.Id) > 1)
                return;

            var content = new CardContent(tip.Text, tip.Reminder, hasButton: false);
            _card.FitHeight(new[] { content });
            _card.Show(content, _feel.Tutorial.TipDelay);
            _timeLeft = _feel.Tutorial.TipDelay + tip.Time;
        }

        private LevelTip FindTip()
        {
            if (_session.Entry.IsTutorial || _catalog.Tips == null)
                return null;

            IReadOnlyList<LevelTip> tips = TutorialParser.ParseTips(_catalog.Tips.text);
            int index = _session.LevelIndex - _catalog.Levels.FindIndex(static level => !level.IsTutorial);
            return index < tips.Count ? tips[index] : null;
        }

        private void Hide()
        {
            if (_timeLeft <= 0f)
                return;

            _timeLeft = 0f;
            _card.Hide();
        }
    }
}
