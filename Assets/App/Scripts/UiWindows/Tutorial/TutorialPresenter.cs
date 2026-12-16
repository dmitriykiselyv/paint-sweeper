using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using App.Core.Board;
using App.Core.Levels;
using App.Core.Tutorial;
using App.Gameplay.Board;
using App.Gameplay.Config;
using App.Gameplay.Level;
using App.Gameplay.Level.Signals;
using App.Gameplay.Tutorial;
using App.Gameplay.Tutorial.Signals;
using App.UI.Hud;
using UnityEngine;
using Zenject;

namespace App.UI.Tutorial
{
    /// <summary>Shows the steps of the tutorial: the card, the lit cells, the hand and the palette.</summary>
    public class TutorialPresenter : IInitializable, IDisposable
    {
        private static readonly Regex NumberInText = new Regex(@"<b>(\d+)</b>");

        private readonly ITutorialService _tutorial;
        private readonly ILevelSessionService _session;
        private readonly IBoardView _board;
        private readonly IBoardHighlightView _highlight;
        private readonly IBoardCameraController _camera;
        private readonly ITutorialCardView _card;
        private readonly ITutorialHandView _hand;
        private readonly HudView _hud;
        private readonly FeelConfigSO _feel;
        private readonly SignalBus _signalBus;

        public TutorialPresenter(ITutorialService tutorial, ILevelSessionService session, IBoardView board,
            IBoardHighlightView highlight, IBoardCameraController camera, ITutorialCardView card, ITutorialHandView hand,
            HudView hud, FeelConfigSO feel, SignalBus signalBus)
        {
            _tutorial = tutorial;
            _session = session;
            _board = board;
            _highlight = highlight;
            _camera = camera;
            _card = card;
            _hand = hand;
            _hud = hud;
            _feel = feel;
            _signalBus = signalBus;
        }

        private LevelDefinition Level => _session.Board.Level;
        private LevelPaletteSO Palette => _session.Entry.Palette;

        public void Initialize()
        {
            _signalBus.Subscribe<LevelStartedSignal>(HandleLevelStarted);
            _signalBus.Subscribe<TutorialStepStartedSignal>(HandleStepStarted);
            _signalBus.Subscribe<TutorialProgressedSignal>(HandleProgressed);
            _signalBus.Subscribe<TutorialRefusedSignal>(HandleRefused);
            _signalBus.Subscribe<TutorialEndedSignal>(HandleEnded);
            _card.ButtonClicked += _tutorial.GoOn;
        }

        public void Dispose()
        {
            _signalBus.TryUnsubscribe<LevelStartedSignal>(HandleLevelStarted);
            _signalBus.TryUnsubscribe<TutorialStepStartedSignal>(HandleStepStarted);
            _signalBus.TryUnsubscribe<TutorialProgressedSignal>(HandleProgressed);
            _signalBus.TryUnsubscribe<TutorialRefusedSignal>(HandleRefused);
            _signalBus.TryUnsubscribe<TutorialEndedSignal>(HandleEnded);
            _card.ButtonClicked -= _tutorial.GoOn;
        }

        /// <summary>The board takes its place over the tallest card of the level before the first card comes.</summary>
        private void HandleLevelStarted()
        {
            if (!_session.Entry.IsTutorial)
                return;

            var contents = new List<CardContent>();
            foreach (TutorialStep step in TutorialParser.ParseSteps(_session.Entry.Tutorial.text, Level))
            {
                contents.Add(CreateContent(step));
                if (step.Kind == TutorialStepKind.Free)
                    contents.Add(new CardContent(NoneLeftText(0), step.Reminder, hasButton: false));
            }

            _camera.ShowOverCard(_card.FitHeight(contents), Level.FieldDrop ?? _feel.Camera.CardDrop);
        }

        private void HandleStepStarted(TutorialStepStartedSignal signal)
        {
            float delay = signal.IsFirst ? _feel.Tutorial.FirstCardDelay : 0f;
            _card.Show(CreateContent(_tutorial.Step), delay);
            ShowOnBoard(delay);
        }

        private void HandleProgressed()
        {
            if (_tutorial.Step.Kind == TutorialStepKind.Free)
                ShowFreeCard();
            ShowOnBoard(0f);
        }

        private void HandleRefused(TutorialRefusedSignal signal)
        {
            if (signal.Color != TutorialStep.None)
                _hud.NudgeColor(signal.Color);
            else if (signal.Move == TutorialMove.Cross)
                _board.PlayNudge(signal.Cell);
            else if (_tutorial.Step?.Kind == TutorialStepKind.Info)
                _card.PokeButton();
        }

        private void HandleEnded()
        {
            _card.Hide();
            _hand.Hide();
            _highlight.Hide();
            _board.ClearHighlight();
            _hud.SetPaletteHighlighted(false);
        }

        private void ShowOnBoard(float delay)
        {
            TutorialStep step = _tutorial.Step;
            int next = step.FindNextCell(_session.Board);
            bool needsColor = step.Color != TutorialStep.None && step.Color != _session.SelectedColor;

            BoardHighlight highlight = CreateHighlight(step, needsColor ? TutorialStep.None : next);
            _board.ShowHighlight(highlight);
            _highlight.ShowMarks(highlight, _tutorial.Ghost?.Color ?? 0, Palette, Level.Width);

            // Nothing to look at - no veil: the board would only look broken.
            bool isVeiled = step.Kind != TutorialStepKind.Free && (step.Highlight.Count > 0 || step.Subject != TutorialStep.None);
            _highlight.ShowVeil(isVeiled ? _feel.Tutorial.VeilAlpha : 0f);

            _hud.SetPaletteHighlighted(step.WaitsForPalette || needsColor);
            if (step.WaitsForPalette)
                _hand.PointAtSwatch(_hud.SwatchOf(step.ColorAfter), delay);
            else if (needsColor)
                _hand.PointAtSwatch(_hud.SwatchOf(step.Color), delay);
            else if (next != TutorialStep.None)
                _hand.PointAtBoard(BoardMetrics.CenterOfCell(next, Level.Width), step.Move, delay);
            else
                _hand.Hide();
        }

        private BoardHighlight CreateHighlight(TutorialStep step, int target)
        {
            BoardState board = _session.Board;
            if (step.Kind == TutorialStepKind.Free)
            {
                return _tutorial.Ghost is { } ghost
                    ? new BoardHighlight { ToPaint = new[] { ghost.Cell } }
                    : new BoardHighlight();
            }

            var highlight = new BoardHighlight { Lit = step.Highlight };
            if (target != TutorialStep.None)
                highlight.Targets = new[] { target };

            if (step.Subject == TutorialStep.None)
            {
                // Without a number to look at, the cells themselves are what the card talks about.
                if (step.Kind == TutorialStepKind.Info)
                    highlight.Targets = step.Highlight;
                return highlight;
            }

            highlight.Numbers = new[] { step.Subject };
            highlight.Counted = BoardHighlight.FindCounted(board, highlight.Numbers, Level.ClueAt(step.Subject).Value.Color);
            return highlight;
        }

        private CardContent CreateContent(TutorialStep step)
        {
            string text = step.Text;
            if (step.Subject != TutorialStep.None)
            {
                Color32 color = Palette.Colors[Level.ClueAt(step.Subject).Value.Color];
                text = NumberInText.Replace(text, match => _card.TextStyle.Number(int.Parse(match.Groups[1].Value), color));
            }

            return new CardContent(text, step.Reminder, step.Kind == TutorialStepKind.Info && !step.WaitsForPalette);
        }

        /// <summary>
        /// The text goes after the first move, the reminder stays. When the chosen colour has no cells left, the card says
        /// so: the player changes the colour without being led by the hand.
        /// </summary>
        private void ShowFreeCard()
        {
            TutorialStep step = _tutorial.Step;
            string text = HasCellsOfColor(_session.SelectedColor)
                ? _tutorial.HasMovedFreely ? string.Empty : step.Text
                : NoneLeftText(_session.SelectedColor);

            var content = new CardContent(text, step.Reminder, hasButton: false);
            if (content.IsEmpty)
                _card.Hide();
            else
                _card.Show(content);
        }

        private bool HasCellsOfColor(int color)
        {
            for (int cell = 0; cell < Level.CellCount; cell++)
            {
                if (_session.Board.IsEmpty(cell) && Level.SolutionAt(cell) == color)
                    return true;
            }

            return _session.Board.IsSolved;
        }

        private string NoneLeftText(int color) =>
            $"None of the remaining tiles are {_card.TextStyle.Swatch(Palette.Colors[color])} {Palette.NameOf(color)}.\nPick another colour below.";
    }
}
