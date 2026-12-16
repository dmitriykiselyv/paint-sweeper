namespace App.Core.Tutorial
{
    public enum TutorialStepKind
    {
        /// <summary>Something to read. Goes on with a button, or with a tap on the palette.</summary>
        Info,

        /// <summary>One move in one cell.</summary>
        Action,

        /// <summary>Several moves the player makes on their own, in any order.</summary>
        Goal,

        /// <summary>The rest of the level without guidance.</summary>
        Free,
    }
}
