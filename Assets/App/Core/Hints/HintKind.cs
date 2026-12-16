namespace App.Core.Hints
{
    /// <summary>Why the hinted cells have their colour, from the easiest explanation to none.</summary>
    public enum HintKind
    {
        /// <summary>A number needs exactly as many cells as it has free.</summary>
        Paint,

        /// <summary>The same, but some of its free cells are ruled out by other numbers first.</summary>
        Derived,

        /// <summary>Every colour but one is ruled out in the cell.</summary>
        Elimination,

        /// <summary>Two numbers of one colour: what the bigger one needs beyond the smaller one.</summary>
        Pair,

        /// <summary>The solver found the move, there is no short explanation.</summary>
        Solver,
    }
}
