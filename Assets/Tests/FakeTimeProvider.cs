using App.Services.Clock;

namespace App.Tests
{
    internal class FakeTimeProvider : ITimeProvider
    {
        public double Now { get; set; } = 1000;
    }
}
