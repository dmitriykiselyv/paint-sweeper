using UnityEngine;

namespace App.UI.Common
{
    /// <summary>
    /// Numbers and colours inside the text of a card. Colours have no names on most levels, so they are shown as small
    /// tiles, and a number has the colour of its tile.
    /// </summary>
    public readonly struct CardTextStyle
    {
        private const string SwatchSprite = "swatch";
        private const string CheckMarkSprite = "check";

        /// <summary>Yellow as bright as its tile is lost on a white card.</summary>
        private const float MaxNumberBrightness = .6f;

        private readonly string _numberFont;

        /// <param name="numberFont">Name of a font asset that is registered in <c>MaterialReferenceManager</c>.</param>
        public CardTextStyle(string numberFont)
        {
            _numberFont = numberFont;
        }

        public string Number(int number, Color32 color) => $"<font=\"{_numberFont}\"><color=#{Hex(Readable(color))}>{number}</color></font>";
        public string Swatch(Color32 color) => Sprite(SwatchSprite, color);
        public string CheckMark(Color32 color) => Sprite(CheckMarkSprite, color);

        private static string Sprite(string name, Color32 color) => $"<sprite name=\"{name}\" color=#{Hex(color)}>";
        private static Color32 Readable(Color color)
        {
            float brightness = color.r * .299f + color.g * .587f + color.b * .114f;
            return brightness > MaxNumberBrightness ? color * (MaxNumberBrightness / brightness) : color;
        }

        private static string Hex(Color32 color) => ColorUtility.ToHtmlStringRGB(color);
    }
}
