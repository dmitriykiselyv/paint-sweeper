using System;
using App.Core.Board;
using App.Core.Hints;
using App.Gameplay.Board;
using App.Gameplay.Config;
using App.Gameplay.Hints;
using App.Gameplay.Hints.Signals;
using App.Gameplay.Level;
using UnityEngine;
using Zenject;

namespace App.UI.HintCard
{
    /// <summary>Shows a hint: lights its cells up on the board, brings them into view and explains the move beside them.</summary>
    public class HintPresenter : IInitializable, IDisposable
    {
        private readonly IHintService _hints;
        private readonly ILevelSessionService _session;
        private readonly IBoardView _board;
        private readonly IBoardHighlightView _highlight;
        private readonly IBoardCameraController _camera;
        private readonly IHintCardView _card;
        private readonly FeelConfigSO.HintFeel _feel;
        private readonly SignalBus _signalBus;

        private Rect _area;
        private string _text;

        public HintPresenter(IHintService hints, ILevelSessionService session, IBoardView board, IBoardHighlightView highlight,
            IBoardCameraController camera, IHintCardView card, FeelConfigSO feel, SignalBus signalBus)
        {
            _hints = hints;
            _session = session;
            _board = board;
            _highlight = highlight;
            _camera = camera;
            _card = card;
            _feel = feel.Hints;
            _signalBus = signalBus;
        }

        public void Initialize()
        {
            _signalBus.Subscribe<HintShownSignal>(HandleShown);
            _signalBus.Subscribe<HintProgressedSignal>(HandleProgressed);
            _signalBus.Subscribe<HintClosedSignal>(HandleClosed);
        }

        public void Dispose()
        {
            _signalBus.TryUnsubscribe<HintShownSignal>(HandleShown);
            _signalBus.TryUnsubscribe<HintProgressedSignal>(HandleProgressed);
            _signalBus.TryUnsubscribe<HintClosedSignal>(HandleClosed);
        }

        private void HandleShown(HintShownSignal signal)
        {
            // Asked for again, the hint comes back with the same words and frame: they describe the whole move.
            if (!signal.IsRepeated)
                ShowOnBoard();

            float cardHeight = _card.Show(_text);
            _card.PlaceBeside(_camera.FlyToArea(_area, cardHeight + _feel.CardGap, _feel.ScreenMargin));
        }

        private void ShowOnBoard()
        {
            Hint hint = _hints.Current;
            BoardState board = _session.Board;
            LevelPaletteSO palette = _session.Entry.Palette;
            BoardHighlight highlight = HintHighlight.Create(hint, board);

            _text = HintTextBuilder.Build(hint, board, palette, _card.TextStyle);
            _area = BoardMetrics.AreaOf(highlight.Cells, board.Level.Width, _feel.FrameMargin);
            _highlight.ShowVeil(_feel.VeilAlpha);
            _highlight.ShowFrame(_area, palette.Ink);
            ShowHighlight(highlight);
        }

        /// <summary>After the first hinted cell the words are no longer needed. What is left to paint stays lit.</summary>
        private void HandleProgressed()
        {
            BoardHighlight highlight = HintHighlight.Create(_hints.Current, _session.Board);
            if (highlight.ToPaint.Count < _hints.Current.Cells.Count)
                _card.Hide();
            ShowHighlight(highlight);
        }

        private void HandleClosed()
        {
            _card.Hide();
            _highlight.Hide();
            _board.ClearHighlight();
        }

        private void ShowHighlight(BoardHighlight highlight)
        {
            _board.ShowHighlight(highlight);
            _highlight.ShowMarks(highlight, _hints.Current.Color, _session.Entry.Palette, _session.Board.Level.Width);
        }
    }
}
