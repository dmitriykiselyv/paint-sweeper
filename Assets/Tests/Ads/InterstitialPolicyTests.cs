using App.Services.Ads;
using NUnit.Framework;

namespace App.Tests.Ads
{
    [TestFixture]
    public class InterstitialPolicyTests
    {
        private FakeTimeProvider _time;
        private InterstitialPolicy _policy;

        [SetUp]
        public void SetUp()
        {
            _time = new FakeTimeProvider();
            _policy = new InterstitialPolicy(new FakeConfigProvider(), _time);
        }

        [TestCase(9, false)]
        [TestCase(10, true)]
        public void TheFirstLevelsHaveNone(int level, bool expected) =>
            Assert.That(_policy.CanShow(level), Is.EqualTo(expected));

        [TestCase(89, false)]
        [TestCase(90, true)]
        public void OneAfterAnotherWaits(int seconds, bool expected)
        {
            _policy.RegisterInterstitial();
            _time.Now += seconds;

            Assert.That(_policy.CanShow(10), Is.EqualTo(expected));
        }

        [TestCase(59, false)]
        [TestCase(60, true)]
        public void ARewardedVideoBuysAPause(int seconds, bool expected)
        {
            _policy.RegisterRewarded();
            _time.Now += seconds;

            Assert.That(_policy.CanShow(10), Is.EqualTo(expected));
        }

        [Test]
        public void ARewardedVideoDoesNotShortenTheCooldown()
        {
            _policy.RegisterInterstitial();
            _policy.RegisterRewarded();
            _time.Now += 61;

            Assert.That(_policy.CanShow(10), Is.False);
        }
    }
}
