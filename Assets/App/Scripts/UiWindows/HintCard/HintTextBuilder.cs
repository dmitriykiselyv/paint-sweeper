using System.Collections.Generic;
using System.Linq;
using App.Core.Board;
using App.Core.Hints;
using App.Core.Levels;
using App.Gameplay.Level;
using UnityEngine;

namespace App.UI.HintCard
{
    /// <summary>
    /// Puts a hint into words. Colours have no names in the game, so they are shown as small tiles inside the text, and a
    /// number has the colour of its tile.
    /// </summary>
    public sealed class HintTextBuilder
    {
        private readonly Hint _hint;
        private readonly BoardState _board;
        private readonly LevelPaletteSO _palette;
        private readonly HintTextStyle _style;

        private HintTextBuilder(Hint hint, BoardState board, LevelPaletteSO palette, HintTextStyle style)
        {
            _hint = hint;
            _board = board;
            _palette = palette;
            _style = style;
        }

        private string ColorMark => Swatch(_hint.Color);
        private string ThisColor => $"<nobr>{ColorMark} this colour</nobr>";
        private string GlowingTiles => _hint.Cells.Count > 1 ? $"{_hint.Cells.Count} glowing tiles are" : "glowing tile is";
        private string PaintIt => _hint.Cells.Count > 1 ? "paint them" : "paint it";
        private string RuleOut => _hint.Reasons.Count > 1 ? "rule" : "rules";

        public static string Build(Hint hint, BoardState board, LevelPaletteSO palette, HintTextStyle style) =>
            new HintTextBuilder(hint, board, palette, style).Build();

        private string Build()
        {
            switch (_hint.Kind)
            {
                case HintKind.Paint:
                    return BuildPaint();
                case HintKind.Derived:
                    return BuildDerived();
                case HintKind.Elimination:
                    return BuildElimination();
                case HintKind.Pair:
                    return BuildPair();
                default:
                    return $"This tile is {ThisColor}: paint it.";
            }
        }

        private string BuildPaint()
        {
            int left = _board.MissingAround(_hint.Subject);
            int has = ClueAt(_hint.Subject).Number - left;
            string free = left > 1 ? "free tiles are left: paint them all" : "free tile is left: paint it";
            return $"This {Number(_hint.Subject)} has {has} of {ThisColor} around it — {left} more, and exactly {left} {free}.";
        }

        private string BuildDerived() =>
            $"This {Number(_hint.Subject)} needs {_board.MissingAround(_hint.Subject)} more {ColorMark}. " +
            $"The outlined {Numbers(_hint.Reasons)} {RuleOut} {ColorMark} out on its other free tiles — " +
            $"so the {GlowingTiles} {ThisColor}: {PaintIt}.";

        private string BuildElimination()
        {
            string colors = string.Join(" ", _hint.RuledOutColors.Select(Swatch));
            string why = _hint.Reasons.Count > 0
                ? $"The outlined {Numbers(_hint.Reasons)} {RuleOut} out {colors} on this tile"
                : $"{colors} {(_hint.RuledOutColors.Count > 1 ? "are" : "is")} crossed out on this tile";
            return $"{why} — so it's {ThisColor}: paint it.";
        }

        private string BuildPair()
        {
            int smaller = _hint.Other;
            int bigger = _hint.Subject;
            (string smallerSide, string biggerSide) = NameSides(smaller, bigger);
            int smallerLeft = _board.MissingAround(smaller);
            int biggerLeft = _board.MissingAround(bigger);

            // The prototype has one text for both cases, so a complete number "needs 0 more" there.
            string shared = smallerLeft == 0
                ? $"The {smallerSide} {Number(smaller)} is complete, so the <u>dotted</u> tiles are not {ColorMark}."
                : $"The {smallerSide} {Number(smaller)} needs {smallerLeft} more {ColorMark}{Has(smaller, smallerLeft)} — " +
                  $"only the <u>dotted</u> tiles can give {(smallerLeft > 1 ? "them" : "it")}.";
            return $"{shared} The {biggerSide} {Number(bigger)} needs {biggerLeft} more, " +
                   $"so the {GlowingTiles} {ColorMark}: {PaintIt}.";
        }

        private (string Smaller, string Bigger) NameSides(int smaller, int bigger)
        {
            int width = _board.Level.Width;
            int dx = smaller % width - bigger % width;
            int dy = smaller / width - bigger / width;
            if (Mathf.Abs(dx) >= Mathf.Abs(dy))
                return dx > 0 ? ("right", "left") : ("left", "right");
            return dy > 0 ? ("upper", "lower") : ("lower", "upper");
        }

        private string Has(int cell, int left)
        {
            int has = ClueAt(cell).Number - left;
            return has > 0 ? $" (has {has} {Sprite(_style.CheckMark, _palette.Ink)})" : string.Empty;
        }

        private string Numbers(IReadOnlyList<int> cells)
        {
            string last = Number(cells[cells.Count - 1]);
            return cells.Count == 1 ? last : $"{string.Join(", ", cells.Take(cells.Count - 1).Select(Number))} and {last}";
        }

        private string Number(int cell)
        {
            Clue clue = ClueAt(cell);
            return $"<font=\"{_style.NumberFont}\"><color=#{Hex(_palette.Colors[clue.Color])}>{clue.Number}</color></font>";
        }

        private string Swatch(int color) => Sprite(_style.Swatch, _palette.Colors[color]);
        private Clue ClueAt(int cell) => _board.Level.ClueAt(cell).Value;

        private static string Sprite(string name, Color32 color) => $"<sprite name=\"{name}\" color=#{Hex(color)}>";
        private static string Hex(Color32 color) => ColorUtility.ToHtmlStringRGB(color);
    }
}
