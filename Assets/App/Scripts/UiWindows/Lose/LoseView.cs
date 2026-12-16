using System;
using App.UI.Common;
using Core.EventAggregator.Interface;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace App.UI.Lose
{
    public class LoseView : ScreenFadeView<LoseWindow>, IPublisher<LoseWindow.BtnClick>
    {
        [Header("Content")]
        [SerializeField] private LosePictureView _picture;
        [SerializeField] private PaintDripsView _drips;
        [SerializeField] private TMP_Text _message;
        [SerializeField] private GameObject _streak;
        [SerializeField] private TMP_Text _streakLabel;
        [SerializeField] private TMP_Text _reviveLabel;
        [SerializeField] private GameObject _adTag;

        [Header("Buttons")]
        [SerializeField] private Button _reviveButton;
        [SerializeField] private Button _restartButton;

        public Func<LoseWindow.BtnClick> Event1 { get; set; }

        public override void Initialize()
        {
            Binder.Bind(this);

            _reviveButton.onClick.AddListener(() => Event1().Publish(LoseWindow.Buttons.Revive));
            _restartButton.onClick.AddListener(() => Event1().Publish(LoseWindow.Buttons.Restart));
        }

        public void Show(LoseOpenData data)
        {
            _picture.Play(data.Board, data.Palette, data.Progress);
            _drips.Play();

            bool hasStreak = data.Streak > 0;
            _streak.SetActive(hasStreak);
            if (hasStreak)
                _streakLabel.SetText("Your win streak of {0} will burn!", data.Streak);
            _message.text = hasStreak
                ? "Out of lives. A revive keeps your streak and progress, a restart burns the streak."
                : "Out of lives. Revive and finish the picture — your progress stays.";
            _reviveLabel.text = data.IsReviveFree ? "Revive for free" : $"Revive {LivesText.Gain(data.ReviveHearts)}";
            _adTag.SetActive(!data.IsReviveFree);
        }
    }
}
