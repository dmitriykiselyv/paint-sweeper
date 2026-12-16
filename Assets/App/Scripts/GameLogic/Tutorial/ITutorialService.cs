using App.Core.Solving;
using App.Core.Tutorial;

namespace App.Gameplay.Tutorial
{
    /// <summary>
    /// Leads the player through the first levels one step at a time. While a step is on, only its own move is possible.
    /// </summary>
    public interface ITutorialService
    {
        /// <summary>Null on usual levels and for a moment before the first step.</summary>
        TutorialStep Step { get; }

        /// <summary>The player has made a move in the unguided part of the level.</summary>
        bool HasMovedFreely { get; }

        /// <summary>The next move, offered to a player who is stuck in the unguided part. Null when there is no need.</summary>
        SolverStep? Ghost { get; }

        /// <summary>Asked before every move. A refusal is announced with <c>TutorialRefusedSignal</c>.</summary>
        bool Allows(TutorialMove move, int cell);

        /// <summary>The same for a tap on the palette.</summary>
        bool AllowsColor(int color);

        /// <summary>The button on a card that is only to be read.</summary>
        void GoOn();
    }
}
