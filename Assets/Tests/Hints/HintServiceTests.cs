using System.Collections.Generic;
using App.Gameplay.Hints;
using App.Gameplay.Hints.Signals;
using App.Gameplay.Level;
using App.Services.Ads;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;
using Zenject;

namespace App.Tests.Hints
{
    [TestFixture]
    public class HintServiceTests : ServiceTestFixture
    {
        private const int Tutorial = 0;
        private const int Level = 1;

        private readonly List<Object> _created = new List<Object>();

        private FakeUserGateway _gateway;
        private FakeAdsService _ads;
        private FakeConfigProvider _config;
        private LevelSessionService _session;
        private HintService _hints;

        protected override void DeclareSignals()
        {
            LevelSignals.Declare(Container);
            Container.DeclareSignal<HintShownSignal>().OptionalSubscriber();
            Container.DeclareSignal<HintProgressedSignal>().OptionalSubscriber();
            Container.DeclareSignal<HintClosedSignal>().OptionalSubscriber();
            Container.DeclareSignal<HintCountChangedSignal>().OptionalSubscriber();
        }

        [SetUp]
        public void SetUp()
        {
            _gateway = new FakeUserGateway();
            _ads = new FakeAdsService();
            _config = new FakeConfigProvider();

            // A 2 in the corner and two empty cells beside it, both of its colour.
            var catalog = ScriptableObject.CreateInstance<LevelCatalogSO>();
            _created.Add(catalog);
            var level = new TextAsset(@"{ ""id"": ""test"", ""name"": ""Test"", ""width"": 3, ""height"": 1, ""colors"": 2,
                ""mask"": [""111""], ""solution"": [[1, 1, 1]], ""clues"": [{ ""x"": 1, ""y"": 0, ""color"": 1, ""num"": 2 }] }");
            var tutorial = new TextAsset("{}");
            _created.Add(level);
            _created.Add(tutorial);
            catalog.Levels.Add(new LevelEntry { Level = level, Tutorial = tutorial });
            catalog.Levels.Add(new LevelEntry { Level = level });

            _session = new LevelSessionService(catalog, _config, Bus);
            _hints = new HintService(_session, _gateway, _ads, _config, Bus);
            _hints.Initialize();
            _session.StartLevel(Level);
        }

        [TearDown]
        public void TearDown()
        {
            _hints.Dispose();
            foreach (Object asset in _created)
                Object.DestroyImmediate(asset);
            _created.Clear();
        }

        [Test]
        public void AHintIsSpentAndSavedAndChoosesTheColour()
        {
            _session.SelectColor(0);

            Assert.That(Request(), Is.EqualTo(HintRequestResult.Shown));

            _gateway.Reload();
            Assert.That(_hints.HintsLeft, Is.EqualTo(2));
            Assert.That(_session.SelectedColor, Is.EqualTo(1));
            Assert.That(_hints.Current.Cells, Is.EquivalentTo(new[] { 0, 2 }));
        }

        [Test]
        public void AskingForTheSameHintAgainIsFree()
        {
            List<HintShownSignal> shown = Capture<HintShownSignal>();

            Request();
            Request();

            Assert.That(_hints.HintsLeft, Is.EqualTo(2));
            Assert.That(shown.ConvertAll(static s => s.IsRepeated), Is.EqualTo(new[] { false, true }));
        }

        [Test]
        public void AHintStaysUntilItsMoveIsMade()
        {
            Request();

            _session.SelectColor(0);
            _session.Paint(0);
            Assert.That(_hints.Current, Is.Not.Null, "A mistake is not the move.");

            _session.SelectColor(1);
            _session.Paint(0);
            Assert.That(_hints.Current, Is.Not.Null, "Half of the move is not the move.");

            _session.Paint(2);
            Assert.That(_hints.Current, Is.Null);
        }

        [Test]
        public void ANewStartOfTheLevelTakesTheHintAway()
        {
            Request();

            _session.StartLevel(Level);

            Assert.That(_hints.Current, Is.Null);
        }

        [TestCase(RewardedResult.Granted, HintRequestResult.Shown, 1)]
        [TestCase(RewardedResult.Skipped, HintRequestResult.AdSkipped, 0)]
        [TestCase(RewardedResult.NotReady, HintRequestResult.AdNotReady, 0)]
        public void WithoutHintsItTakesAnAd(RewardedResult ad, HintRequestResult expected, int left)
        {
            _gateway.Profile.HintsLeft = 0;
            _config.Config.Hints.RewardCount = 2;
            _ads.Rewarded = ad;

            Assert.That(Request(), Is.EqualTo(expected));

            Assert.That(_hints.HintsLeft, Is.EqualTo(left));
            Assert.That(_hints.Current != null, Is.EqualTo(expected == HintRequestResult.Shown));
            Assert.That(_ads.Shown, Is.EqualTo(new[] { AdPlacement.Hint }));
        }

        [Test]
        public void TwoTapsShowOneAd()
        {
            _gateway.Profile.HintsLeft = 0;
            _ads.Hold = new UniTaskCompletionSource();

            _hints.RequestAsync().Forget();
            _hints.RequestAsync().Forget();
            _ads.Hold.TrySetResult();

            Assert.That(_ads.Shown, Has.Count.EqualTo(1));
            Assert.That(_hints.HintsLeft, Is.EqualTo(0));
            Assert.That(_hints.Current, Is.Not.Null);
        }

        [Test]
        public void TheTutorialHasNoHints()
        {
            _session.StartLevel(Tutorial);

            Assert.That(Request(), Is.EqualTo(HintRequestResult.Ignored));
            Assert.That(_hints.HintsLeft, Is.EqualTo(3));
        }

        private HintRequestResult Request() => _hints.RequestAsync().GetAwaiter().GetResult();
    }
}
