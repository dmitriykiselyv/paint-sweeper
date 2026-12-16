using App.Gameplay.Config;
using NUnit.Framework;

namespace App.Tests.Config
{
    [TestFixture]
    public class GameConfigTests
    {
        [Test]
        public void OverridesReplaceOnlyWhatTheyMention()
        {
            var defaults = new GameConfig { MaxHearts = 4 };
            defaults.Ads.BannerFromLevel = 7;

            GameConfig config = defaults.WithOverrides(@"{ ""Ads"": { ""InterstitialFromLevel"": 2 }, ""Unknown"": 1 }");

            Assert.That(config.Ads.InterstitialFromLevel, Is.EqualTo(2));
            Assert.That(config.Ads.BannerFromLevel, Is.EqualTo(7), "A neighbour inside the same group was lost.");
            Assert.That(config.Ads.InterstitialCooldown, Is.EqualTo(90f));
            Assert.That(config.MaxHearts, Is.EqualTo(4));
        }

        [Test]
        public void OverridesLeaveTheDefaultsAlone()
        {
            var defaults = new GameConfig();

            defaults.WithOverrides(@"{ ""MaxHearts"": 9, ""Revive"": { ""Hearts"": 9 } }");

            Assert.That(defaults.MaxHearts, Is.EqualTo(3));
            Assert.That(defaults.Revive.Hearts, Is.EqualTo(1));
        }
    }
}
