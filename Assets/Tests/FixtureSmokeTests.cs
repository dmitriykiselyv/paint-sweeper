using App.Services.Audio.Signals;
using NUnit.Framework;
using Zenject;

namespace App.Tests
{
    /// <summary>
    /// This tests no game logic, because a fresh project has none. It proves the test assembly
    /// itself is wired: that it compiles, that it can see the App assembly and Zenject, and that
    /// <see cref="ServiceTestFixture"/> hands back a real <see cref="SignalBus"/> a test can
    /// assert against.
    /// <para>
    /// Delete it once the first real test exists. Until then it is what makes the Test Runner
    /// show a green result rather than "no tests found" - which looks exactly like a broken setup
    /// and gives no way to tell the two apart.
    /// </para>
    /// <para>
    /// What gets a test in a real game is a studio decision, not a coverage target: only code
    /// where a bug costs money or breaks progress. See rules/architecture.md, section Tests.
    /// </para>
    /// </summary>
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
