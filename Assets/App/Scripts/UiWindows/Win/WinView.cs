using System;
using App.Gameplay.Config;
using App.UI.Common;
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

        [Header("Content")]
        [SerializeField] private WinPictureView _picture;
        [SerializeField] private JumpingTextView _title;
        [SerializeField] private StreakCounterView _streak;

        [Header("Decoration")]
        [SerializeField] private ConfettiView _confetti;
        [SerializeField] private Transform _rays;

        [Tooltip("A strip of light that runs over the button. Its rest place is to the left of it.")]
        [SerializeField] private RectTransform _shine;

        [Header("Buttons")]
        [SerializeField] private Button _nextButton;

        private float _shineFrom;
        private Tween _raysTurn;
        private Sequence _shineRun;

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
            _confetti.Stop();
        }

        public void Show(WinOpenData data) => _picture.Show(data.Board, data.Palette, data.Art, data.PictureName);

        /// <param name="boardOnScreen">Where the board is at this moment, in pixels.</param>
        public void PlayCelebration(Rect boardOnScreen, FeelConfigSO.WinFeel feel)
        {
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
        }

        public void HideStreak() => _streak.Hide();

        public void PlayStreak(int streak, bool isMilestone, FeelConfigSO.StreakFeel feel, Action onCount) =>
            _streak.Play(streak, isMilestone, feel.CountDelay, feel.CountTime, feel.MilestoneTime, onCount);
    }
}
