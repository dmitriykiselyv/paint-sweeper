using System;
using System.Collections.Generic;
using App.Core.Board;
using App.Core.Levels;
using App.Core.Solving;

namespace App.Core.Hints
{
    /// <summary>Finds the next move that is easiest to explain.</summary>
    /// <remarks>
    /// <para>
    /// A hint always names cells to paint and their colour; it never asks for a cross. To explain a move it puts
    /// crosses "in mind": colours the numbers rule out, each with the numbers it comes from. Explanations are tried
    /// from the easiest (see <see cref="HintKind"/>), and only when none works another round of crosses in mind is added.
    /// </para>
    /// <para>
    /// Every conclusion is checked against the solution. The player's own crosses may be wrong, and a hint built on
    /// one would cost a heart. When such crosses block every explanation, the solver, which ignores them, gives the move.
    /// </para>
    /// </remarks>
    public sealed class HintProcessor
    {
        private const int MaxRounds = 8;

        private readonly BoardState _board;
        private readonly LevelDefinition _level;
        private readonly List<int> _clueCells = new List<int>();

        // By cell and colour: the numbers that rule the colour out, null when nothing does.
        private readonly int[][] _crossesInMind;

        // For each of _clueCells: the empty cells around it that may still be of its colour. Collected on demand,
        // because most hints are found within the first few numbers, and dropped every round.
        private readonly List<int>[] _openCells;

        private HintProcessor(BoardState board)
        {
            _board = board;
            _level = board.Level;
            for (int cell = 0; cell < _level.CellCount; cell++)
            {
                if (board.VisibleClueAt(cell).HasValue)
                    _clueCells.Add(cell);
            }

            _crossesInMind = new int[_level.CellCount * _level.ColorCount][];
            _openCells = new List<int>[_clueCells.Count];
        }

        /// <returns>Null when the board is solved, or cannot be continued by logic.</returns>
        public static Hint FindHint(BoardState board) => new HintProcessor(board).Find();

        private Hint Find()
        {
            for (int round = 0; round < MaxRounds; round++)
            {
                Array.Clear(_openCells, 0, _openCells.Length);
                var excesses = new List<(List<int> Cells, int Color, int[] Reasons)>();
                Hint hint = FindBySingleClue() ?? FindByElimination() ?? FindByPair(excesses);
                if (hint != null)
                    return hint;
                if (!AddCrossesInMind(excesses))
                    break;
            }

            return LogicSolver.FindMove(_board) is { } move
                ? new Hint(HintKind.Solver, move.Cell, move.Color, new[] { move.Cell })
                : null;
        }

        private Hint FindBySingleClue()
        {
            for (int i = 0; i < _clueCells.Count; i++)
            {
                int clueCell = _clueCells[i];
                int color = ClueColor(clueCell);
                List<int> open = OpenCellsOf(i);
                if (open.Count == 0 || _board.MissingAround(clueCell) != open.Count || !AreAll(open, color))
                    continue;

                var reasons = new List<int>();
                foreach (int neighbour in _level.NeighboursOf(clueCell))
                {
                    if (_board.IsEmpty(neighbour) && !open.Contains(neighbour))
                        AddReasons(reasons, neighbour, color, clueCell);
                }

                return new Hint(reasons.Count > 0 ? HintKind.Derived : HintKind.Paint, clueCell, color, open, reasons);
            }

            return null;
        }

        private Hint FindByElimination()
        {
            for (int cell = 0; cell < _level.CellCount; cell++)
            {
                if (!_board.IsEmpty(cell))
                    continue;

                int left = LevelDefinition.NoColor;
                var ruledOut = new List<int>();
                for (int color = 0; color < _level.ColorCount; color++)
                {
                    if (IsCrossed(cell, color))
                        ruledOut.Add(color);
                    else
                        left = color;
                }

                if (ruledOut.Count != _level.ColorCount - 1 || left != _level.SolutionAt(cell))
                    continue;

                var reasons = new List<int>();
                foreach (int color in ruledOut)
                    AddReasons(reasons, cell, color);
                return new Hint(HintKind.Elimination, cell, left, new[] { cell }, reasons, ruledOutColors: ruledOut);
            }

            return null;
        }

        /// <param name="excesses">
        /// Filled with what pairs rule out: both numbers need the same amount, so the cells only the bigger one sees
        /// are not of its colour.
        /// </param>
        private Hint FindByPair(List<(List<int> Cells, int Color, int[] Reasons)> excesses)
        {
            // Late in a level almost every number is used up, so leaving those out first is what keeps this fast.
            List<int> open = FindOpenClues();
            foreach (int a in open)
            {
                int smaller = _clueCells[a];
                int color = ClueColor(smaller);
                List<int> shared = OpenCellsOf(a);
                foreach (int b in open)
                {
                    int bigger = _clueCells[b];
                    List<int> all = OpenCellsOf(b);
                    if (shared.Count >= all.Count || color != ClueColor(bigger) || !shared.TrueForAll(all.Contains))
                        continue;

                    List<int> rest = all.FindAll(cell => !shared.Contains(cell));
                    int difference = _board.MissingAround(bigger) - _board.MissingAround(smaller);
                    if (difference == rest.Count && AreAll(rest, color))
                    {
                        var reasons = new List<int>();
                        foreach (int cell in shared)
                            AddReasons(reasons, cell, color, smaller, bigger);
                        foreach (int cell in rest)
                            AddReasons(reasons, cell, color, smaller, bigger);
                        return new Hint(HintKind.Pair, bigger, color, rest, reasons, smaller, shared);
                    }

                    if (difference == 0)
                        excesses.Add((rest, color, new[] { smaller, bigger }));
                }
            }

            return null;
        }

        private bool AddCrossesInMind(List<(List<int> Cells, int Color, int[] Reasons)> excesses)
        {
            bool hasAdded = false;
            for (int i = 0; i < _clueCells.Count; i++)
            {
                if (_board.MissingAround(_clueCells[i]) == 0)
                    hasAdded |= AddCrossesInMind(OpenCellsOf(i), ClueColor(_clueCells[i]), new[] { _clueCells[i] });
            }

            foreach ((List<int> cells, int color, int[] reasons) in excesses)
                hasAdded |= AddCrossesInMind(cells, color, reasons);
            return hasAdded;
        }

        private bool AddCrossesInMind(List<int> cells, int color, int[] reasons)
        {
            bool hasAdded = false;
            foreach (int cell in cells)
            {
                if (_level.SolutionAt(cell) == color || IsCrossed(cell, color))
                    continue;

                _crossesInMind[CrossIndex(cell, color)] = reasons;
                hasAdded = true;
            }

            return hasAdded;
        }

        private List<int> FindOpenClues()
        {
            var open = new List<int>();
            for (int i = 0; i < _clueCells.Count; i++)
            {
                if (OpenCellsOf(i).Count > 0)
                    open.Add(i);
            }

            return open;
        }

        private List<int> OpenCellsOf(int clueIndex)
        {
            if (_openCells[clueIndex] != null)
                return _openCells[clueIndex];

            int color = ClueColor(_clueCells[clueIndex]);
            var open = new List<int>(8);
            foreach (int neighbour in _level.NeighboursOf(_clueCells[clueIndex]))
            {
                if (_board.IsEmpty(neighbour) && !IsCrossed(neighbour, color))
                    open.Add(neighbour);
            }

            return _openCells[clueIndex] = open;
        }

        // Crosses of the player explain themselves, so only crosses in mind have reasons.
        private void AddReasons(List<int> reasons, int cell, int color, int except = Hint.NoCell, int alsoExcept = Hint.NoCell)
        {
            int[] found = _crossesInMind[CrossIndex(cell, color)];
            if (found == null)
                return;

            foreach (int reason in found)
            {
                if (reason != except && reason != alsoExcept && !reasons.Contains(reason))
                    reasons.Add(reason);
            }
        }

        private bool IsCrossed(int cell, int color) =>
            _board.HasCross(cell, color) || _crossesInMind[CrossIndex(cell, color)] != null;

        private int CrossIndex(int cell, int color) => cell * _level.ColorCount + color;

        private bool AreAll(List<int> cells, int color) => cells.TrueForAll(cell => _level.SolutionAt(cell) == color);

        private int ClueColor(int cell) => _level.ClueAt(cell).Value.Color;
    }
}
