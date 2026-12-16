using System;
using App.Core.Levels;
using NUnit.Framework;

namespace App.Tests.Levels
{
    [TestFixture]
    public class LevelValidatorTests
    {
        // 1 0    the 1 at the bottom left sees one cell of its colour, the top right corner is outside the shape
        // 0 .
        private const string Level = @"{
            ""id"": ""test"", ""name"": ""Test"", ""width"": 2, ""height"": 2, ""colors"": 2,
            ""mask"": [""11"", ""10""],
            ""solution"": [[1, 0], [1, -1]],
            ""clues"": [{ ""x"": 0, ""y"": 0, ""color"": 1, ""num"": 1 }]
        }";

        [Test]
        public void AConsistentLevelHasNoProblems() =>
            Assert.That(LevelValidator.Validate(LevelParser.Parse(Level)), Is.Empty);

        [TestCase(@"""num"": 1", @"""num"": 2", "says 2", TestName = "A number that does not match the picture")]
        [TestCase(@"""color"": 1", @"""color"": 0", "number has colour 0", TestName = "A number of the wrong colour")]
        [TestCase(@"[1, 0]", @"[1, 5]", "has colour 5", TestName = "A colour the level does not have")]
        [TestCase(@"[1, -1]", @"[1, 0]", "outside the shape", TestName = "Paint outside the shape")]
        [TestCase(@"""num"": 1 }", @"""num"": 1, ""latent"": true }", "no number is visible", TestName = "Nothing to start from")]
        public void ABrokenLevelIsReported(string from, string to, string expected)
        {
            string broken = Level.Replace(from, to);
            Assert.That(broken, Is.Not.EqualTo(Level), "The test did not break anything.");

            Assert.That(LevelValidator.Validate(LevelParser.Parse(broken)), Has.Some.Contains(expected));
        }

        [TestCase(@"""10""", @"""1""", TestName = "A short mask row")]
        [TestCase(@"""width"": 2,", "", TestName = "No width")]
        [TestCase(@"""x"": 0", @"""x"": 7", TestName = "A clue off the board")]
        [TestCase(@"[1, 0]", @"[1, ""red""]", TestName = "Text instead of a colour")]
        public void AnUnreadableLevelNamesItself(string from, string to)
        {
            string broken = Level.Replace(from, to);
            Assert.That(broken, Is.Not.EqualTo(Level), "The test did not break anything.");

            Assert.That(() => LevelParser.Parse(broken), Throws.TypeOf<FormatException>().With.Message.Contains("test"));
        }
    }
}
