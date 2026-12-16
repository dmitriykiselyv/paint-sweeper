using App.Core.Board;
using App.Gateways.User;

namespace App.Gameplay.Level
{
    /// <summary>The level being played: its board, hearts and the chosen colour.</summary>
    public interface ILevelSessionService
    {
        /// <summary>Position in the catalog, from 0. The player sees <see cref="LevelNumber"/>.</summary>
        int LevelIndex { get; }

        int LevelNumber { get; }
        LevelEntry Entry { get; }
        BoardState Board { get; }
        int Hearts { get; }
        int SelectedColor { get; }

        /// <summary>False before the first level, after a win and after the last heart: the board takes no moves.</summary>
        bool IsPlaying { get; }

        /// <param name="snapshot">Where the player left this level. Null starts it from the beginning.</param>
        void StartLevel(int index, LevelSnapshot snapshot = null);

        LevelSnapshot CreateSnapshot();
        void SelectColor(int color);
        void Paint(int cell);
        void ToggleCross(int cell);

        /// <summary>Goes on with a lost level. Does nothing with a level that is not lost.</summary>
        void Revive(bool isFree);
    }
}
