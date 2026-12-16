using System.Collections.Generic;
using App.Gameplay.Config;
using App.Gameplay.Level;
using App.Gameplay.Level.Signals;
using NUnit.Framework;
using UnityEngine;

namespace App.Tests.Levels
{
    [TestFixture]
    public class LevelSessionServiceTests : ServiceTestFixture
    {
        private const int NumberCell = 0;
        private const int SameColorCell = 1;
        private const int OtherColorCell = 2;

        // A number in the corner of a 2x2 board: one cell of its own colour, two of the other.
        private const string TwoColors = @"{
            ""id"": ""test"", ""name"": ""Test"", ""width"": 2, ""height"": 2, ""colors"": 2,
            ""mask"": [""11"", ""11""],
            ""solution"": [[1, 1], [0, 0]],
            ""clues"": [{ ""x"": 0, ""y"": 0, ""color"": 1, ""num"": 1 }, { ""x"": 1, ""y"": 1, ""color"": 0, ""num"": 1 }]
        }";

        private readonly List<Object> _created = new List<Object>();

        private GameConfig _config;

        protected override void DeclareSignals()
        {
            LevelSignals.Declare(Container);
        }

        [TearDown]
        public void DestroyAssets()
        {
            foreach (Object asset in _created)
                Object.DestroyImmediate(asset);
            _created.Clear();
        }

        [Test]
        public void AMistakeCostsAHeartAndLeavesACross()
        {
            LevelSessionService session = Start(TwoColors);
            var hearts = Capture<HeartsChangedSignal>();

            session.SelectColor(0);
            session.Paint(SameColorCell);

            Assert.That(session.Hearts, Is.EqualTo(2));
            Assert.That(session.Board.HasCross(SameColorCell, 0), Is.True);
            Assert.That(hearts, Has.Count.EqualTo(1));
            Assert.That((hearts[0].Previous, hearts[0].Current), Is.EqualTo((3, 2)));
        }

        [Test]
        public void TheLastHeartEndsTheLevelAtOnce()
        {
            LevelSessionService session = Start(TwoColors);
            _config.MaxHearts = 1;
            session.StartLevel(0);
            var failed = Capture<LevelFailedSignal>();

            session.SelectColor(0);
            session.Paint(SameColorCell);
            session.ToggleCross(OtherColorCell);
            session.SelectColor(1);
            session.Paint(SameColorCell);

            Assert.That(failed, Has.Count.EqualTo(1));
            Assert.That(session.IsPlaying, Is.False);
            Assert.That(session.Board.HasCross(OtherColorCell, 0), Is.False, "A cross was put after the level was lost.");
            Assert.That(session.Board.IsEmpty(SameColorCell), Is.True, "A cell was painted after the level was lost.");
        }

        [Test]
        public void MistakesAreFreeInTheTutorial()
        {
            LevelSessionService session = Start(TwoColors, isTutorial: true);
            var mistakes = Capture<MistakeMadeSignal>();

            session.SelectColor(0);
            session.Paint(SameColorCell);

            Assert.That(mistakes, Has.Count.EqualTo(1));
            Assert.That(session.Hearts, Is.EqualTo(3));
        }

        [Test]
        public void TheLastCellWinsTheLevel()
        {
            LevelSessionService session = Start(TwoColors);
            var completed = Capture<LevelCompletedSignal>();

            session.SelectColor(1);
            session.Paint(SameColorCell);
            Assert.That(completed, Is.Empty);
            session.SelectColor(0);
            session.Paint(OtherColorCell);

            Assert.That(completed, Has.Count.EqualTo(1));
            Assert.That(completed[0].LastCell, Is.EqualTo(OtherColorCell));
            Assert.That(session.IsPlaying, Is.False);
        }

        [Test]
        public void PaintingAPaintedCellIsNotAMistake()
        {
            LevelSessionService session = Start(TwoColors);

            session.SelectColor(0);
            session.Paint(NumberCell);

            Assert.That(session.Hearts, Is.EqualTo(3));
        }

        [TestCase(TwoColors, 0, TestName = "Numbers of different colours start with the first colour")]
        [TestCase(@"{ ""id"": ""test"", ""name"": ""Test"", ""width"": 2, ""height"": 1, ""colors"": 2, ""mask"": [""11""],
            ""solution"": [[1, 1]], ""clues"": [{ ""x"": 0, ""y"": 0, ""color"": 1, ""num"": 1 }] }", 1,
            TestName = "Numbers of one colour start with it")]
        public void TheFirstColor(string level, int expected) =>
            Assert.That(Start(level).SelectedColor, Is.EqualTo(expected));

        private LevelSessionService Start(string level, bool isTutorial = false)
        {
            var catalog = Create<LevelCatalogSO>();
            catalog.Levels.Add(new LevelEntry { Level = Text(level), Tutorial = isTutorial ? Text("{}") : null });
            var config = Create<GameConfigSO>();
            _config = config.Values;

            var session = new LevelSessionService(catalog, new AssetGameConfigProvider(config), Bus);
            session.StartLevel(0);
            return session;
        }

        private T Create<T>() where T : ScriptableObject
        {
            var asset = ScriptableObject.CreateInstance<T>();
            _created.Add(asset);
            return asset;
        }

        private TextAsset Text(string text)
        {
            var asset = new TextAsset(text);
            _created.Add(asset);
            return asset;
        }
    }
}
