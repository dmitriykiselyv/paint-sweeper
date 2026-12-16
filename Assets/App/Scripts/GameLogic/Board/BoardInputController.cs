using System;
using System.Collections.Generic;
using App.Core.Tutorial;
using App.Gameplay.Config;
using App.Gameplay.Level;
using App.Gameplay.Tutorial;
using UnityEngine;
using Zenject;

namespace App.Gameplay.Board
{
    /// <summary>Turns fingers into moves: hold paints, tap puts a cross, drag moves the board, pinch zooms.</summary>
    public class BoardInputController : IInitializable, ITickable, IDisposable
    {
        private enum Gesture
        {
            None,
            Press,
            Pinch,
        }

        private const int MaxPointers = 2;

        private readonly IBoardInputView _input;
        private readonly IBoardCameraController _camera;
        private readonly IBoardView _board;
        private readonly ILevelSessionService _session;
        private readonly ITutorialService _tutorial;
        private readonly FeelConfigSO.GestureFeel _feel;

        private readonly Dictionary<int, Vector2> _pointers = new Dictionary<int, Vector2>(MaxPointers);

        private Gesture _gesture;

        private Vector2 _pressPoint;
        private Vector2 _pressOffset;
        private int? _pressedCell;
        private bool _isDragging;
        private bool _isHolding;
        private bool _isPainted;
        private float _heldFor;

        private float _pinchDistance;
        private float _pinchScale;
        private Vector2 _pinchBoardPoint;

        public BoardInputController(IBoardInputView input, IBoardCameraController camera, IBoardView board,
            ILevelSessionService session, ITutorialService tutorial, FeelConfigSO feel)
        {
            _input = input;
            _camera = camera;
            _board = board;
            _session = session;
            _tutorial = tutorial;
            _feel = feel.Gestures;
        }

        // Tutorial boards are whole on the screen, moving them would only take them from their place.
        private bool IsBoardFixed => _session.Entry.IsTutorial;

        public void Initialize()
        {
            _input.PointerPressed += HandlePressed;
            _input.PointerMoved += HandleMoved;
            _input.PointerReleased += HandleReleased;
            _input.PointerCanceled += HandleCanceled;
            _input.Scrolled += HandleScrolled;
        }

        public void Dispose()
        {
            _input.PointerPressed -= HandlePressed;
            _input.PointerMoved -= HandleMoved;
            _input.PointerReleased -= HandleReleased;
            _input.PointerCanceled -= HandleCanceled;
            _input.Scrolled -= HandleScrolled;
        }

        public void Tick() => Advance(Time.deltaTime);

        internal void Advance(float deltaTime)
        {
            if (!_isHolding)
                return;

            _heldFor += deltaTime;
            if (_heldFor < _feel.HoldTime)
                return;

            StopHolding();
            _isPainted = true;
            _session.Paint(_pressedCell.Value);
        }

        private void HandlePressed(int id, Vector2 point)
        {
            if (!_session.IsPlaying || _pointers.Count == MaxPointers)
                return;

            _pointers[id] = point;
            _camera.EndFlight();
            if (_pointers.Count == MaxPointers)
                StartPinch();
            else
                StartPress(point);
        }

        private void HandleMoved(int id, Vector2 point)
        {
            if (!_pointers.ContainsKey(id))
                return;

            _pointers[id] = point;
            if (_gesture == Gesture.Pinch)
                MovePinch();
            else if (_gesture == Gesture.Press)
                MovePress(point);
        }

        private void HandleReleased(int id, Vector2 point)
        {
            if (!_pointers.Remove(id))
                return;

            if (_gesture == Gesture.Press && !_isDragging && !_isPainted && _pressedCell is { } cell)
            {
                if (_camera.IsOverview)
                    _camera.FlyToCell(cell);
                else if (_tutorial.Allows(TutorialMove.Cross, cell))
                    _session.ToggleCross(cell);
            }

            EndGesture();
        }

        private void HandleCanceled(int id)
        {
            if (_pointers.Remove(id))
                EndGesture();
        }

        private void HandleScrolled(Vector2 point, float delta)
        {
            if (_session.IsPlaying && !IsBoardFixed && _gesture == Gesture.None)
                _camera.Zoom(point, Mathf.Exp(delta * _feel.WheelZoom));
        }

        private void StartPress(Vector2 point)
        {
            _gesture = Gesture.Press;
            _pressPoint = point;
            _pressOffset = _camera.Offset;
            _pressedCell = _camera.CellAt(point);
            _isDragging = false;
            _isPainted = false;

            if (_camera.IsOverview || !(_pressedCell is { } cell) || !_session.Board.IsEmpty(cell))
                return;
            if (!_tutorial.Allows(TutorialMove.Paint, cell))
                return;

            _isHolding = true;
            _heldFor = 0f;
            _board.ShowHold(cell, _session.SelectedColor);
        }

        private void MovePress(Vector2 point)
        {
            Vector2 moved = point - _pressPoint;
            if (!_isDragging && moved.magnitude > DragThreshold(point))
            {
                _isDragging = true;
                StopHolding();
            }

            if (_isDragging && !IsBoardFixed)
                _camera.Pan(_pressOffset + moved);
        }

        /// <summary>
        /// A finger drifts while it holds, a thumb most of all, so a hold forgives more than a tap as long as it stays on
        /// its cell. Where the board does not move anyway, only leaving the cell breaks the hold.
        /// </summary>
        private float DragThreshold(Vector2 point)
        {
            if (!_isHolding || _camera.CellAt(point) != _pressedCell)
                return _feel.DragSlop;

            return IsBoardFixed ? float.PositiveInfinity : _feel.HoldSlop;
        }

        private void StartPinch()
        {
            StopHolding();
            _gesture = Gesture.None;
            if (IsBoardFixed)
                return;

            (Vector2 middle, float distance) = MeasurePinch();
            if (distance <= 0f)
                return;

            _gesture = Gesture.Pinch;
            _pinchDistance = distance;
            _pinchScale = _camera.Scale;
            _pinchBoardPoint = _camera.ToBoard(middle);
        }

        private void MovePinch()
        {
            (Vector2 middle, float distance) = MeasurePinch();
            _camera.Pinch(_pinchBoardPoint, middle, _pinchScale * distance / _pinchDistance);
        }

        private (Vector2 Middle, float Distance) MeasurePinch()
        {
            Vector2 sum = Vector2.zero;
            Vector2 difference = Vector2.zero;
            foreach (Vector2 point in _pointers.Values)
            {
                sum += point;
                difference = point - difference;
            }

            return (sum * .5f, difference.magnitude);
        }

        /// <summary>A finger left after a pinch does nothing until it is lifted: it would otherwise drag or paint by accident.</summary>
        private void EndGesture()
        {
            StopHolding();
            if (_gesture == Gesture.Pinch)
                _camera.Settle();
            _gesture = Gesture.None;
        }

        private void StopHolding()
        {
            if (!_isHolding)
                return;

            _isHolding = false;
            _board.HideHold();
        }
    }
}
