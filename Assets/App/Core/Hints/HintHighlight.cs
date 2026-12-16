using System.Collections.Generic;
using System.Linq;
using App.Core.Board;

namespace App.Core.Hints
{
    /// <summary>What a hint points at on the board as it is now: a cell that has been painted is no longer pointed at.</summary>
    public static class HintHighlight
    {
        public static BoardHighlight Create(Hint hint, BoardState board)
        {
            var explained = new List<int>();
            if (hint.HasSubjectNumber)
                explained.Add(hint.Subject);
            if (hint.Other != Hint.NoCell)
                explained.Add(hint.Other);

            return new BoardHighlight
            {
                Numbers = explained.Union(hint.Reasons).ToList(),
                ToPaint = hint.Cells.Where(board.IsEmpty).ToList(),
                Shared = hint.Shared,
                Counted = BoardHighlight.FindCounted(board, explained, hint.Color),
            };
        }
    }
}
