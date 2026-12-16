using System;
using System.Threading;
using App.Core.Board;
using App.Core.Hints;
using App.Gameplay.Config;
using App.Gateways.User;
using Cysharp.Threading.Tasks;
using UnityEngine;
using Zenject;

namespace App.Gameplay.Board
{
    public class BoardCameraController : IBoardCameraController, ITickable, IDisposable
    {
        private readonly BoardCameraModel _model;
        private readonly IBoardCameraView _view;
        private readonly FeelConfigSO _feel;

        private CancellationTokenSource _planned;
        private BoardState _board;
        private Vector2? _lastPlaySpot;

        public BoardCameraController(BoardCameraModel model, IBoardCameraView view, FeelConfigSO feel)
        {
            _model = model;
            _view = view;
            _feel = feel;
        }

        public event Action MovedByHand;

        public bool IsOverview => _model.IsOverview;
        public Vector2 Offset => _model.Offset;
        public float Scale => _model.Scale;

        public Rect BoardOnScreen => _view.ToScreen(new Rect(0f, 0f, BoardMetrics.LengthOf(_board.Level.Width),
            BoardMetrics.LengthOf(_board.Level.Height)));

        public void Dispose() => CancelPlanned();

        public void Tick()
        {
            // The field changes with the safe area, the window and the tools row, which tutorial levels do not have.
            if (_board == null || _view.FieldSize == _model.FieldSize)
                return;

            _model.SetFieldSize(_view.FieldSize);
            Show();
        }

        public void ShowLevel(BoardState board, bool flyToStart)
        {
            CancelPlanned();
            _board = board;
            _lastPlaySpot = null;
            _model.SetFieldSize(_view.FieldSize);
            _model.SetBoard(board.Level);
            Show();

            if (!flyToStart)
                return;

            _planned = new CancellationTokenSource();
            FlyToStartAsync(_planned.Token).Forget();
        }

        public void ShowView(CameraSnapshot view)
        {
            if (!view.IsSet)
                return;

            CancelPlanned();
            _model.CenterOn(new Vector2(view.X, view.Y), view.Scale);
            Show();
        }

        public void ShowWhole(float delay = 0f)
        {
            CancelPlanned();
            if (delay <= 0f)
            {
                FlyToWhole();
                return;
            }

            _planned = new CancellationTokenSource();
            FlyToWholeAsync(delay, _planned.Token).Forget();
        }

        public void ShowOverCard(float cardHeight, float drop)
        {
            CancelPlanned();
            _model.ReserveForCard(cardHeight, drop);
            Show();
        }

        public void FlyToCell(int cell)
        {
            int width = _board.Level.Width;
            FlyToPlay(new Vector2(cell % width, cell / width));
        }

        public Rect FlyToArea(Rect area, float spaceAbove, float margin)
        {
            CancelPlanned();
            Rect seenAt = _model.ShowArea(area, spaceAbove, margin);
            Fly();
            return seenAt;
        }

        public void ToggleOverview()
        {
            if (_board == null)
                return;

            // Not IsOverview as in the prototype: there the button zooms out of a small level and never back in.
            if (_model.IsZoomedOut)
            {
                FlyToPlay(_lastPlaySpot ?? FindStartSpot());
                return;
            }

            _lastPlaySpot = _model.CenterCell();
            ShowWhole();
        }

        public void EndFlight() => Show();

        public void Pan(Vector2 offset)
        {
            CancelPlanned();
            _model.Pan(offset);
            Show();
            MovedByHand?.Invoke();
        }

        public void Pinch(Vector2 boardPoint, Vector2 fieldPoint, float scale)
        {
            CancelPlanned();
            _model.Pinch(boardPoint, fieldPoint, scale, _feel.Gestures.PinchRubber);
            Show();
            MovedByHand?.Invoke();
        }

        public void Zoom(Vector2 fieldPoint, float factor)
        {
            CancelPlanned();
            _model.ZoomAt(fieldPoint, _model.Scale * factor);
            Show();
        }

        public void Settle()
        {
            _model.Settle();
            Fly();
        }

        public Vector2 ToBoard(Vector2 fieldPoint) => _model.ToBoard(fieldPoint);
        public int? CellAt(Vector2 fieldPoint) => _model.CellAt(fieldPoint);

        private async UniTask FlyToStartAsync(CancellationToken token)
        {
            await UniTask.Delay(TimeSpan.FromSeconds(_feel.Camera.IntroDelay), cancellationToken: token);
            FlyToPlay(FindStartSpot());
        }

        private Vector2 FindStartSpot()
        {
            (float x, float y) = StartSpotProcessor.FindStartSpot(_board)
                                 ?? (_board.Level.Width * .5f, _board.Level.Height * .5f);
            return new Vector2(x, y);
        }

        private async UniTask FlyToWholeAsync(float delay, CancellationToken token)
        {
            await UniTask.Delay(TimeSpan.FromSeconds(delay), cancellationToken: token);
            FlyToWhole();
        }

        private void FlyToWhole()
        {
            _model.ReserveForCard(0f, 0f);
            Fly();
        }

        private void FlyToPlay(Vector2 cell)
        {
            CancelPlanned();
            _model.CenterOn(cell, _model.PlayScale);
            Fly();
        }

        private void Show() => _view.Show(_model.Offset, _model.Scale);
        private void Fly() => _view.FlyTo(_model.Offset, _model.Scale, _feel.Camera.FlightTime);

        private void CancelPlanned()
        {
            _planned?.Cancel();
            _planned?.Dispose();
            _planned = null;
        }
    }
}
