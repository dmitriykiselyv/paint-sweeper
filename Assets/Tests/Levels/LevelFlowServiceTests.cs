using System.Collections.Generic;
using App.Gameplay.Board;
using App.Gameplay.Config;
using App.Gameplay.Level;
using App.Gameplay.Level.Signals;
using App.Gameplay.Streak;
using App.Services.Ads;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;
using Zenject;

namespace App.Tests.Levels
{
    /// <summary>The game cycle as a whole: session, progress and flow over a save in memory.</summary>
    [TestFixture]
    public class LevelFlowServiceTests : ServiceTestFixture
    {
        private const int EmptyCell = 1;

        private readonly List<Object> _created = new List<Object>();

        private FakeUserGateway _gateway;
        private FakeAdsService _ads;
        private FakeConfigProvider _config;
        private LevelCatalogSO _catalog;
        private BoardCameraModel _camera;
        private LevelSessionService _session;
        private LevelProgressService _progress;
        private StreakService _streak;
        private LevelFlowService _flow;

        protected override void DeclareSignals()
        {
            LevelSignals.Declare(Container);
            Container.DeclareSignal<StreakChangedSignal>().OptionalSubscriber();
        }

        [SetUp]
        public void SetUp()
        {
            _gateway = new FakeUserGateway();
            _ads = new FakeAdsService();
            _config = new FakeConfigProvider();
            _catalog = ScriptableObject.CreateInstance<LevelCatalogSO>();
            _created.Add(_catalog);
            var feel = ScriptableObject.CreateInstance<FeelConfigSO>();
            _created.Add(feel);
            _camera = new BoardCameraModel(feel);
            AddLevel("tutorial", isTutorial: true);
            AddLevel("second");
            AddLevel("third");
            _gateway.Profile.LevelIndex = 1;
        }

        [TearDown]
        public void TearDown()
        {
            CloseApp();
            foreach (Object asset in _created)
                Object.DestroyImmediate(asset);
            _created.Clear();
        }

        [Test]
        public void ALevelLeftInTheMiddleOpensWhereItWasLeft()
        {
            OpenApp();
            _session.ToggleCross(EmptyCell);
            MakeMistakes(1);

            OpenApp();

            Assert.That(_session.LevelIndex, Is.EqualTo(1));
            Assert.That(_session.Hearts, Is.EqualTo(2));
            Assert.That(_session.Board.HasCross(EmptyCell, 1), Is.True);
            Assert.That(_progress.AttemptsOf("second"), Is.EqualTo(1), "Coming back is not a new attempt.");
        }

        [Test]
        public void TheViewIsKeptEvenWithoutAMove()
        {
            OpenApp();
            _camera.SetFieldSize(new Vector2(60f, 60f));
            _camera.SetBoard(_session.Board.Level);
            _camera.CenterOn(new Vector2(1f, 0f), 2f);
            Vector2 center = _camera.CenterCell();

            _progress.HandleFocusChanged(hasFocus: false);
            OpenApp();

            Assert.That(_progress.SavedView.Scale, Is.EqualTo(2f));
            Assert.That(_progress.SavedView.X, Is.EqualTo(center.x).Within(.001f));
        }

        [Test]
        public void ACrossAloneIsProgressToComeBackTo()
        {
            OpenApp();
            Assert.That(_session.Board.HasMoves, Is.False);
            _session.ToggleCross(EmptyCell);

            OpenApp();

            Assert.That(_session.Board.HasMoves, Is.True);
        }

        [Test]
        public void ClosingTheLoseScreenDoesNotHelp()
        {
            OpenApp();
            MakeMistakes(3);
            var failed = new List<LevelFailedSignal>();

            OpenApp(() => Bus.Subscribe<LevelFailedSignal>(failed.Add));

            Assert.That(_session.IsPlaying, Is.False);
            Assert.That(failed, Has.Count.EqualTo(1));
            Assert.That(failed[0].IsResumed, Is.True);
        }

        [Test]
        public void AWinCountsBeforeTheNextButton()
        {
            OpenApp();
            Win();

            OpenApp();

            Assert.That(_session.LevelIndex, Is.EqualTo(2));
            Assert.That(_session.Board.IsSolved, Is.False);
        }

        [Test]
        public void AfterTheLastLevelTheGameGoesRoundWithoutTheTutorial()
        {
            _gateway.Profile.LevelIndex = 2;
            OpenApp();
            Win();

            Assert.That(_progress.CurrentLevelIndex, Is.EqualTo(1));
        }

        [Test]
        public void ARestartIsANewAttemptWithFullHearts()
        {
            OpenApp();
            MakeMistakes(3);

            _flow.RestartAsync().Forget();

            Assert.That(_session.Hearts, Is.EqualTo(3));
            Assert.That(_session.IsPlaying, Is.True);
            Assert.That(_progress.AttemptsOf("second"), Is.EqualTo(2));
            Assert.That(_ads.Shown, Is.EqualTo(new[] { AdPlacement.Restart }));
        }

        [Test]
        public void TheFirstLevelsReviveForFree()
        {
            OpenApp();
            MakeMistakes(3);

            RewardedResult? result = _flow.ReviveAsync().GetAwaiter().GetResult();

            Assert.That(result, Is.EqualTo(RewardedResult.Granted));
            Assert.That(_session.Hearts, Is.EqualTo(1));
            Assert.That(_ads.Shown, Is.Empty);
        }

        [TestCase(RewardedResult.Granted, true)]
        [TestCase(RewardedResult.Skipped, false)]
        [TestCase(RewardedResult.NotReady, false)]
        public void AReviveForAnAdNeedsTheReward(RewardedResult ad, bool isRevived)
        {
            _config.Config.Revive.FreeUpToLevel = 0;
            _ads.Rewarded = ad;
            OpenApp();
            MakeMistakes(3);

            _flow.ReviveAsync().Forget();

            Assert.That(_session.IsPlaying, Is.EqualTo(isRevived));
            Assert.That(_session.Hearts, Is.EqualTo(isRevived ? 1 : 0));
        }

        [Test]
        public void ReviveAndRestartTappedTogetherRunOnce()
        {
            _config.Config.Revive.FreeUpToLevel = 0;
            OpenApp();
            MakeMistakes(3);
            _ads.Hold = new UniTaskCompletionSource();

            _flow.ReviveAsync().Forget();
            _flow.RestartAsync().Forget();
            _ads.Hold.TrySetResult();

            Assert.That(_ads.Shown, Is.EqualTo(new[] { AdPlacement.Revive }));
            Assert.That(_session.Hearts, Is.EqualTo(1));
        }

        [Test]
        public void TheStreakGrowsWithEveryWinAndOutlivesTheApp()
        {
            OpenApp();
            Win();
            _flow.GoToNextLevelAsync().Forget();
            Win();

            OpenApp();

            Assert.That(_streak.Current, Is.EqualTo(2));
        }

        [Test]
        public void TheTutorialIsNotInTheStreak()
        {
            _gateway.Profile.LevelIndex = 0;
            OpenApp();
            Win();

            Assert.That(_session.Board.IsSolved, Is.True);
            Assert.That(_streak.Current, Is.EqualTo(0));
        }

        [Test]
        public void LeavingInTheMiddleOfALevelKeepsTheStreak()
        {
            _gateway.Profile.WinStreak = 4;
            OpenApp();
            MakeMistakes(1);

            OpenApp();

            Assert.That(_streak.Current, Is.EqualTo(4));
        }

        [Test]
        public void ARestartBurnsTheStreakForGood()
        {
            _gateway.Profile.WinStreak = 4;
            OpenApp();
            MakeMistakes(3);
            Assert.That(_streak.Current, Is.EqualTo(4), "On the lose screen it is only at risk.");

            _flow.RestartAsync().Forget();
            OpenApp();

            Assert.That(_streak.Current, Is.EqualTo(0));
        }

        [Test]
        public void AReviveKeepsTheStreak()
        {
            _gateway.Profile.WinStreak = 4;
            OpenApp();
            MakeMistakes(3);

            _flow.ReviveAsync().Forget();
            Win();

            Assert.That(_streak.Current, Is.EqualTo(5));
            Assert.That(_streak.IsMilestone, Is.True);
        }

        [Test]
        public void ClosingTheGameOnTheLoseScreenDoesNotSaveTheStreakFromARestart()
        {
            _gateway.Profile.WinStreak = 4;
            OpenApp();
            MakeMistakes(3);

            OpenApp();
            Assert.That(_session.IsPlaying, Is.False);
            _flow.RestartAsync().Forget();

            Assert.That(_streak.Current, Is.EqualTo(0));
        }

        [TestCase(0, false)]
        [TestCase(4, false)]
        [TestCase(5, true)]
        [TestCase(6, false)]
        [TestCase(10, true)]
        public void RoundNumbersAreMilestones(int streak, bool isMilestone)
        {
            _gateway.Profile.WinStreak = streak;
            OpenApp();

            Assert.That(_streak.IsMilestone, Is.EqualTo(isMilestone));
        }

        [Test]
        public void ATutorialLevelAlwaysStartsFromTheBeginning()
        {
            _gateway.Profile.LevelIndex = 0;
            OpenApp();
            _session.ToggleCross(EmptyCell);

            OpenApp();

            Assert.That(_session.Board.HasCross(EmptyCell, 1), Is.False);
        }

        /// <summary>Starts the app over the same save. The previous run is closed first, which writes what it had to.</summary>
        private void OpenApp(System.Action beforeStart = null)
        {
            CloseApp();
            _gateway.Reload();
            _session = new LevelSessionService(_catalog, _config, Bus);
            _progress = new LevelProgressService(_gateway, _session, _catalog, _camera, Bus);
            _streak = new StreakService(_gateway, _session, _config, Bus);
            _flow = new LevelFlowService(_session, _progress, _streak, _ads, _config, _catalog);
            _progress.Initialize();
            _streak.Initialize();
            beforeStart?.Invoke();
            _flow.Initialize();
        }

        private void CloseApp()
        {
            _progress?.Dispose();
            _streak?.Dispose();
            _flow?.Dispose();
            _progress = null;
            _streak = null;
            _flow = null;
        }

        /// <summary>The empty cell is of colour 1, which is chosen from the start. A cross goes there with a mistake too.</summary>
        private void MakeMistakes(int count)
        {
            int color = _session.SelectedColor;
            _session.SelectColor(0);
            for (int i = 0; i < count; i++)
                _session.Paint(EmptyCell);
            _session.SelectColor(color);
        }

        private void Win() => _session.Paint(EmptyCell);

        private void AddLevel(string id, bool isTutorial = false) => _catalog.Levels.Add(new LevelEntry
        {
            Level = Text($@"{{ ""id"": ""{id}"", ""name"": ""Test"", ""width"": 2, ""height"": 1, ""colors"": 2, ""mask"": [""11""],
                ""solution"": [[1, 1]], ""clues"": [{{ ""x"": 0, ""y"": 0, ""color"": 1, ""num"": 1 }}] }}"),
            Tutorial = isTutorial ? Text("{}") : null,
        });

        private TextAsset Text(string text)
        {
            var asset = new TextAsset(text);
            _created.Add(asset);
            return asset;
        }
    }
}
