using App.Utils;
using DG.Tweening;
using UnityEngine;

namespace App.UI.Lose
{
    /// <summary>Pale paint runs down from the upper edge of the screen.</summary>
    public class PaintDripsView : MonoBehaviour
    {
        private static readonly CubicBezier RunEase = new CubicBezier(.6f, 0f, .4f, 1f);

        [Tooltip("Hang from the upper edge, the rounded end down.")]
        [SerializeField] private RectTransform[] _drips;

        [SerializeField] private Vector2 _width = new Vector2(18f, 48f);
        [SerializeField] private Vector2 _length = new Vector2(60f, 210f);
        [SerializeField] private Vector2 _time = new Vector2(1.4f, 2.6f);
        [SerializeField] private float _maxDelay = .6f;

        private Sequence _motion;

        // A closed window goes back to its pool, so it is disabled and not destroyed.
        private void OnDisable() => _motion?.Kill();

        public void Play()
        {
            _motion?.Kill();
            _motion = DOTween.Sequence();
            foreach (RectTransform drip in _drips)
            {
                float width = Random.Range(_width.x, _width.y);
                drip.sizeDelta = new Vector2(width, 0f);
                _motion.Insert(Random.Range(0f, _maxDelay),
                    drip.DOSizeDelta(new Vector2(width, Random.Range(_length.x, _length.y)), Random.Range(_time.x, _time.y))
                        .SetEase(RunEase.AsEase));
            }
        }
    }
}
