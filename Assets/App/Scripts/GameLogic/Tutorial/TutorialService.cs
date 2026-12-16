using System;
using System.Collections.Generic;
using App.Core.Solving;
using App.Core.Tutorial;
using App.Gameplay.Config;
using App.Gameplay.Level;
using App.Gameplay.Level.Signals;
using App.Gameplay.Tutorial.Signals;
using UnityEngine;
using Zenject;

namespace App.Gameplay.Tutorial
{
    public class TutorialService : ITutorialService, IInitializable, ITickable, IDisposable
    {
        private const int BeforeFirst = -1;

        private readonly ILevelSessionService _session;
        private readonly FeelConfigSO.TutorialFeel _feel;
        private readonly SignalBus _signalBus;

        private IReadOnlyList<TutorialStep> _steps;
        private int _index;
        private float? _goesOnIn;
        private float _idleFor;
        private int _mistakes;

        public TutorialService(ILevelSessionService session, FeelConfigSO feel, SignalBus signalBus)
        {
            _session = session;
            _feel = feel.Tutorial;
            _signalBus = signalBus;
        }

        public TutorialStep Step => _steps == null || _index == BeforeFirst ? null : _steps[_index];
        public bool HasMovedFreely { get; private set; }
        public SolverStep? Ghost { get; private set; }

        private bool IsFree => Step?.Kind == TutorialStepKind.Free;

        public void Initialize()
        {
            _signalBus.Subscribe<LevelStartedSignal>(HandleStarted);
            _signalBus.Subscribe<LevelCompletedSignal>(End);
            _signalBus.Subscribe<CellPaintedSignal>(HandleMoved);
            _signalBus.Subscribe<CellCrossedSignal>(HandleMoved);
            _signalBus.Subscribe<MistakeMadeSignal>(HandleMistake);
            _signalBus.Subscribe<ColorSelectedSignal>(HandleColorSelected);
        }

        public void Dispose()
        {
            _signalBus.TryUnsubscribe<LevelStartedSignal>(HandleStarted);
            _signalBus.TryUnsubscribe<LevelCompletedSignal>(End);
            _signalBus.TryUnsubscribe<CellPaintedSignal>(HandleMoved);
            _signalBus.TryUnsubscribe<CellCrossedSignal>(HandleMoved);
            _signalBus.TryUnsubscribe<MistakeMadeSignal>(HandleMistake);
            _signalBus.TryUnsubscribe<ColorSelectedSignal>(HandleColorSelected);
        }

        public void Tick() => Advance(Time.deltaTime);

        public bool Allows(TutorialMove move, int cell)
        {
            if (_steps == null)
                return true;

            TutorialAnswer answer = Step?.Judge(move, cell, _session.SelectedColor, _session.Board) ?? TutorialAnswer.Refused;
            if (answer == TutorialAnswer.Allowed)
                return true;

            _signalBus.Fire(new TutorialRefusedSignal
            {
                Move = move,
                Cell = cell,
                Color = answer == TutorialAnswer.WrongColor ? Step.Color : TutorialStep.None,
            });
            return false;
        }

        public bool AllowsColor(int color)
        {
            if (_steps == null || Step != null && Step.AllowsColor(color))
                return true;

            _signalBus.Fire(new TutorialRefusedSignal { Cell = TutorialStep.None, Color = color });
            return false;
        }

        public void GoOn()
        {
            if (Step is { Kind: TutorialStepKind.Info, WaitsForPalette: false })
                MoveTo(_index + 1);
        }

        internal void Advance(float deltaTime)
        {
            if (_goesOnIn.HasValue)
            {
                _goesOnIn -= deltaTime;
                if (_goesOnIn <= 0f)
                    MoveTo(_index + 1);
                return;
            }

            if (!IsFree || Ghost.HasValue)
                return;

            _idleFor += deltaTime;
            if (_idleFor >= _feel.GhostIdleTime)
                ShowGhost();
        }

        private void HandleStarted()
        {
            End();
            if (!_session.Entry.IsTutorial)
                return;

            _steps = TutorialParser.ParseSteps(_session.Entry.Tutorial.text, _session.Board.Level);
            _index = BeforeFirst;
            _goesOnIn = _feel.StartDelay;
        }

        private void MoveTo(int index)
        {
            _goesOnIn = null;
            if (Step != null && Step.ColorAfter != TutorialStep.None)
                _session.SelectColor(Step.ColorAfter);

            if (index >= _steps.Count)
            {
                End();
                return;
            }

            _index = index;
            ForgetTrouble();
            _signalBus.Fire(new TutorialStepStartedSignal { IsFirst = index == 0 });
        }

        private void HandleMoved()
        {
            TutorialStep step = Step;
            if (step == null)
                return;

            if (step.Kind == TutorialStepKind.Action)
            {
                MoveTo(_index + 1);
                return;
            }

            if (step.Kind == TutorialStepKind.Goal && step.IsGoalReached(_session.Board))
                _goesOnIn ??= PauseAfter(step);

            HasMovedFreely = step.Kind == TutorialStepKind.Free;
            ForgetTrouble();
            _signalBus.Fire(new TutorialProgressedSignal());
        }

        private void HandleColorSelected(ColorSelectedSignal signal)
        {
            if (Step is { WaitsForPalette: true } step && signal.Color == step.ColorAfter)
                MoveTo(_index + 1);
            else if (Step != null)
                _signalBus.Fire(new TutorialProgressedSignal());
        }

        private void HandleMistake()
        {
            if (!IsFree)
                return;

            _idleFor = 0f;
            if (++_mistakes >= _feel.GhostMistakes)
                ShowGhost();
        }

        private void ShowGhost()
        {
            _mistakes = 0;
            Ghost = LogicSolver.FindMove(_session.Board);
            if (Ghost.HasValue)
                _signalBus.Fire(new TutorialProgressedSignal());
            else
                _idleFor = 0f;
        }

        private void ForgetTrouble()
        {
            _idleFor = 0f;
            _mistakes = 0;
            Ghost = null;
        }

        private void End()
        {
            if (_steps == null)
                return;

            _steps = null;
            _goesOnIn = null;
            HasMovedFreely = false;
            ForgetTrouble();
            _signalBus.Fire(new TutorialEndedSignal());
        }

        /// <summary>The player gets to see what the last move has done: a number takes longer, it fades.</summary>
        private float PauseAfter(TutorialStep goal)
        {
            if (goal.GoalClue != TutorialStep.None)
                return _feel.NumberGoalPause;

            return goal.Move == TutorialMove.Cross ? _feel.CrossGoalPause : _feel.PaintGoalPause;
        }
    }
}
