using System;
using System.Collections.Generic;
using App.Core.Board;

namespace App.Core.Tutorial
{
    /// <summary>One card of the tutorial: what it says, what it lights up and what it lets the player do.</summary>
    public sealed class TutorialStep
    {
        public const int None = -1;

        public TutorialStepKind Kind { get; internal set; }

        /// <summary>Rich text for the card. A number inside &lt;b&gt; is the number of <see cref="Subject"/>.</summary>
        public string Text { get; internal set; } = string.Empty;

        /// <summary>Free only: stays on the card to the end of the level.</summary>
        public string Reminder { get; internal set; } = string.Empty;

        /// <summary>The move of an action or a goal.</summary>
        public TutorialMove Move { get; internal set; }

        /// <summary>The colour an action or a goal needs.</summary>
        public int Color { get; internal set; } = None;

        /// <summary>Chosen for the player when the step ends. With <see cref="WaitsForPalette"/> the player chooses it.</summary>
        public int ColorAfter { get; internal set; } = None;

        public bool WaitsForPalette { get; internal set; }

        /// <summary>The cell of an action.</summary>
        public int Cell { get; internal set; } = None;

        /// <summary>The number the step talks about.</summary>
        public int Subject { get; internal set; } = None;

        public IReadOnlyList<int> Highlight { get; internal set; } = Array.Empty<int>();

        /// <summary>Goal: the cells to deal with. Empty when the goal is a state of a number.</summary>
        public IReadOnlyList<int> GoalCells { get; internal set; } = Array.Empty<int>();

        /// <summary>Goal: the number that has to come into <see cref="GoalState"/>.</summary>
        public int GoalClue { get; internal set; } = None;

        public ClueState GoalState { get; internal set; }

        public TutorialAnswer Judge(TutorialMove move, int cell, int selectedColor, BoardState board)
        {
            if (Kind == TutorialStepKind.Free)
                return TutorialAnswer.Allowed;

            if (Kind == TutorialStepKind.Info || move != Move || !FindOpenCells(board).Contains(cell))
                return TutorialAnswer.Refused;

            return Color == None || Color == selectedColor ? TutorialAnswer.Allowed : TutorialAnswer.WrongColor;
        }

        /// <summary>The palette listens only to the colour the step needs: a stray tap would make the next move wrong.</summary>
        public bool AllowsColor(int color)
        {
            if (Kind == TutorialStepKind.Free)
                return true;

            return WaitsForPalette ? color == ColorAfter : Kind != TutorialStepKind.Info && color == Color;
        }

        /// <summary>The cell the hand points at.</summary>
        public int FindNextCell(BoardState board)
        {
            List<int> open = FindOpenCells(board);
            return open.Count > 0 ? open[0] : None;
        }

        public bool IsGoalReached(BoardState board) => GoalClue == None
            ? FindOpenCells(board).Count == 0
            : board.VisibleClueAt(GoalClue).HasValue && board.GetClueState(GoalClue) == GoalState;

        /// <summary>The cells that still wait for the move of this step.</summary>
        private List<int> FindOpenCells(BoardState board)
        {
            var open = new List<int>();
            if (Kind == TutorialStepKind.Action)
            {
                open.Add(Cell);
                return open;
            }

            if (Kind != TutorialStepKind.Goal)
                return open;

            IReadOnlyList<int> candidates = GoalCells.Count > 0 ? GoalCells : board.Level.NeighboursOf(Subject).ToArray();
            foreach (int cell in candidates)
            {
                // A second tap would take the cross away again.
                if (board.IsEmpty(cell) && !(Move == TutorialMove.Cross && board.HasCross(cell, Color)))
                    open.Add(cell);
            }

            return open;
        }
    }
}
