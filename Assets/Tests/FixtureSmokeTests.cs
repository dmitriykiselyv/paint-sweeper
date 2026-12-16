using App.Services.Audio.Signals;
using NUnit.Framework;
using Zenject;

namespace App.Tests
{
    /// <summary>Proves that <see cref="ServiceTestFixture"/> hands back a real <see cref="SignalBus"/> a test can assert against.</summary>
    [TestFixture]
    public class FixtureSmokeTests : ServiceTestFixture
    {
        protected override void DeclareSignals()
        {
            Container.DeclareSignal<SoundSignal>().OptionalSubscriber();
        }

        [Test]
        public void TheFixtureProvidesASignalBusThatDeliversThePayload()
        {
            var fired = Capture<SoundSignal>();

            Bus.Fire(new SoundSignal { Volume = 0.5f });

            Assert.That(fired, Has.Count.EqualTo(1), "The bus delivered nothing.");
            Assert.That(fired[0].Volume, Is.EqualTo(0.5f).Within(0.0001f),
                "A signal must arrive with the payload it was fired with.");
        }
    }
}
