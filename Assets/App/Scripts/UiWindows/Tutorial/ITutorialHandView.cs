using App.Core.Tutorial;
using UnityEngine;

namespace App.UI.Tutorial
{
    /// <summary>The hand that shows what to do and where.</summary>
    public interface ITutorialHandView
    {
        /// <param name="boardPoint">In board units. The hand follows it while the board moves.</param>
        void PointAtBoard(Vector2 boardPoint, TutorialMove move, float delay = 0f);

        void PointAtSwatch(RectTransform swatch, float delay = 0f);
        void Hide();
    }
}
