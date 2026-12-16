using App.Core.Board;
using App.Core.Levels;
using NUnit.Framework;

namespace App.Tests.Core
{
    [TestFixture]
    public class BoardStateTests
    {
        private const int Red = 0;
        private const int Blue = 1;

        // Cells 0..2 in a row: a red 1, an empty red cell, an empty blue cell with a sleeping number.
        private static BoardState CreateBoard(bool allowsCrosses = true) => new BoardState(new LevelDefinition(
            "test", "Test", width: 3, height: 1, colorCount: 2,
            inside: new[] { true, true, true },
            solution: new[] { Red, Red, Blue },
            clues: new Clue?[] { new Clue(Red, 1, false), null, new Clue(Blue, 0, true) },
            allowsCrosses: allowsCrosses));

        [Test]
        public void AWrongColourLeavesTheCellEmptyAndCrossesTheColourOut()
        {
            BoardState board = CreateBoard();

            Assert.That(board.Paint(1, Blue), Is.EqualTo(PaintResult.Wrong));

            Assert.That(board.IsEmpty(1));
            Assert.That(board.HasCross(1, Blue));
            Assert.That(board.HasCross(1, Red), Is.False);
        }

        [Test]
        public void WithoutCrossesAWrongColourLeavesNoTrace()
        {
            BoardState board = CreateBoard(allowsCrosses: false);

            Assert.That(board.Paint(1, Blue), Is.EqualTo(PaintResult.Wrong));
            Assert.That(board.HasCross(1, Blue), Is.False);
            Assert.That(board.ToggleCross(1, Blue), Is.False);
        }

        [Test]
        public void PaintingRemovesTheCrossesOfTheCell()
        {
            BoardState board = CreateBoard();
            board.ToggleCross(1, Red);
            board.ToggleCross(1, Blue);

            Assert.That(board.Paint(1, Red), Is.EqualTo(PaintResult.Painted));

            Assert.That(board.ColorAt(1), Is.EqualTo(Red));
            Assert.That(board.HasCross(1, Red) || board.HasCross(1, Blue), Is.False);
        }

        [Test]
        public void APaintedCellTakesNoMoreMoves()
        {
            BoardState board = CreateBoard();

            Assert.That(board.Paint(0, Blue), Is.EqualTo(PaintResult.Ignored));
            Assert.That(board.ToggleCross(0, Blue), Is.False);
        }

        [Test]
        public void ASleepingNumberShowsUpOnlyWhenItsCellIsPainted()
        {
            BoardState board = CreateBoard();
            Assert.That(board.VisibleClueAt(2), Is.Null);

            board.Paint(2, Red);
            Assert.That(board.VisibleClueAt(2), Is.Null, "A mistake must not give the number away.");

            Assert.That(board.Paint(2, Blue), Is.EqualTo(PaintResult.PaintedWithNumber));
            Assert.That(board.VisibleClueAt(2)?.Number, Is.EqualTo(0));
        }

        [Test]
        public void TheBoardIsSolvedWhenTheLastCellIsPainted()
        {
            BoardState board = CreateBoard();
            Assert.That(board.PaintableCount, Is.EqualTo(2));

            board.Paint(1, Red);
            Assert.That(board.IsSolved, Is.False);

            board.Paint(2, Blue);
            Assert.That(board.IsSolved);
        }

        [Test]
        public void ASecondTapTakesTheCrossBack()
        {
            BoardState board = CreateBoard();

            board.ToggleCross(1, Blue);
            board.ToggleCross(1, Blue);

            Assert.That(board.HasCross(1, Blue), Is.False);
        }
    }
}
