using App.Core.Tutorial;
using App.Utils;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace App.UI.Tutorial
{
    /// <summary>
    /// Presses the way the player has to. A tap is short and leaves a ripple; under a hold a ring fills up, as it does in
    /// the cell itself, so the two are told apart without words.
    /// </summary>
    public class TutorialHandView : MonoBehaviour, ITutorialHandView
    {
        private const float FadeTime = .2f;
        private const float TapBeat = 1.1f;
        private const float HoldBeat = 1.7f;
        private const float LiftedScale = 1.12f;
        private const float RippleAlpha = .55f;

        private static readonly Vector2 LiftedOffset = new Vector2(9f, -11f);

        [SerializeField] private Camera _camera;
        [SerializeField] private CanvasGroup _group;

        [Tooltip("Its pivot is the tip of the finger.")]
        [SerializeField] private RectTransform _hand;

        [Tooltip("Filled around the finger while it holds.")]
        [SerializeField] private Image _ring;

        [SerializeField] private Image _ripple;

        private RectTransform _self;
        private Vector2 _boardPoint;
        private RectTransform _swatch;
        private bool _isHold;
        private Sequence _fade;
        private Sequence _press;

        private void Awake()
        {
            _self = (RectTransform)transform;
            _group.alpha = 0f;
        }

        private void OnDestroy()
        {
            _fade?.Kill();
            _press?.Kill();
        }

        private void LateUpdate()
        {
            if (_group.alpha > 0f)
                Follow();
        }

        public void PointAtBoard(Vector2 boardPoint, TutorialMove move, float delay = 0f)
        {
            bool isHold = move == TutorialMove.Paint;
            if (IsShown && _swatch == null && _boardPoint == boardPoint && _isHold == isHold)
                return;

            _swatch = null;
            _boardPoint = boardPoint;
            _isHold = isHold;
            Appear(delay);
        }

        public void PointAtSwatch(RectTransform swatch, float delay = 0f)
        {
            if (IsShown && _swatch == swatch)
                return;

            _swatch = swatch;
            _isHold = false;
            Appear(delay);
        }

        public void Hide()
        {
            if (!IsShown)
                return;

            IsShown = false;
            _fade?.Kill();
            _fade = DOTween.Sequence()
                .Append(_group.DOFade(0f, FadeTime))
                .OnComplete(() => _press?.Kill());
        }

        private bool IsShown { get; set; }

        private void Appear(float delay)
        {
            IsShown = true;
            _fade?.Kill();
            _press?.Kill();
            _group.alpha = 0f;
            Lift();
            Follow();
            _press = (_isHold ? CreateHold() : CreateTap()).SetLoops(-1).Pause();

            // SetDelay on a looped sequence would wait before every loop.
            _fade = DOTween.Sequence()
                .AppendInterval(delay)
                .AppendCallback(() => _press.Play())
                .Append(_group.DOFade(1f, FadeTime));
        }

        private Sequence CreateTap()
        {
            const float down = .22f;

            return DOTween.Sequence()
                .AppendInterval(.12f)
                .Append(_hand.DOAnchorPos(Vector2.zero, down).SetEase(Ease.InOutSine))
                .Join(_hand.DOScale(1f, down).SetEase(Ease.InOutSine))
                .AppendCallback(() => SetAlpha(_ripple, RippleAlpha))
                .Append(_ripple.transform.DOScale(1.5f, .45f).From(.5f).SetEase(CubicBezier.EaseOut.AsEase))
                .Join(_ripple.DOFade(0f, .45f))
                .Insert(.12f + down + .08f, _hand.DOAnchorPos(LiftedOffset, down).SetEase(Ease.InOutSine))
                .Join(_hand.DOScale(LiftedScale, down).SetEase(Ease.InOutSine))
                .AppendInterval(TapBeat - .12f - down - .45f);
        }

        private Sequence CreateHold()
        {
            const float down = .25f;
            const float hold = .8f;
            const float up = .25f;

            return DOTween.Sequence()
                .AppendInterval(.1f)
                .Append(_hand.DOAnchorPos(Vector2.zero, down).SetEase(Ease.InOutSine))
                .Join(_hand.DOScale(1f, down).SetEase(Ease.InOutSine))
                .AppendCallback(() => SetAlpha(_ring, 1f))
                .Append(_ring.DOFillAmount(1f, hold).From(0f).SetEase(Ease.Linear))
                .Append(_ring.DOFade(0f, up))
                .Join(_hand.DOAnchorPos(LiftedOffset, up).SetEase(Ease.InOutSine))
                .Join(_hand.DOScale(LiftedScale, up).SetEase(Ease.InOutSine))
                .AppendInterval(HoldBeat - .1f - down - hold - up);
        }

        private void Lift()
        {
            _hand.anchoredPosition = LiftedOffset;
            _hand.localScale = Vector3.one * LiftedScale;
            _ring.fillAmount = 0f;
            SetAlpha(_ring, 0f);
            SetAlpha(_ripple, 0f);
        }

        /// <summary>The canvas is a screen space overlay, so its world positions are screen pixels.</summary>
        private void Follow()
        {
            if (_swatch == null)
            {
                Vector3 screen = _camera.WorldToScreenPoint(_boardPoint);
                _self.position = new Vector3(screen.x, screen.y, 0f);
                return;
            }

            // Towards the corner, so the hand does not cover the colour it points at.
            Rect rect = _swatch.rect;
            _self.position = _swatch.TransformPoint(new Vector3(rect.xMin + rect.width * .7f, rect.yMin + rect.height * .35f));
        }

        private static void SetAlpha(Graphic part, float alpha)
        {
            Color color = part.color;
            color.a = alpha;
            part.color = color;
        }
    }
}
