namespace App.Gameplay.Board
{
    /// <summary>
    /// Where a tile is drawn. The value is added to the sorting orders inside the tile, 0 to 7. Between the layers lie the
    /// parts of a highlight: the veil at 10, the frame at 21, the outlines of the cells at 22 and 23, the check marks at 44.
    /// </summary>
    public enum TileLayer
    {
        Board = 0,

        /// <summary>Over the veil: the cells a hint or the tutorial talks about.</summary>
        Lit = 12,

        /// <summary>Over the frame and its neighbours: outlined cells.</summary>
        Subject = 24,

        /// <summary>An animated tile, otherwise its neighbours cut its ring off.</summary>
        Raised = 34,
    }
}
