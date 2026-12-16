using System;
using App.Core.Board;
using App.Gateways.User;
using UnityEngine;

namespace App.Gameplay.Board
{
    public interface IBoardCameraController
    {
        /// <summary>The player has dragged or pinched the board.</summary>
        event Action MovedByHand;

        bool IsOverview { get; }
        Vector2 Offset { get; }
        float Scale { get; }

        /// <summary>Where the whole shape is seen now, in screen pixels.</summary>
        Rect BoardOnScreen { get; }

        /// <summary>Shows the whole shape and, when asked, flies to the first move shortly after.</summary>
        void ShowLevel(BoardState board, bool flyToStart);

        /// <summary>Goes back at once to where the player was looking.</summary>
        void ShowView(CameraSnapshot view);

        void ShowWhole(float delay = 0f);

        /// <summary>
        /// Puts the whole board over a card at the bottom of the field. It stays there: a board that moves from step to step
        /// makes the player hit the neighbour of the cell they see.
        /// </summary>
        /// <param name="drop">How low in the free space the board sits, 0 to 1.</param>
        void ShowOverCard(float cardHeight, float drop);

        void FlyToCell(int cell);

        /// <summary>Flies to a part of the board and leaves free space above it.</summary>
        /// <param name="area">In board units.</param>
        /// <param name="spaceAbove">In the units of the field, like <paramref name="margin"/>.</param>
        /// <returns>Where the area will be seen, in the units of the field.</returns>
        Rect FlyToArea(Rect area, float spaceAbove, float margin);

        /// <summary>
        /// The Zoom button: out to the whole shape and back to where the player was, or to the first move if they have not
        /// been anywhere yet.
        /// </summary>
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
