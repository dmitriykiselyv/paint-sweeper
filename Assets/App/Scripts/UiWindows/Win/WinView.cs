using System;
using App.Gameplay.Config;
using App.UI.Common;
using App.Utils;
using Core.EventAggregator.Interface;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace App.UI.Win
{
    public class WinView : ScreenFadeView<WinWindow>, IPublisher<WinWindow.BtnClick>
    {
        private const float RaysTurnTime = 22f;
        private const float ShineTime = 1.1f;
        private const float ShinePause = 2.1f;
        private const float ButtonDelay = .45f;
        private const float ButtonTime = .45f;
        private const float HaloDelay = 1.2f;
        private const float HaloTime = 1.7f;
        private const float HaloPause = .7f;
        private const float HaloAlpha = .45f;
        private const float HaloWidth = 14f;

        [Header("Content")]
        [SerializeField] private WinPictureView _picture;
        [SerializeField] private JumpingTextView _title;
        [SerializeField] private StreakCounterView _streak;

        [Tooltip("Stacks the parts of the window: the picture has a different size on every level.")]
        [SerializeField] private RectTransform _layout;

        [Header("Decoration")]
        [SerializeField] private ConfettiView _confetti;
        [SerializeField] private Transform _rays;

        [Tooltip("A strip of light that runs over the button. Its rest place is to the left of it.")]
        [SerializeField] private RectTransform _shine;

        [Header("Buttons")]
        [SerializeField] private Button _nextButton;
        [SerializeField] private CanvasGroup _nextButtonGroup;

        [Tooltip("Under the button and as large as it. Spreads around it and fades.")]
        [SerializeField] private Image _halo;

        private float _shineFrom;
        private Tween _raysTurn;
        private Sequence _shineRun;
        private Sequence _haloBeat;
        private Sequence _buttonEntrance;

        public Func<WinWindow.BtnClick> Event1 { get; set; }

        public override void Initialize()
        {
            Binder.Bind(this);

            _shineFrom = _shine.anchoredPosition.x;
            _nextButton.onClick.AddListener(() => Event1().Publish(WinWindow.Buttons.Next));
        }

        private void OnDisable()
        {
            _raysTurn?.Kill();
            _shineRun?.Kill();
            _haloBeat?.Kill();
            _buttonEntrance?.Kill();
            _confetti.Stop();
        }

        public void Show(WinOpenData data) => _picture.Show(data.Board, data.Palette, data.Art, data.PictureName);

        /// <param name="boardOnScreen">Where the board is at this moment, in pixels.</param>
        public void PlayCelebration(Rect boardOnScreen, FeelConfigSO.WinFeel feel)
        {
            // The flight needs to know where the picture will be.
            LayoutRebuilder.ForceRebuildLayoutImmediate(_layout);

            // In the prototype the rays have a fixed height on the screen and come out from under the edge of the picture.
            _rays.position = _picture.transform.position;
            _picture.PlayFlight(boardOnScreen, feel);
            _title.Play(feel.TitleDelay);
            _confetti.Play(feel.ConfettiDelay);

            _raysTurn?.Kill();
            _raysTurn = _rays.DORotate(new Vector3(0f, 0f, -360f), RaysTurnTime, RotateMode.FastBeyond360).SetEase(Ease.Linear).SetLoops(-1);

            _shineRun?.Kill();
            _shine.anchoredPosition = new Vector2(_shineFrom, 0f);
            _shineRun = DOTween.Sequence()
                .AppendInterval(ShinePause)
                .Append(_shine.DOAnchorPosX(-_shineFrom, ShineTime).SetEase(Ease.InOutSine))
                .SetLoops(-1);
            PlayButton();
        }

        public void HideStreak() => _streak.Hide();

        public void PlayStreak(int streak, bool isMilestone, FeelConfigSO.StreakFeel feel, Action onCount) =>
            _streak.Play(streak, isMilestone, feel.CountDelay, feel.CountTime, feel.MilestoneTime, onCount);

        private void PlayButton()
        {
            _buttonEntrance?.Kill();
            _buttonEntrance = DOTween.Sequence()
                .Insert(ButtonDelay, _nextButtonGroup.DOFade(1f, ButtonTime).From(0f))
                .Insert(ButtonDelay, _nextButton.transform.DOScale(1f, ButtonTime).From(.85f).SetEase(CubicBezier.Spring.AsEase));

            RectTransform halo = _halo.rectTransform;
            halo.sizeDelta = Vector2.zero;
            _haloBeat?.Kill();
            _haloBeat = DOTween.Sequence()
                .Append(halo.DOSizeDelta(Vector2.one * (HaloWidth * 2f), HaloTime).From(Vector2.zero).SetEase(Ease.InOutSine))
                .Join(_halo.DOFade(0f, HaloTime).From(HaloAlpha).SetEase(Ease.InOutSine))
                .AppendInterval(HaloPause)
                .SetLoops(-1)
                .SetDelay(HaloDelay);
        }
    }
}
