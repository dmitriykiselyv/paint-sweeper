using App.Core.Board;
using UnityEngine;

namespace App.Gameplay.Board
{
    public interface IBoardCameraController
    {
        bool IsOverview { get; }
        Vector2 Offset { get; }
        float Scale { get; }

        /// <summary>Shows the whole shape and, when asked, flies to the first move shortly after.</summary>
        void ShowLevel(BoardState board, bool flyToStart);

        void ShowWhole();
        void FlyToCell(int cell);

        /// <summary>The Zoom button: out to the whole shape and back to where the player was.</summary>
        void ToggleOverview();

        /// <summary>
        /// A finger has touched the board: a flight in progress jumps to its end, so the finger hits what it sees. The
        /// flight to the first move still happens, only moving the board by hand calls it off.
        /// </summary>
        void EndFlight();

        void Pan(Vector2 offset);
        void Pinch(Vector2 boardPoint, Vector2 fieldPoint, float scale);
        void Zoom(Vector2 fieldPoint, float factor);

        /// <summary>The fingers are off after a pinch: the board glides back within its bounds.</summary>
        void Settle();

        Vector2 ToBoard(Vector2 fieldPoint);
        int? CellAt(Vector2 fieldPoint);
    }
}
