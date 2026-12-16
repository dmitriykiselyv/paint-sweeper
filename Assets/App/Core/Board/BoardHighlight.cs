using System;
using System.Collections.Generic;
using System.Linq;

namespace App.Core.Board
{
    /// <summary>The cells a hint or a tutorial step talks about, by the way they are marked.</summary>
    public sealed class BoardHighlight
    {
        /// <summary>Numbers the move follows from.</summary>
        public IReadOnlyList<int> Numbers { get; set; } = Array.Empty<int>();

        /// <summary>The colour pulses in them.</summary>
        public IReadOnlyList<int> ToPaint { get; set; } = Array.Empty<int>();

        /// <summary>Seen by both numbers of a pair.</summary>
        public IReadOnlyList<int> Shared { get; set; } = Array.Empty<int>();

        /// <summary>Painted cells the numbers have already counted: they show where "has 1, needs 2 more" comes from.</summary>
        public IReadOnlyList<int> Counted { get; set; } = Array.Empty<int>();

        /// <summary>Where the next move goes.</summary>
        public IReadOnlyList<int> Targets { get; set; } = Array.Empty<int>();

        /// <summary>Only not covered by the veil.</summary>
        public IReadOnlyList<int> Lit { get; set; } = Array.Empty<int>();

        public IEnumerable<int> Cells => Numbers.Concat(ToPaint).Concat(Shared).Concat(Counted).Concat(Targets).Concat(Lit);

        /// <summary>Painted cells of the colour around the numbers.</summary>
        public static List<int> FindCounted(BoardState board, IEnumerable<int> numbers, int color)
        {
            var counted = new List<int>();
            foreach (int number in numbers)
            {
                foreach (int neighbour in board.Level.NeighboursOf(number))
                {
                    if (board.ColorAt(neighbour) == color && !counted.Contains(neighbour))
                        counted.Add(neighbour);
                }
            }

            return counted;
        }
    }
}
