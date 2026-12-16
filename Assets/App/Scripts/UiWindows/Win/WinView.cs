using System;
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
    }
}
