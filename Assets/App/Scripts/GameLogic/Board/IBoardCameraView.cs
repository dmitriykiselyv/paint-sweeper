using UnityEngine;

namespace App.Gameplay.Board
{
    public interface IBoardCameraView
    {
        /// <summary>Size of the field in UI canvas units.</summary>
        Vector2 FieldSize { get; }

        void Show(Vector2 offset, float scale);
        void FlyTo(Vector2 offset, float scale, float duration);
    }
}
