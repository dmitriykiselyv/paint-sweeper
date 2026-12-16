using App.UI.Common;
using UnityEngine;

namespace App.UI.HintCard
{
    public interface IHintCardView
    {
        CardTextStyle TextStyle { get; }

        /// <returns>Height of the card with this text.</returns>
        float Show(string text);

        /// <summary>Puts the card right above the area, or below it when there is no room above.</summary>
        /// <param name="area">In the units of the field, from its bottom left corner.</param>
        void PlaceBeside(Rect area);

        void Hide();
    }
}
