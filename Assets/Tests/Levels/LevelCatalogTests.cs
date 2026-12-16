using System.Collections.Generic;
using System.Linq;
using App.Core.Levels;
using App.Gameplay.Level;
using NUnit.Framework;
using UnityEditor;

namespace App.Tests.Levels
{
    /// <summary>The shipped levels. A broken one stops the player for good, because levels open one after another.</summary>
    [TestFixture]
    public class LevelCatalogTests
    {
        private const string CatalogPath = "Assets/App/Settings/LevelCatalog.asset";
        private const int TutorialCount = 3;

        private static LevelCatalogSO LoadCatalog() => AssetDatabase.LoadAssetAtPath<LevelCatalogSO>(CatalogPath);

        private static IEnumerable<TestCaseData> Entries() => LoadCatalog().Levels
            .Select(static (entry, i) => new TestCaseData(entry).SetName($"Level {i + 1} {(entry.Level != null ? entry.Level.name : "missing")}"));

        [Test]
        public void TheCatalogHoldsAllLevelsOfThePrototypeWithTutorialsFirst()
        {
            List<LevelEntry> levels = LoadCatalog().Levels;

            Assert.That(levels, Has.Count.EqualTo(100));
            Assert.That(levels.Take(TutorialCount).All(static e => e.IsTutorial), "The tutorials come first.");
            Assert.That(levels.Skip(TutorialCount).Any(static e => e.IsTutorial), Is.False, "Only the first three are tutorials.");
        }

        [Test]
        public void LevelIdsAreUnique() =>
            Assert.That(LoadCatalog().Levels.Select(static e => LevelParser.Parse(e.Level.text).Id), Is.Unique);

        [TestCaseSource(nameof(Entries))]
        public void LevelIsComplete(LevelEntry entry)
        {
            Assert.That(LevelValidator.Validate(LevelParser.Parse(entry.Level.text)), Is.Empty);
            Assert.That(entry.Palette, Is.Not.Null, "A level needs a palette.");
            Assert.That(entry.Palette.Colors, Has.Length.EqualTo(LevelPaletteSO.ColorCount));
            Assert.That(entry.VictoryArt != null || entry.IsTutorial, "Only tutorials go without a victory picture.");
        }
    }
}
