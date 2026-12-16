using System;
using System.Collections.Generic;
using App.UI.Common;

namespace App.UI.Tutorial
{
    public interface ITutorialCardView
    {
        event Action ButtonClicked;

        CardTextStyle TextStyle { get; }

        /// <summary>
        /// Gives the card one height for all of these, so neither it nor the board over it moves from step to step.
        /// </summary>
        /// <returns>The height.</returns>
        float FitHeight(IEnumerable<CardContent> contents);

        /// <summary>A card already on the screen only changes its text.</summary>
        void Show(CardContent content, float delay = 0f);

        void Hide();

        /// <summary>Reminds of the button.</summary>
        void PokeButton();
    }
}
