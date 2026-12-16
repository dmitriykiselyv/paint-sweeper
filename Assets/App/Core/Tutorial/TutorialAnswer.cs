namespace App.Core.Tutorial
{
    /// <summary>What a step says to a move the player is about to make.</summary>
    public enum TutorialAnswer
    {
        Allowed,
        Refused,

        /// <summary>The right move in the right cell, but another colour has to be chosen first.</summary>
        WrongColor,
    }
}
