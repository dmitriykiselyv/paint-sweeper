using System;
using App.Core.Levels;
using App.Gameplay.Board;
using App.Gameplay.Config;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace App.Tests.Board
{
    [TestFixture]
    public class BoardCameraModelTests
    {
        private static readonly Vector2 Field = new Vector2(390f, 500f);

        private FeelConfigSO _feel;
        private BoardCameraModel _model;

        [SetUp]
        public void SetUp()
        {
            _feel = ScriptableObject.CreateInstance<FeelConfigSO>();
            _model = new BoardCameraModel(_feel);
            _model.SetFieldSize(Field);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_feel);

        [Test]
        public void AFitBoardIsWholeAndCentred()
        {
            _model.SetBoard(Board(30, 20));

            Vector2 size = new Vector2(BoardMetrics.LengthOf(30), BoardMetrics.LengthOf(20)) * _model.Scale;
            Assert.That(size.x, Is.EqualTo(Field.x - 24f).Within(.01f));
            Assert.That(_model.Offset.x, Is.EqualTo(12f).Within(.01f));
            Assert.That(_model.Offset.y, Is.EqualTo((Field.y - size.y) * .5f).Within(.01f));
            Assert.That(_model.IsOverview, Is.True);
        }

        [Test]
        public void ASmallBoardHasNoOverview()
        {
            _model.SetBoard(Board(5, 5));

            Assert.That(_model.IsOverview, Is.False);
        }

        [TestCase(0, 0)]
        [TestCase(29, 0)]
        [TestCase(7, 19)]
        public void AFlightBringsTheCellUnderTheFinger(int x, int y)
        {
            _model.SetBoard(Board(30, 20));

            _model.CenterOn(new Vector2(x, y), _model.PlayScale);

            Vector2 seenAt = _model.Offset + new Vector2(BoardMetrics.CenterOf(x), BoardMetrics.CenterOf(y)) * _model.Scale;
            Assert.That(new Rect(Vector2.zero, Field).Contains(seenAt), Is.True, $"The cell is at {seenAt}.");
            Assert.That(_model.CellAt(seenAt), Is.EqualTo(y * 30 + x));
        }

        [TestCase(0, 0, 3, 3, TestName = "A hint in the corner of the board is in view with its card")]
        [TestCase(10, 8, 5, 4, TestName = "A hint in the middle of the board is in view with its card")]
        [TestCase(2, 2, 14, 12, TestName = "A hint too big for the play scale is shown smaller")]
        public void AHintIsInView(int x, int y, int width, int height)
        {
            const float card = 110f;
            _model.SetBoard(Board(30, 20));
            Rect area = BoardMetrics.AreaOf(new[] { y * 30 + x, (y + height - 1) * 30 + x + width - 1 }, 30, 5f);

            Rect seenAt = _model.ShowArea(area, card, 8f);

            Assert.That(seenAt.xMin, Is.GreaterThanOrEqualTo(0f));
            Assert.That(seenAt.xMax, Is.LessThanOrEqualTo(Field.x));
            Assert.That(seenAt.yMin, Is.GreaterThanOrEqualTo(0f));
            Assert.That(seenAt.yMax, Is.LessThanOrEqualTo(Field.y));
            Assert.That(Mathf.Max(Field.y - seenAt.yMax, seenAt.yMin), Is.GreaterThanOrEqualTo(card), "No room for the card.");
        }

        [Test]
        public void TheBoardCannotBeDraggedAway()
        {
            _model.SetBoard(Board(30, 20));
            _model.CenterOn(new Vector2(15, 10), _model.PlayScale);

            _model.Pan(new Vector2(5000f, -50000f));

            Assert.That(_model.Offset.x, Is.EqualTo(80f));
            Assert.That(_model.Offset.y + BoardMetrics.LengthOf(20) * _model.Scale, Is.EqualTo(Field.y - 80f).Within(.01f));
        }

        [Test]
        public void APinchKeepsThePointBetweenTheFingers()
        {
            _model.SetBoard(Board(30, 20));
            _model.CenterOn(new Vector2(15, 10), _model.PlayScale);
            var fingers = new Vector2(200f, 240f);
            Vector2 point = _model.ToBoard(fingers);

            _model.Pinch(point, fingers + new Vector2(10f, 5f), 1.6f, .4f);

            Assert.That(Vector2.Distance(_model.ToBoard(fingers + new Vector2(10f, 5f)), point), Is.LessThan(.01f));
            Assert.That(_model.Scale, Is.EqualTo(1.6f));
        }

        [Test]
        public void APinchStopsAtTheLimits()
        {
            _model.SetBoard(Board(30, 20));

            _model.Pinch(Vector2.zero, Vector2.zero, 100f, .4f);
            Assert.That(_model.Scale, Is.EqualTo(2.4f));

            _model.Pinch(Vector2.zero, Vector2.zero, .0001f, .4f);
            Assert.That(_model.Scale, Is.EqualTo(_model.FitScale));
        }

        [Test]
        public void PastTheEdgeAPinchFollowsPartOfTheWayAndComesBack()
        {
            _model.SetBoard(Board(30, 20));

            _model.Pinch(Vector2.zero, new Vector2(180f, 0f), 1.5f, .4f);
            Assert.That(_model.Offset.x, Is.EqualTo(80f + 100f * .4f).Within(.01f));

            _model.Settle();
            Assert.That(_model.Offset.x, Is.EqualTo(80f));
        }

        [TestCase(20, 12)]
        [TestCase(8, 14)]
        [TestCase(8, 7, TestName = "The board of level 4 does not jump")]
        public void APinchNeverMakesTheBoardJump(int width, int height)
        {
            const float step = .002f;
            _model.SetBoard(Board(width, height));
            var fingers = new Vector2(120f, 130f);
            Vector2 point = _model.ToBoard(fingers);
            Vector2 previous = _model.Offset;

            for (float scale = _model.Scale; scale < 2.4f; scale += step)
            {
                _model.Pinch(point, fingers, scale, .4f);

                // Nothing on the board moves faster than its far end would with one corner held still.
                float fastest = step * 2f * Mathf.Max(BoardMetrics.LengthOf(width), BoardMetrics.LengthOf(height));
                Assert.That((_model.Offset - previous).magnitude, Is.LessThan(fastest), $"At the scale {scale}.");
                previous = _model.Offset;
            }
        }

        /// <summary>Measured on a phone: here the prototype moves the board by 41 pixels within a frame.</summary>
        [Test]
        public void TheCellBetweenTheFingersStaysThereOnTheWayIn()
        {
            _model.SetBoard(Board(8, 7));
            _model.CenterOn(new Vector2(4, 3), _model.PlayScale);
            var fingers = new Vector2(115f, 190f);
            Vector2 point = _model.ToBoard(fingers);

            for (float scale = _model.Scale; scale < 2.4f; scale += .01f)
            {
                _model.Pinch(point, fingers, scale, 0f);
                Assert.That(_model.ToBoard(fingers).y, Is.EqualTo(point.y).Within(1f), $"At the scale {scale}.");
            }
        }

        [Test]
        public void TheCellInTheMiddleStaysThereWhenTheFieldChanges()
        {
            _model.SetBoard(Board(30, 20));
            _model.CenterOn(new Vector2(14, 9), _model.PlayScale);

            _model.SetFieldSize(new Vector2(390f, 420f));

            Assert.That(Vector2.Distance(_model.CenterCell(), new Vector2(14, 9)), Is.LessThan(.01f));
        }

        [Test]
        public void AGapBetweenCellsIsNotACell()
        {
            _model.SetBoard(Board(3, 3));

            Vector2 gap = _model.Offset + new Vector2(BoardMetrics.CellSize + 1.5f, 20f) * _model.Scale;

            Assert.That(_model.CellAt(gap), Is.Null);
            Assert.That(_model.CellAt(Vector2.zero), Is.Null);
        }

        [Test]
        public void AWholeBoardStaysWholeWhenTheFieldChanges()
        {
            _model.SetBoard(Board(30, 20));

            _model.SetFieldSize(new Vector2(390f, 300f));

            Assert.That(_model.Scale, Is.EqualTo(_model.FitScale));
            Assert.That(BoardMetrics.LengthOf(20) * _model.Scale, Is.LessThanOrEqualTo(276.01f));
        }

        private static LevelDefinition Board(int width, int height)
        {
            var inside = new bool[width * height];
            Array.Fill(inside, true);
            return new LevelDefinition("test", "Test", width, height, 1, inside, new int[inside.Length], new Clue?[inside.Length]);
        }
    }
}
