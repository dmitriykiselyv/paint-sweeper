using System.Collections.Generic;
using App.Core.Solving;

namespace App.Core.Levels
{
    /// <summary>
    /// Checks that the numbers of a level agree with its picture and that it can be solved without guessing.
    /// A level edited by hand goes wrong here first.
    /// </summary>
    public static class LevelValidator
    {
        public static List<string> Validate(LevelDefinition level)
        {
            var problems = new List<string>();
            int startClues = 0;
            for (int cell = 0; cell < level.CellCount; cell++)
            {
                CheckCell(level, cell, problems);
                if (level.ClueAt(cell) is { IsLatent: false })
                    startClues++;
            }

            if (startClues == 0)
                problems.Add("no number is visible at the start");

            // The solver takes the numbers at their word, so on a level with wrong ones its answer means nothing.
            if (problems.Count == 0 && !LogicSolver.CanSolve(level))
                problems.Add("cannot be solved by logic");

            return problems;
        }

        private static void CheckCell(LevelDefinition level, int cell, List<string> problems)
        {
            string at = $"({cell % level.Width},{cell / level.Width})";
            int color = level.SolutionAt(cell);
            Clue? clue = level.ClueAt(cell);

            if (!level.IsInside(cell))
            {
                if (color != LevelDefinition.NoColor)
                    problems.Add($"{at} is outside the shape but has colour {color}");
                if (clue.HasValue)
                    problems.Add($"{at} is outside the shape but has a number");
                return;
            }

            if (color < 0 || color >= level.ColorCount)
                problems.Add($"{at} has colour {color}, the level has {level.ColorCount}");

            if (!clue.HasValue)
                return;

            if (clue.Value.Color != color)
                problems.Add($"{at} number has colour {clue.Value.Color}, the solution says {color}");

            int same = 0;
            foreach (int neighbour in level.NeighboursOf(cell))
            {
                if (level.SolutionAt(neighbour) == clue.Value.Color)
                    same++;
            }

            if (same != clue.Value.Number)
                problems.Add($"{at} says {clue.Value.Number}, the solution has {same}");
        }
    }
}
