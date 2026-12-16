using System;
using System.Collections.Generic;
using App.Core.Board;
using App.Core.Solving;

namespace App.Core.Hints
{
    /// <summary>
    /// Picks where the camera flies at the start of a level: the place with the most obvious moves. An obvious move is
    /// a visible number that needs exactly as many cells as it has empty ones around.
    /// </summary>
    public static class StartSpotProcessor
    {
        private const int GroupRadius = 3;

        private readonly struct Opening
        {
            public readonly int X;
            public readonly int Y;
            public readonly int CellCount;

            public Opening(int x, int y, int cellCount)
            {
                X = x;
                Y = y;
                CellCount = cellCount;
            }

            public bool IsNear(Opening other) => Math.Max(Math.Abs(X - other.X), Math.Abs(Y - other.Y)) <= GroupRadius;
        }

        /// <returns>
        /// Board coordinates, between cells when it is the middle of a group. Null only for a board without moves.
        /// </returns>
        public static (float X, float Y)? FindStartSpot(BoardState board)
        {
            (float X, float Y)? group = FindDensestGroup(board);
            if (group.HasValue)
                return group;

            return LogicSolver.FindMove(board) is { } move
                ? (move.Cell % board.Level.Width, move.Cell / board.Level.Width)
                : ((float, float)?)null;
        }

        /// <returns>Null when no number gives an obvious move. Eleven levels of the prototype start that way.</returns>
        internal static (float X, float Y)? FindDensestGroup(BoardState board)
        {
            List<Opening> openings = FindOpenings(board);
            if (openings.Count == 0)
                return null;

            Opening best = default;
            int bestScore = -1;
            foreach (Opening candidate in openings)
            {
                int score = 0;
                foreach (Opening other in openings)
                {
                    if (candidate.IsNear(other))
                        score += other.CellCount;
                }

                if (score <= bestScore)
                    continue;

                bestScore = score;
                best = candidate;
            }

            List<Opening> group = openings.FindAll(other => best.IsNear(other));
            float x = 0f;
            float y = 0f;
            foreach (Opening opening in group)
            {
                x += opening.X;
                y += opening.Y;
            }

            return (x / group.Count, y / group.Count);
        }

        private static List<Opening> FindOpenings(BoardState board)
        {
            var openings = new List<Opening>();
            for (int cell = 0; cell < board.Level.CellCount; cell++)
            {
                if (!board.VisibleClueAt(cell).HasValue)
                    continue;

                int empty = 0;
                foreach (int neighbour in board.Level.NeighboursOf(cell))
                {
                    if (board.IsEmpty(neighbour))
                        empty++;
                }

                if (empty > 0 && board.MissingAround(cell) == empty)
                    openings.Add(new Opening(cell % board.Level.Width, cell / board.Level.Width, empty));
            }

            return openings;
        }
    }
}
