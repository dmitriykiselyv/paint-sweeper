using System;
using System.Collections.Generic;
using App.Core.Levels;

namespace App.Core.Board
{
    /// <summary>The board in the middle of a game: which cells are painted and which colours are crossed out.</summary>
    public sealed class BoardState
    {
        private readonly int[] _colors;
        private readonly int[] _crosses; // a bit per colour

        public BoardState(LevelDefinition level)
        {
            Level = level;
            _colors = new int[level.CellCount];
            _crosses = new int[level.CellCount];
            for (int cell = 0; cell < level.CellCount; cell++)
            {
                _colors[cell] = level.ClueAt(cell) is { IsLatent: false } clue ? clue.Color : LevelDefinition.NoColor;
                if (IsEmpty(cell))
                    PaintableCount++;
            }

            EmptyCount = PaintableCount;
        }

        /// <summary>
        /// Puts the saved moves back. Cells that do not fit the level are skipped: it could have been edited since.
        /// </summary>
        public BoardState(LevelDefinition level, BoardSnapshot snapshot) : this(level)
        {
            foreach (int cell in snapshot.PaintedCells)
            {
                if (IsOnBoard(cell))
                    Paint(cell, level.SolutionAt(cell));
            }

            int crossedCount = Math.Min(snapshot.CrossedCells.Length, snapshot.CrossColors.Length);
            for (int i = 0; i < crossedCount; i++)
            {
                int cell = snapshot.CrossedCells[i];
                if (IsOnBoard(cell) && IsEmpty(cell))
                    _crosses[cell] = snapshot.CrossColors[i];
            }
        }

        public LevelDefinition Level { get; }

        /// <summary>Cells the player has to paint over the whole level.</summary>
        public int PaintableCount { get; }

        public int EmptyCount { get; private set; }
        public bool IsSolved => EmptyCount == 0;

        /// <summary>The player has painted or crossed something. A cross of a mistake counts too.</summary>
        public bool HasMoves => EmptyCount < PaintableCount || Array.Exists(_crosses, static crosses => crosses != 0);

        public int ColorAt(int cell) => _colors[cell];
        public bool IsEmpty(int cell) => Level.IsInside(cell) && _colors[cell] == LevelDefinition.NoColor;
        public bool HasCross(int cell, int color) => (_crosses[cell] & (1 << color)) != 0;

        /// <summary>The number the player sees in the cell. A sleeping one is null until its cell is painted.</summary>
        public Clue? VisibleClueAt(int cell)
        {
            Clue? clue = Level.ClueAt(cell);
            return clue is { IsLatent: true } && IsEmpty(cell) ? null : clue;
        }

        public PaintResult Paint(int cell, int color)
        {
            if (!IsEmpty(cell))
                return PaintResult.Ignored;

            if (Level.SolutionAt(cell) != color)
            {
                if (Level.AllowsCrosses)
                    _crosses[cell] |= 1 << color;
                return PaintResult.Wrong;
            }

            _colors[cell] = color;
            _crosses[cell] = 0;
            EmptyCount--;
            return Level.ClueAt(cell).HasValue ? PaintResult.PaintedWithNumber : PaintResult.Painted;
        }

        /// <returns>False when nothing changed: the cell is not empty, or the level has not introduced crosses.</returns>
        public bool ToggleCross(int cell, int color)
        {
            if (!Level.AllowsCrosses || !IsEmpty(cell))
                return false;

            _crosses[cell] ^= 1 << color;
            return true;
        }

        /// <summary>How many more cells of its colour the number still waits for.</summary>
        public int MissingAround(int cell)
        {
            Clue clue = Level.ClueAt(cell).Value;
            int missing = clue.Number - CountAround(cell, clue.Color);
            return missing > 0 ? missing : 0;
        }

        public ClueState GetClueState(int cell)
        {
            Clue clue = Level.ClueAt(cell).Value;
            int open = 0;
            int crossed = 0;
            foreach (int neighbour in Level.NeighboursOf(cell))
            {
                if (!IsEmpty(neighbour))
                    continue;

                open++;
                if (HasCross(neighbour, clue.Color))
                    crossed++;
            }

            if (open == 0)
                return ClueState.Gone;

            // Where crosses are not introduced yet a complete number fades at once: there is no way to use it up.
            bool isUsed = MissingAround(cell) == 0 && (crossed == open || !Level.AllowsCrosses);
            return isUsed ? ClueState.Used : ClueState.Active;
        }

        /// <summary>
        /// Visible numbers around the cell that forbid the colour: their own colour is already complete, or without
        /// this cell it no longer fits. They blink after a mistake to show what the move has broken.
        /// </summary>
        public List<int> FindBrokenClues(int cell, int color)
        {
            var broken = new List<int>();
            foreach (int neighbour in Level.NeighboursOf(cell))
            {
                if (!(VisibleClueAt(neighbour) is { } clue))
                    continue;

                int same = CountAround(neighbour, clue.Color);
                bool isBroken = color == clue.Color
                    ? same >= clue.Number
                    : CountAround(neighbour, LevelDefinition.NoColor) - 1 < clue.Number - same;
                if (isBroken)
                    broken.Add(neighbour);
            }

            return broken;
        }

        public BoardSnapshot CreateSnapshot()
        {
            var painted = new List<int>();
            var crossed = new List<int>();
            var crossColors = new List<int>();
            for (int cell = 0; cell < Level.CellCount; cell++)
            {
                if (!Level.IsInside(cell))
                    continue;

                bool isGiven = Level.ClueAt(cell) is { IsLatent: false };
                if (!IsEmpty(cell) && !isGiven)
                    painted.Add(cell);

                if (_crosses[cell] == 0)
                    continue;

                crossed.Add(cell);
                crossColors.Add(_crosses[cell]);
            }

            return new BoardSnapshot
            {
                PaintedCells = painted.ToArray(),
                CrossedCells = crossed.ToArray(),
                CrossColors = crossColors.ToArray(),
            };
        }

        private bool IsOnBoard(int cell) => cell >= 0 && cell < Level.CellCount;

        private int CountAround(int cell, int color)
        {
            int count = 0;
            foreach (int neighbour in Level.NeighboursOf(cell))
            {
                if (_colors[neighbour] == color)
                    count++;
            }

            return count;
        }
    }
}
