using App.Utils;
using NUnit.Framework;

namespace App.Tests.Utils
{
    [TestFixture]
    public class CubicBezierTests
    {
        // Reference values of the CSS "ease" curve.
        [TestCase(0f, 0f)]
        [TestCase(.25f, .4085f)]
        [TestCase(.5f, .8024f)]
        [TestCase(.75f, .9604f)]
        [TestCase(1f, 1f)]
        public void EaseMatchesCss(float progress, float expected) =>
            Assert.That(CubicBezier.Ease.Evaluate(progress), Is.EqualTo(expected).Within(.001f));

        [Test]
        public void SpringGoesPastTheEndAndComesBack()
        {
            Assert.That(CubicBezier.Spring.Evaluate(.6f), Is.GreaterThan(1.05f));
            Assert.That(CubicBezier.Spring.Evaluate(1f), Is.EqualTo(1f));
        }
    }
}
