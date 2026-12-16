using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using App.Core.Board;
using App.Core.Hints;
using App.Core.Levels;
using App.Gameplay.Level;
using App.UI.HintCard;
using NUnit.Framework;
using UnityEngine;

namespace App.Tests.Hints
{
    [TestFixture]
    public class HintTextBuilderTests
    {
        private const string LevelsFolder = "Assets/App/Content/Levels";

        private static readonly HintTextStyle Style = new HintTextStyle
        {
            NumberFont = "Font", Swatch = "swatch", CheckMark = "check",
        };

        private LevelPaletteSO _palette;

        [SetUp]
        public void SetUp()
        {
            _palette = ScriptableObject.CreateInstance<LevelPaletteSO>();
            _palette.Colors = new[]
            {
                new Color32(0xAA, 0, 0, 255), new Color32(0, 0xBB, 0, 255),
                new Color32(0xFF, 0xF0, 0xE0, 255), new Color32(0, 0, 0x33, 255),
            };
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_palette);

        [Test]
        public void ANumberWithJustEnoughCellsIsExplained()
        {
            BoardState board = Board("111", "[[1, 1, 1]]", @"{ ""x"": 1, ""y"": 0, ""color"": 1, ""num"": 2 }");

            Assert.That(Plain(Build(board)), Is.EqualTo(
                "This 2 has 0 of [1] this colour around it — 2 more, and exactly 2 free tiles are left: paint them all."));
        }

        /// <summary>Every hint of every level: whatever comes up, the player gets a whole sentence with sensible numbers.</summary>
        [Test]
        public void EveryHintOfTheGameReadsWell()
        {
            var seen = new HashSet<HintKind>();
            foreach (string path in Directory.GetFiles(LevelsFolder, "*.json"))
            {
                var board = new BoardState(LevelParser.Parse(File.ReadAllText(path)));
                while (!board.IsSolved)
                {
                    Hint hint = HintProcessor.FindHint(board);
                    string text = Plain(HintTextBuilder.Build(hint, board, _palette, Style));
                    seen.Add(hint.Kind);

                    Assert.That(text, Does.Match("^[A-Z\\[].*paint (it|them|them all)\\.$"), path);
                    Assert.That(text, Does.Not.Contain("needs 0"), path);
                    Assert.That(text, Does.Not.Contain("<"), path);
                    foreach (int cell in hint.Cells)
                        board.Paint(cell, hint.Color);
                }
            }

            Assert.That(seen, Is.SupersetOf(new[] { HintKind.Paint, HintKind.Derived, HintKind.Elimination, HintKind.Pair }));
        }

        private string Build(BoardState board) =>
            HintTextBuilder.Build(HintProcessor.FindHint(board), board, _palette, Style);

        /// <summary>The text as the player reads it, with a colour as its index in brackets.</summary>
        private string Plain(string text)
        {
            string[] colors = _palette.Colors.Select(static c => ColorUtility.ToHtmlStringRGB(c)).ToArray();
            text = Regex.Replace(text, "<sprite name=\"swatch\" color=#(\\w+)>", m => $"[{System.Array.IndexOf(colors, m.Groups[1].Value)}]");
            text = text.Replace("<sprite name=\"check\" color=#000033>", "✓");
            return Regex.Replace(text, "</?(font|color|nobr|u)\\b[^>]*>", string.Empty);
        }

        private static BoardState Board(string mask, string solution, string clues) => new BoardState(LevelParser.Parse(
            $@"{{ ""id"": ""test"", ""name"": ""Test"", ""width"": {mask.Length}, ""height"": 1, ""colors"": 3,
                ""mask"": [""{mask}""], ""solution"": {solution}, ""clues"": [{clues}] }}"));
    }
}
