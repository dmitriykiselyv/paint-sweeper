using System;
using System.Collections;
using System.Collections.Generic;
using App.Core.Board;
using App.Core.Solving;
using App.Core.Tutorial;
using App.Core.Levels;
using App.Gameplay.Board;
using App.Gameplay.Config;
using App.Gameplay.Level;
using App.Gameplay.Tutorial;
using App.Gateways.User;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace App.Tests.Board
{
    /// <summary>Gestures against the real camera maths, on a field of the prototype's phone size.</summary>
    [TestFixture]
    public class BoardInputControllerTests
    {
        private const float Hold = .5f;

        private FeelConfigSO _feel;
        private FakeInput _input;
        private FakeSession _session;
        private FakeBoardView _view;
        private FakeTutorial _tutorial;
        private BoardCameraController _camera;
        private BoardInputController _controller;

        [SetUp]
        public void SetUp()
        {
            _feel = ScriptableObject.CreateInstance<FeelConfigSO>();
            _input = new FakeInput();
            _view = new FakeBoardView();
            _tutorial = new FakeTutorial();
            _camera = new BoardCameraController(new BoardCameraModel(_feel), new FakeCameraView(), _feel);
        }

        [TearDown]
        public void TearDown()
        {
            _controller.Dispose();
            _camera.Dispose();
            Object.DestroyImmediate(_feel);
        }

        [Test]
        public void HoldingPaintsOnceAndLeavesNoCross()
        {
            StartPlaying(size: 20);
            Vector2 finger = OnCell(10, 10);

            _input.Press(0, finger);
            _controller.Advance(Hold);
            _controller.Advance(Hold);
            _input.Release(0, finger);

            Assert.That(_session.Painted, Is.EqualTo(new[] { Cell(10, 10) }));
            Assert.That(_session.Crossed, Is.Empty);
            Assert.That(_view.IsHoldShown, Is.False);
        }

        [Test]
        public void ATapPutsACross()
        {
            StartPlaying(size: 20);
            Vector2 finger = OnCell(10, 10);

            _input.Press(0, finger);
            _controller.Advance(.1f);
            _input.Release(0, finger);

            Assert.That(_session.Crossed, Is.EqualTo(new[] { Cell(10, 10) }));
            Assert.That(_session.Painted, Is.Empty);
        }

        [TestCase(17f, true, TestName = "A finger drifting inside its cell still paints")]
        [TestCase(19f, false, TestName = "A finger drifting too far drags the board")]
        public void Drift(float distance, bool paints)
        {
            StartPlaying(size: 20);
            Vector2 finger = OnCell(10, 10);

            _input.Press(0, finger);
            _input.Move(0, finger + new Vector2(distance, 0f));
            _controller.Advance(Hold);

            Assert.That(_session.Painted.Count == 1, Is.EqualTo(paints));
        }

        [Test]
        public void DraggingMovesTheBoardWithTheFinger()
        {
            StartPlaying(size: 20);
            Vector2 finger = OnCell(10, 10);
            Vector2 before = _camera.Offset;

            _input.Press(0, finger);
            _input.Move(0, finger + new Vector2(30f, -20f));
            _input.Release(0, finger + new Vector2(30f, -20f));

            Assert.That(_camera.Offset - before, Is.EqualTo(new Vector2(30f, -20f)));
            Assert.That(_session.Crossed, Is.Empty);
        }

        [Test]
        public void ATapInTheOverviewFliesInInsteadOfPuttingACross()
        {
            StartPlaying(size: 20);
            _camera.ToggleOverview();
            Vector2 finger = OnCell(3, 3);

            _input.Press(0, finger);
            _controller.Advance(Hold);
            _input.Release(0, finger);

            Assert.That(_camera.IsOverview, Is.False);
            Assert.That(_session.Painted, Is.Empty);
            Assert.That(_session.Crossed, Is.Empty);
        }

        [TestCase(20, TestName = "Zoom goes out and back on a big level")]
        [TestCase(10, TestName = "Zoom goes out and back on a small level")]
        public void ZoomGoesOutAndBack(int size)
        {
            StartPlaying(size);
            float before = _camera.Scale;

            _camera.ToggleOverview();
            Assert.That(_camera.Scale, Is.LessThan(before));

            _camera.ToggleOverview();
            Assert.That(_camera.Scale, Is.EqualTo(before));
        }

        [Test]
        public void ASecondFingerBreaksTheHoldAndZooms()
        {
            StartPlaying(size: 20);
            Vector2 finger = OnCell(10, 10);
            float before = _camera.Scale;

            _input.Press(0, finger);
            _input.Press(1, finger + new Vector2(100f, 0f));
            _input.Move(1, finger + new Vector2(130f, 0f));
            _controller.Advance(Hold);

            Assert.That(_session.Painted, Is.Empty);
            Assert.That(_camera.Scale, Is.EqualTo(before * 1.3f).Within(.001f));
        }

        [Test]
        public void TheFingerLeftAfterAPinchDoesNothing()
        {
            StartPlaying(size: 20);
            Vector2 finger = OnCell(10, 10);

            _input.Press(0, finger);
            _input.Press(1, finger + new Vector2(100f, 0f));
            _input.Release(1, finger + new Vector2(100f, 0f));
            Vector2 settled = _camera.Offset;
            _input.Move(0, finger + new Vector2(40f, 0f));
            _controller.Advance(Hold);
            _input.Release(0, finger + new Vector2(40f, 0f));

            Assert.That(_camera.Offset, Is.EqualTo(settled));
            Assert.That(_session.Painted, Is.Empty);
            Assert.That(_session.Crossed, Is.Empty);
        }

        [UnityTest]
        public IEnumerator ATouchDoesNotCallOffTheFlightToTheFirstMove()
        {
            _feel.Camera.IntroDelay = 0f;
            StartPlaying(size: 20);
            _camera.ShowLevel(_session.Board, flyToStart: true);
            Assert.That(_camera.IsOverview, Is.True);

            _input.Press(0, OnCell(10, 10));
            for (int frame = 0; frame < 30 && _camera.IsOverview; frame++)
                yield return null;

            Assert.That(_camera.IsOverview, Is.False);
        }

        [TestCase(TutorialMove.Paint)]
        [TestCase(TutorialMove.Cross)]
        public void TheTutorialCanForbidAMove(TutorialMove move)
        {
            StartPlaying(size: 3, isTutorial: true);
            _tutorial.Forbidden = move;

            _input.Press(0, OnCell(1, 1));
            if (move == TutorialMove.Paint)
                _controller.Advance(Hold);
            Assert.That(_view.IsHoldShown, Is.EqualTo(move != TutorialMove.Paint));
            _input.Cancel(0);
            _input.Press(0, OnCell(1, 1));
            _controller.Advance(.1f);
            _input.Release(0, OnCell(1, 1));

            Assert.That(_session.Painted, Is.Empty);
            Assert.That(_session.Crossed.Count, Is.EqualTo(move == TutorialMove.Cross ? 0 : 1));
        }

        [Test]
        public void ACanceledTouchIsNotATap()
        {
            StartPlaying(size: 20);

            _input.Press(0, OnCell(10, 10));
            _input.Cancel(0);

            Assert.That(_session.Crossed, Is.Empty);
        }

        [Test]
        public void ATutorialBoardStaysInPlaceAndForgivesDrift()
        {
            StartPlaying(size: 3, isTutorial: true);
            Vector2 finger = OnCell(1, 1) - new Vector2(30f, 0f);
            Vector2 before = _camera.Offset;

            _input.Press(0, finger);
            _input.Move(0, finger + new Vector2(50f, 0f));
            _controller.Advance(Hold);

            Assert.That(_camera.Offset, Is.EqualTo(before));
            Assert.That(_session.Painted, Is.EqualTo(new[] { Cell(1, 1) }));
        }

        private void StartPlaying(int size, bool isTutorial = false)
        {
            var inside = new bool[size * size];
            Array.Fill(inside, true);
            var level = new LevelDefinition("test", "Test", size, size, 1, inside, new int[size * size], new Clue?[size * size]);
            _session = new FakeSession(new BoardState(level), isTutorial);
            _camera.ShowLevel(_session.Board, flyToStart: false);
            if (!isTutorial)
                _camera.FlyToCell(Cell(size / 2, size / 2));

            _controller = new BoardInputController(_input, _camera, _view, _session, _tutorial, _feel);
            _controller.Initialize();
        }

        private int Cell(int x, int y) => y * _session.Board.Level.Width + x;

        private Vector2 OnCell(int x, int y) =>
            _camera.Offset + new Vector2(BoardMetrics.CenterOf(x), BoardMetrics.CenterOf(y)) * _camera.Scale;

        private class FakeCameraView : IBoardCameraView
        {
            public Vector2 FieldSize => new Vector2(390f, 500f);

            public void Show(Vector2 offset, float scale)
            {
            }

            public void FlyTo(Vector2 offset, float scale, float duration)
            {
            }

            public Rect ToScreen(Rect area) => area;
        }

        private class FakeInput : IBoardInputView
        {
            public event Action<int, Vector2> PointerPressed;
            public event Action<int, Vector2> PointerMoved;
            public event Action<int, Vector2> PointerReleased;
            public event Action<int> PointerCanceled;

            public event Action<Vector2, float> Scrolled
            {
                add { }
                remove { }
            }

            public void Press(int id, Vector2 point) => PointerPressed?.Invoke(id, point);
            public void Move(int id, Vector2 point) => PointerMoved?.Invoke(id, point);
            public void Release(int id, Vector2 point) => PointerReleased?.Invoke(id, point);
            public void Cancel(int id) => PointerCanceled?.Invoke(id);
        }

        private class FakeBoardView : IBoardView
        {
            public bool IsHoldShown { get; private set; }

            public void ShowHold(int cell, int color) => IsHoldShown = true;
            public void HideHold() => IsHoldShown = false;

            public void Build(BoardState board, LevelPaletteSO palette)
            {
            }

            public void RefreshAround(int cell)
            {
            }

            public void ShowHighlight(BoardHighlight highlight)
            {
            }

            public void PlayWave(int lastCell, float boardScale)
            {
            }

            public void Hide()
            {
            }

            public void PlayNudge(int cell)
            {
            }

            public void ClearHighlight()
            {
            }

            public void PlayPlaced(int cell, bool isNumberRevealed)
            {
            }

            public void PlayMistake(int cell, IReadOnlyList<int> brokenClues)
            {
            }
        }

        private class FakeTutorial : ITutorialService
        {
            public TutorialMove? Forbidden { get; set; }

            public TutorialStep Step => null;
            public bool HasMovedFreely => false;
            public SolverStep? Ghost => null;

            public bool Allows(TutorialMove move, int cell) => move != Forbidden;
            public bool AllowsColor(int color) => true;

            public void GoOn()
            {
            }
        }

        private class FakeSession : ILevelSessionService
        {
            public FakeSession(BoardState board, bool isTutorial)
            {
                Board = board;
                Entry = new LevelEntry { Tutorial = isTutorial ? new TextAsset("{}") : null };
            }

            public List<int> Painted { get; } = new List<int>();
            public List<int> Crossed { get; } = new List<int>();

            public int LevelIndex => 0;
            public int LevelNumber => 1;
            public LevelEntry Entry { get; }
            public BoardState Board { get; }
            public int Hearts => 3;
            public int SelectedColor => 0;
            public bool IsPlaying => true;

            public void Paint(int cell) => Painted.Add(cell);
            public void ToggleCross(int cell) => Crossed.Add(cell);

            public LevelSnapshot CreateSnapshot() => null;

            public void StartLevel(int index, LevelSnapshot snapshot = null)
            {
            }

            public void Revive(bool isFree)
            {
            }

            public void SelectColor(int color)
            {
            }
        }
    }
}
