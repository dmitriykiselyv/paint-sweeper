using System.Collections.Generic;
using App.Core.Board;
using App.Core.Tutorial;
using App.Gameplay.Config;
using App.Gameplay.Level;
using App.Gameplay.Level.Signals;
using App.Gameplay.Tutorial;
using App.Gameplay.Tutorial.Signals;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Zenject;

namespace App.Tests.Tutorial
{
    /// <summary>The real tutorial levels, played the way the steps ask.</summary>
    [TestFixture]
    public class TutorialServiceTests : ServiceTestFixture
    {
        private const string CatalogPath = "Assets/App/Settings/LevelCatalog.asset";
        private const int FirstSteps = 0;
        private const int Cat = 2;
        private const int MaxMoves = 200;

        private FeelConfigSO _feel;
        private LevelSessionService _session;
        private TutorialService _tutorial;

        protected override void DeclareSignals()
        {
            LevelSignals.Declare(Container);
            Container.DeclareSignal<TutorialStepStartedSignal>().OptionalSubscriber();
            Container.DeclareSignal<TutorialProgressedSignal>().OptionalSubscriber();
            Container.DeclareSignal<TutorialRefusedSignal>().OptionalSubscriber();
            Container.DeclareSignal<TutorialEndedSignal>().OptionalSubscriber();
        }

        [SetUp]
        public void SetUp()
        {
            _feel = ScriptableObject.CreateInstance<FeelConfigSO>();
            _session = new LevelSessionService(AssetDatabase.LoadAssetAtPath<LevelCatalogSO>(CatalogPath), new FakeConfigProvider(), Bus);
            _tutorial = new TutorialService(_session, _feel, Bus);
            _tutorial.Initialize();
        }

        [TearDown]
        public void TearDown()
        {
            _tutorial.Dispose();
            Object.DestroyImmediate(_feel);
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        public void FollowingTheStepsFinishesTheLevelWithoutMistakes(int level)
        {
            List<MistakeMadeSignal> mistakes = Capture<MistakeMadeSignal>();
            Start(level);

            PlayTo(TutorialStepKind.Free);
            PaintTheRest();

            Assert.That(_session.Board.IsSolved, Is.True);
            Assert.That(mistakes, Is.Empty);
            Assert.That(_tutorial.Step, Is.Null);
        }

        [Test]
        public void NothingIsAllowedBeforeTheFirstStep()
        {
            _session.StartLevel(FirstSteps);

            Assert.That(_tutorial.Step, Is.Null);
            Assert.That(_tutorial.Allows(TutorialMove.Paint, 3), Is.False);
        }

        [Test]
        public void AStepAllowsOnlyItsMove()
        {
            List<TutorialRefusedSignal> refused = Capture<TutorialRefusedSignal>();
            Start(FirstSteps);
            Assert.That(_tutorial.Allows(TutorialMove.Paint, 3), Is.False, "A card to read takes no moves.");

            _tutorial.GoOn();
            int cell = _tutorial.Step.Cell;

            Assert.That(_tutorial.Allows(TutorialMove.Paint, cell), Is.True);
            Assert.That(_tutorial.Allows(TutorialMove.Cross, cell), Is.False);
            Assert.That(_tutorial.Allows(TutorialMove.Paint, cell + 1), Is.False);
            Assert.That(_tutorial.AllowsColor(1), Is.False, "The wrong colour would cost the next move.");
            Assert.That(refused, Has.Count.EqualTo(4));
            Assert.That(refused[3].Color, Is.EqualTo(1));
        }

        [Test]
        public void ThePaletteStepWaitsForItsColor()
        {
            Start(FirstSteps);
            while (!_tutorial.Step.WaitsForPalette)
                DoStep();
            TutorialStep palette = _tutorial.Step;

            _tutorial.GoOn();
            Assert.That(_tutorial.Step, Is.SameAs(palette), "There is no button on this card.");

            Assert.That(_tutorial.AllowsColor(palette.ColorAfter), Is.True);
            _session.SelectColor(palette.ColorAfter);
            Assert.That(_tutorial.Step, Is.Not.SameAs(palette));
        }

        [Test]
        public void AGoalIsReachedInAnyOrderAndWaitsForThePlayerToSeeIt()
        {
            Start(Cat);
            while (_tutorial.Step.Kind != TutorialStepKind.Goal)
                DoStep();
            TutorialStep goal = _tutorial.Step;

            _session.SelectColor(goal.Color);
            var cells = new List<int>();
            foreach (int cell in _session.Board.Level.NeighboursOf(goal.Subject))
            {
                if (_session.Board.IsEmpty(cell))
                    cells.Add(cell);
            }

            cells.Reverse();
            foreach (int cell in cells)
            {
                Assert.That(_tutorial.Allows(TutorialMove.Cross, cell), Is.True);
                _session.ToggleCross(cell);
                Assert.That(_tutorial.Allows(TutorialMove.Cross, cell), Is.False, "A second tap would take the cross away.");
            }

            Assert.That(_session.Board.GetClueState(goal.Subject), Is.EqualTo(ClueState.Used));
            Assert.That(_tutorial.Step, Is.SameAs(goal));
            _tutorial.Advance(_feel.Tutorial.NumberGoalPause);
            Assert.That(_tutorial.Step, Is.Not.SameAs(goal));
        }

        [Test]
        public void AStuckPlayerIsShownTheNextMove()
        {
            Start(Cat);
            PlayTo(TutorialStepKind.Free);
            Assert.That(_tutorial.Ghost, Is.Null);

            _tutorial.Advance(_feel.Tutorial.GhostIdleTime);

            Assert.That(_tutorial.Ghost.HasValue, Is.True);
            int cell = _tutorial.Ghost.Value.Cell;
            Assert.That(_tutorial.Ghost.Value.Color, Is.EqualTo(_session.Board.Level.SolutionAt(cell)));

            _session.SelectColor(_tutorial.Ghost.Value.Color);
            _session.Paint(cell);
            Assert.That(_tutorial.Ghost, Is.Null);
        }

        [Test]
        public void ThreeMistakesInARowShowTheNextMoveToo()
        {
            Start(Cat);
            PlayTo(TutorialStepKind.Free);
            int cell = FindEmptyCell();
            _session.SelectColor((_session.Board.Level.SolutionAt(cell) + 1) % _session.Board.Level.ColorCount);

            for (int i = 0; i < _feel.Tutorial.GhostMistakes; i++)
            {
                Assert.That(_tutorial.Ghost, Is.Null);
                _session.Paint(cell);
            }

            Assert.That(_tutorial.Ghost.HasValue, Is.True);
        }

        [Test]
        public void AUsualLevelIsNotGuided()
        {
            Start(3);

            Assert.That(_tutorial.Step, Is.Null);
            Assert.That(_tutorial.Allows(TutorialMove.Cross, 0), Is.True);
            Assert.That(_tutorial.AllowsColor(1), Is.True);
        }

        [TestCase("{\"steps\":[{\"type\":\"action\",\"action\":\"poke\",\"cell\":[0,0]}]}")]
        [TestCase("{\"steps\":[{\"type\":\"action\",\"action\":\"hold\",\"cell\":[{},0]}]}")]
        [TestCase("{\"steps\":[{\"type\":\"action\",\"action\":\"hold\",\"cell\":[99,0]}]}")]
        [TestCase("{\"steps\":[{\"type\":\"goal\"}]}")]
        [TestCase("{}")]
        public void ABrokenStepIsReportedAndNotGuessed(string json)
        {
            _session.StartLevel(FirstSteps);

            Assert.That(() => TutorialParser.ParseSteps(json, _session.Board.Level), Throws.InstanceOf<System.FormatException>());
        }

        private void Start(int level)
        {
            _session.StartLevel(level);
            _tutorial.Advance(_feel.Tutorial.StartDelay);
        }

        private void PlayTo(TutorialStepKind kind)
        {
            for (int i = 0; i < MaxMoves && _tutorial.Step.Kind != kind; i++)
                DoStep();
            Assert.That(_tutorial.Step.Kind, Is.EqualTo(kind));
        }

        /// <summary>One thing a player does: the button, the palette or one cell.</summary>
        private void DoStep()
        {
            TutorialStep step = _tutorial.Step;
            if (step.WaitsForPalette)
            {
                _session.SelectColor(step.ColorAfter);
                return;
            }

            if (step.Kind == TutorialStepKind.Info)
            {
                _tutorial.GoOn();
                return;
            }

            int cell = step.FindNextCell(_session.Board);
            if (cell == TutorialStep.None)
            {
                _tutorial.Advance(_feel.Tutorial.NumberGoalPause);
                return;
            }

            if (step.Color != _session.SelectedColor)
            {
                Assert.That(_tutorial.AllowsColor(step.Color), Is.True);
                _session.SelectColor(step.Color);
            }

            Assert.That(_tutorial.Allows(step.Move, cell), Is.True);
            if (step.Move == TutorialMove.Paint)
                _session.Paint(cell);
            else
                _session.ToggleCross(cell);
        }

        private void PaintTheRest()
        {
            while (!_session.Board.IsSolved)
            {
                int cell = FindEmptyCell();
                _session.SelectColor(_session.Board.Level.SolutionAt(cell));
                _session.Paint(cell);
            }
        }

        private int FindEmptyCell()
        {
            int cell = 0;
            while (!_session.Board.IsEmpty(cell))
                cell++;
            return cell;
        }
    }
}
