using System.Collections.Generic;
using NUnit.Framework;
using Zenject;

namespace App.Tests
{
    /// <summary>
    /// Shared setup for testing a service directly, without a Zenject runtime.
    /// <para>
    /// <see cref="SignalBus"/> cannot be faked: Zenject exposes it as a concrete
    /// class with non-virtual methods, so there is nothing to override. A throwaway
    /// <see cref="DiContainer"/> gives the real thing instead, which is also the
    /// better outcome for a test - it exercises the same wiring the game uses, and
    /// it lets a test assert that a signal was actually fired rather than assuming.
    /// </para>
    /// <para>
    /// The cost is that this assembly references Zenject. The alternative - a narrow
    /// IXxxEvents seam that services depend on instead of SignalBus - keeps tests
    /// Zenject-free but adds an abstraction to production code that exists only for
    /// tests. This project uses the container.
    /// </para>
    /// </summary>
    public abstract class ServiceTestFixture
    {
        protected DiContainer Container { get; private set; }
        protected SignalBus Bus { get; private set; }

        [SetUp]
        public void SetUpContainer()
        {
            Container = new DiContainer();
            SignalBusInstaller.Install(Container);
            DeclareSignals();
            Bus = Container.Resolve<SignalBus>();
        }

        [TearDown]
        public void TearDownContainer()
        {
            Container = null;
            Bus = null;
        }

        /// <summary>
        /// Declare every signal the service under test fires. Zenject throws on
        /// firing an undeclared signal, so a forgotten declaration surfaces as a
        /// test failure with a clear message rather than as silence.
        /// </summary>
        protected abstract void DeclareSignals();

        /// <summary>
        /// Start recording every signal of type <typeparamref name="T"/>. Call this
        /// before the code under test runs; the returned list fills as signals fire.
        /// </summary>
        protected List<T> Capture<T>()
        {
            var captured = new List<T>();
            Bus.Subscribe<T>(signal => captured.Add(signal));
            return captured;
        }
    }
}
