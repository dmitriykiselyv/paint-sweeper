using System;
using UnityEngine;

namespace App.Gameplay.Board
{
    /// <summary>Raw fingers on the field. Positions are in UI canvas units from its bottom left corner.</summary>
    public interface IBoardInputView
    {
        event Action<int, Vector2> PointerPressed;
        event Action<int, Vector2> PointerMoved;
        event Action<int, Vector2> PointerReleased;

        /// <summary>The system took the finger away: a notification shade, a call, a gesture from the edge.</summary>
        event Action<int> PointerCanceled;

        event Action<Vector2, float> Scrolled;
    }
}
