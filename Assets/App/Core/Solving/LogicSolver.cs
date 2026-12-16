using System.Collections.Generic;
using App.Core.Board;
using App.Core.Levels;

namespace App.Core.Solving
{
    /// <summary>
    /// Proves cell colours by logic, without guessing. Each cell keeps the set of colours it can still have; numbers
    /// narrow the sets until one colour is left.
    /// </summary>
    /// <remarks>
    /// A port of the prototype's solver limited to what its levels are built on: single numbers, pairs of numbers and
    /// sleeping numbers. The order of the passes decides which move is found first, so it is kept exactly and covered
    /// by the goldens. Trial and error ("T3") and the clue shapes no level uses are left out.
    /// </remarks>
    public sealed class LogicSolver
    {
        private readonly struct OpenClue
        {
            public readonly int Color;
            public readonly int Missing;
            public readonly List<int> Candidates;

            public OpenClue(int color, int missing, List<int> candidates)
            {
                Color = color;
                Missing = missing;
                Candidates = candidates;
            }
        }

        private readonly LevelDefinition _level;
        private readonly int[] _options; // a bit per colour the cell can still have
        private readonly bool[] _isProved;
        private readonly bool[] _isClueActive;
        private readonly List<int> _clueCells = new List<int>();
        private readonly List<SolverStep> _steps = new List<SolverStep>();
        private readonly List<int> _candidates = new List<int>(8);
        private readonly bool _wakesClues;
        private readonly bool _stopsAtFirstStep;
        private bool _hasContradiction;

        private LogicSolver(BoardState board, bool wakesClues, bool stopsAtFirstStep)
        {
            _level = board.Level;
            _wakesClues = wakesClues;
            _stopsAtFirstStep = stopsAtFirstStep;
            _options = new int[_level.CellCount];
            _isProved = new bool[_level.CellCount];
            _isClueActive = new bool[_level.CellCount];
            for (int cell = 0; cell < _level.CellCount; cell++)
            {
                _isProved[cell] = !board.IsEmpty(cell);
                _options[cell] = board.IsEmpty(cell) ? (1 << _level.ColorCount) - 1
                    : _level.IsInside(cell) ? 1 << board.ColorAt(cell)
                    : 0;
                if (!_level.ClueAt(cell).HasValue)
                    continue;

                _clueCells.Add(cell);
                _isClueActive[cell] = board.VisibleClueAt(cell).HasValue;
            }
        }

        private bool IsFinished => _hasContradiction || (_stopsAtFirstStep && _steps.Count > 0);

        /// <summary>Solves a level from its start the way a player would: sleeping numbers join in once their cells are proved.</summary>
        /// <returns>The proved cells in order. The level is solvable by logic when every empty cell is among them.</returns>
        public static IReadOnlyList<SolverStep> SolveFromStart(LevelDefinition level)
        {
            var solver = new LogicSolver(new BoardState(level), wakesClues: true, stopsAtFirstStep: false);
            solver.Run();
            return solver._steps;
        }

        public static bool CanSolve(LevelDefinition level)
        {
            var board = new BoardState(level);
            var solver = new LogicSolver(board, wakesClues: true, stopsAtFirstStep: false);
            solver.Run();
            return !solver._hasContradiction && solver._steps.Count == board.PaintableCount;
        }

        /// <summary>
        /// The next move on the board, or null when logic gives none. Uses only the numbers the player sees: cells
        /// proved along the way are not painted yet, so they wake nothing.
        /// </summary>
        public static SolverStep? FindMove(BoardState board)
        {
            var solver = new LogicSolver(board, wakesClues: false, stopsAtFirstStep: true);
            solver.Run();
            return solver._steps.Count > 0 ? solver._steps[0] : (SolverStep?)null;
        }

        private void Run()
        {
            // The cheaper technique is always tried again before the next one gets a turn.
            while (!IsFinished && (ApplySingleClues() || (!IsFinished && (WakeClues() || ApplyCluePairs()))))
            {
            }
        }

        private bool ApplySingleClues()
        {
            bool hasChanged = false;
            foreach (int clueCell in _clueCells)
            {
                if (IsFinished)
                    break;
                if (_isClueActive[clueCell] && ApplySingleClue(clueCell))
                    hasChanged = true;
            }

            return hasChanged;
        }

        private bool ApplySingleClue(int clueCell)
        {
            int color = _level.ClueAt(clueCell).Value.Color;
            int missing = CollectCandidates(clueCell, _candidates);
            if (missing < 0 || missing > _candidates.Count)
            {
                _hasContradiction = true;
                return false;
            }

            if (_candidates.Count == 0 || (missing != 0 && missing != _candidates.Count))
                return false;

            foreach (int cell in _candidates)
                Narrow(cell, color, isThisColor: missing != 0, SolverTechnique.SingleClue);
            return true;
        }

        private bool WakeClues()
        {
            if (!_wakesClues)
                return false;

            bool hasChanged = false;
            foreach (int clueCell in _clueCells)
            {
                if (_isClueActive[clueCell] || !_isProved[clueCell])
                    continue;

                if (_options[clueCell] != 1 << _level.ClueAt(clueCell).Value.Color)
                {
                    _hasContradiction = true;
                    return hasChanged;
                }

                _isClueActive[clueCell] = true;
                hasChanged = true;
            }

            return hasChanged;
        }

        // One conclusion per pass: after it the single numbers may have something to say again.
        private bool ApplyCluePairs()
        {
            List<OpenClue> clues = CollectOpenClues();
            foreach (OpenClue inner in clues)
            {
                foreach (OpenClue outer in clues)
                {
                    if (inner.Color != outer.Color || inner.Candidates.Count >= outer.Candidates.Count ||
                        !inner.Candidates.TrueForAll(outer.Candidates.Contains))
                        continue;

                    int rest = outer.Candidates.Count - inner.Candidates.Count;
                    int missing = outer.Missing - inner.Missing;
                    if (missing < 0 || missing > rest)
                    {
                        _hasContradiction = true;
                        return false;
                    }

                    if (missing != 0 && missing != rest)
                        continue;

                    foreach (int cell in outer.Candidates)
                    {
                        if (!inner.Candidates.Contains(cell))
                            Narrow(cell, inner.Color, isThisColor: missing != 0, SolverTechnique.CluePair);
                    }

                    return true;
                }
            }

            return false;
        }

        private List<OpenClue> CollectOpenClues()
        {
            var clues = new List<OpenClue>();
            foreach (int clueCell in _clueCells)
            {
                if (!_isClueActive[clueCell])
                    continue;

                var candidates = new List<int>(8);
                int missing = CollectCandidates(clueCell, candidates);
                if (candidates.Count > 0)
                    clues.Add(new OpenClue(_level.ClueAt(clueCell).Value.Color, missing, candidates));
            }

            return clues;
        }

        /// <summary>Fills the cells that may still turn out to be of the number's colour; returns how many of them have to.</summary>
        private int CollectCandidates(int clueCell, List<int> candidates)
        {
            candidates.Clear();
            Clue clue = _level.ClueAt(clueCell).Value;
            int missing = clue.Number;
            foreach (int neighbour in _level.NeighboursOf(clueCell))
            {
                if (_options[neighbour] == 1 << clue.Color)
                    missing--;
                else if ((_options[neighbour] & (1 << clue.Color)) != 0)
                    candidates.Add(neighbour);
            }

            return missing;
        }

        private void Narrow(int cell, int color, bool isThisColor, SolverTechnique technique)
        {
            _options[cell] = isThisColor ? 1 << color : _options[cell] & ~(1 << color);
            int options = _options[cell];
            bool isSingle = (options & (options - 1)) == 0;
            if (!isSingle || _isProved[cell])
                return;

            _isProved[cell] = true;
            int proved = 0;
            while (options >> proved != 1)
                proved++;
            _steps.Add(new SolverStep(cell, proved, technique));
        }
    }
}
