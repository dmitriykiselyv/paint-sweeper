using System.Collections.Generic;
using System.Linq;
using App.Core.Board;

namespace App.Core.Hints
{
    /// <summary>What a hint points at on the board as it is now: a cell that has been painted is no longer pointed at.</summary>
    public sealed class HintHighlight
    {
        private HintHighlight(List<int> numbers, List<int> toPaint, List<int> shared, List<int> counted)
        {
            Numbers = numbers;
            ToPaint = toPaint;
            Shared = shared;
            Counted = counted;
        }

        /// <summary>The numbers the move follows from.</summary>
        public IReadOnlyList<int> Numbers { get; }

        public IReadOnlyList<int> ToPaint { get; }

        /// <summary>Pair only: the cells both numbers see.</summary>
        public IReadOnlyList<int> Shared { get; }

        /// <summary>Painted cells the numbers have already counted: they show where "has 1, needs 2 more" comes from.</summary>
        public IReadOnlyList<int> Counted { get; }

        public IEnumerable<int> Cells => Numbers.Concat(ToPaint).Concat(Shared).Concat(Counted);

        public static HintHighlight Create(Hint hint, BoardState board)
        {
            var explained = new List<int>();
            if (hint.HasSubjectNumber)
                explained.Add(hint.Subject);
            if (hint.Other != Hint.NoCell)
                explained.Add(hint.Other);

            var counted = new List<int>();
            foreach (int number in explained)
            {
                foreach (int neighbour in board.Level.NeighboursOf(number))
                {
                    if (board.ColorAt(neighbour) == hint.Color && !counted.Contains(neighbour))
                        counted.Add(neighbour);
                }
            }

            return new HintHighlight(
                explained.Union(hint.Reasons).ToList(),
                hint.Cells.Where(board.IsEmpty).ToList(),
                hint.Shared.ToList(),
                counted);
        }
    }
}
