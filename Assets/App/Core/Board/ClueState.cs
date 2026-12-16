namespace App.Core.Board
{
    public enum ClueState
    {
        /// <summary>Still says something the player has not used.</summary>
        Active,

        /// <summary>Everything it says is on the board: its colour is complete, the other empty cells are crossed out.</summary>
        Used,

        /// <summary>No empty cells around it.</summary>
        Gone,
    }
}
