using App.Core.Tutorial;

namespace App.Gameplay.Tutorial.Signals
{
    /// <summary>The player tried what the step does not want.</summary>
    public struct TutorialRefusedSignal
    {
        public TutorialMove Move;

        /// <summary><see cref="TutorialStep.None"/> for a tap on the palette.</summary>
        public int Cell;

        /// <summary>The colour of the palette it is about: the one to choose, or the one tapped in vain.</summary>
        public int Color;
    }
}
