using DG.Tweening;

namespace App.Utils
{
    /// <summary>
    /// A CSS <c>cubic-bezier(x1, y1, x2, y2)</c> curve. The prototype describes its motion with these, so taking the same
    /// numbers gives the same motion instead of the closest DOTween ease.
    /// </summary>
    public sealed class CubicBezier
    {
        public static readonly CubicBezier Ease = new CubicBezier(.25f, .1f, .25f, 1f);
        public static readonly CubicBezier EaseOut = new CubicBezier(0f, 0f, .58f, 1f);

        /// <summary>Overshoots and comes back: how tiles, numbers and hearts land in the prototype.</summary>
        public static readonly CubicBezier Spring = new CubicBezier(.34f, 1.56f, .64f, 1f);

        private const int SearchSteps = 16;

        private readonly float _x1;
        private readonly float _y1;
        private readonly float _x2;
        private readonly float _y2;

        public CubicBezier(float x1, float y1, float x2, float y2)
        {
            _x1 = x1;
            _y1 = y1;
            _x2 = x2;
            _y2 = y2;
            AsEase = (time, duration, _, _) => duration <= 0f ? 1f : Evaluate(time / duration);
        }

        /// <summary>For <c>SetEase</c>. Kept in a field, so a tween does not allocate a delegate.</summary>
        public EaseFunction AsEase { get; }

        public float Evaluate(float progress)
        {
            if (progress <= 0f)
                return 0f;
            if (progress >= 1f)
                return 1f;

            // x(t) only grows, so halving always finds the t that gives this progress.
            float low = 0f;
            float high = 1f;
            float t = progress;
            for (int i = 0; i < SearchSteps; i++)
            {
                if (Point(t, _x1, _x2) < progress)
                    low = t;
                else
                    high = t;
                t = (low + high) * .5f;
            }

            return Point(t, _y1, _y2);
        }

        private static float Point(float t, float a, float b)
        {
            float rest = 1f - t;
            return 3f * rest * rest * t * a + 3f * rest * t * t * b + t * t * t;
        }
    }
}
