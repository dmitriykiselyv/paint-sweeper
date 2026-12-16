using System;
using System.Collections.Generic;

namespace App.Core.Hints
{
    /// <summary>The next move and what it follows from. The text shown to the player is built from it separately.</summary>
    public sealed class Hint
    {
        public const int NoCell = -1;

        public Hint(HintKind kind, int subject, int color, IReadOnlyList<int> cells, IReadOnlyList<int> reasons = null,
            int other = NoCell, IReadOnlyList<int> shared = null, IReadOnlyList<int> ruledOutColors = null)
        {
            Kind = kind;
            Subject = subject;
            Color = color;
            Cells = cells;
            Reasons = reasons ?? Array.Empty<int>();
            Other = other;
            Shared = shared ?? Array.Empty<int>();
            RuledOutColors = ruledOutColors ?? Array.Empty<int>();
        }

        public HintKind Kind { get; }

        /// <summary>The number the move follows from. For Elimination and Solver there is none, so it is the cell itself.</summary>
        public int Subject { get; }

        public bool HasSubjectNumber => Kind != HintKind.Elimination && Kind != HintKind.Solver;

        /// <summary>The colour to paint with.</summary>
        public int Color { get; }

        /// <summary>The cells to paint.</summary>
        public IReadOnlyList<int> Cells { get; }

        /// <summary>Numbers that rule colours out on the way to the move.</summary>
        public IReadOnlyList<int> Reasons { get; }

        /// <summary>Pair only: the smaller number.</summary>
        public int Other { get; }

        /// <summary>Pair only: the cells both numbers see.</summary>
        public IReadOnlyList<int> Shared { get; }

        /// <summary>Elimination only.</summary>
        public IReadOnlyList<int> RuledOutColors { get; }
    }
}
