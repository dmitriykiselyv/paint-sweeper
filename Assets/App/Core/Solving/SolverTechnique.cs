namespace App.Core.Solving
{
    public enum SolverTechnique
    {
        /// <summary>One number: its colour is complete, or it needs every cell that is left.</summary>
        SingleClue,

        /// <summary>Two numbers of one colour where the cells of one lie within the cells of the other.</summary>
        CluePair,
    }
}
