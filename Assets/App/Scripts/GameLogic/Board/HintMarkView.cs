using App.Utils;
using DG.Tweening;
using UnityEngine;

namespace App.Gameplay.Board
{
    /// <summary>One mark of a hint on a cell. How it moves depends on what it says.</summary>
    public class HintMarkView : MonoBehaviour
    {
        private enum Motion
        {
            None,

            /// <summary>The colour on a cell to paint.</summary>
            Pulse,

            /// <summary>The outline of a number.</summary>
            Breathe,

            /// <summary>A check mark jumps out once.</summary>
            Pop,
        }

        private const float PulseAlpha = .35f;
        private const float PulseFullAlpha = .9f;
        private const float PulseScale = .9f;
        private const float PopTime = .3f;

        [SerializeField] private Motion _motion;

        [Tooltip("Takes the colour of the mark and does the moving.")]
        [SerializeField] private SpriteRenderer _main;

        [Tooltip("Breathe only: how much larger the outline gets.")]
        [SerializeField] private float _breatheScale = 1.06f;

        private Vector3 _restScale;
        private Sequence _sequence;

        private void Awake() => _restScale = _main.transform.localScale;
        private void OnDestroy() => _sequence?.Kill();

        /// <param name="beat">Length of one beat of an endless motion.</param>
        public void Show(Vector2 position, Color color, float beat)
        {
            gameObject.SetActive(true);
            transform.localPosition = position;
            _main.color = color;
            Play(beat);
        }

        public void Hide()
        {
            _sequence?.Kill();
            gameObject.SetActive(false);
        }

        private void Play(float beat)
        {
            _sequence?.Kill();
            transform.localScale = Vector3.one;
            Transform main = _main.transform;
            main.localScale = _restScale;
            switch (_motion)
            {
                case Motion.Pulse:
                    main.localScale = _restScale * PulseScale;
                    _main.color = new Color(_main.color.r, _main.color.g, _main.color.b, PulseAlpha);
                    _sequence = DOTween.Sequence()
                        .Append(main.DOScale(_restScale, beat * .5f).SetEase(Ease.InOutSine))
                        .Join(_main.DOFade(PulseFullAlpha, beat * .5f).SetEase(Ease.InOutSine))
                        .SetLoops(-1, LoopType.Yoyo);
                    break;
                case Motion.Breathe:
                    _sequence = DOTween.Sequence()
                        .Append(main.DOScale(_restScale * _breatheScale, beat * .5f).SetEase(Ease.InOutSine))
                        .SetLoops(-1, LoopType.Yoyo);
                    break;
                case Motion.Pop:
                    transform.localScale = Vector3.zero;
                    _sequence = DOTween.Sequence().Append(transform.DOScale(1f, PopTime).SetEase(CubicBezier.Spring.AsEase));
                    break;
            }
        }
    }
}
