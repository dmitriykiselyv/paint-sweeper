namespace App.Core.Solving
{
    /// <summary>A cell whose colour the solver has proved.</summary>
    public readonly struct SolverStep
    {
        public readonly int Cell;
        public readonly int Color;
        public readonly SolverTechnique Technique;

        public SolverStep(int cell, int color, SolverTechnique technique)
        {
            Cell = cell;
            Color = color;
            Technique = technique;
        }
    }
}
