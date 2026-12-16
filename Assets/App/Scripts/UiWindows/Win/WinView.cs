using System;
using App.Gameplay.Config;
using App.UI.Common;
using Core.EventAggregator.Interface;
using UnityEngine;
using UnityEngine.UI;

namespace App.UI.Win
{
    public class WinView : ScreenFadeView<WinWindow>, IPublisher<WinWindow.BtnClick>
    {
        [Header("Content")]
        [SerializeField] private Image _art;
        [SerializeField] private StreakCounterView _streak;

        [Header("Buttons")]
        [SerializeField] private Button _nextButton;

        public Func<WinWindow.BtnClick> Event1 { get; set; }

        public override void Initialize()
        {
            Binder.Bind(this);

            _nextButton.onClick.AddListener(() => Event1().Publish(WinWindow.Buttons.Next));
        }

        public void ShowArt(Sprite art)
        {
            _art.sprite = art;
            _art.gameObject.SetActive(art != null);
        }

        public void HideStreak() => _streak.Hide();

        public void PlayStreak(int streak, bool isMilestone, FeelConfigSO.StreakFeel feel, Action onCount) =>
            _streak.Play(streak, isMilestone, feel.CountDelay, feel.CountTime, feel.MilestoneTime, onCount);
    }
}
