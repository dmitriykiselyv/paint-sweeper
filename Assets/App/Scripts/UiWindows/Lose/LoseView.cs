using System;
using App.UI.Common;
using Core.EventAggregator.Interface;
using UnityEngine;
using UnityEngine.UI;

namespace App.UI.Lose
{
    public class LoseView : PopupScaleView<LoseWindow>, IPublisher<LoseWindow.BtnClick>
    {
        [Header("Buttons")]
        [SerializeField] private Button _restartButton;

        public Func<LoseWindow.BtnClick> Event1 { get; set; }

        public override void Initialize()
        {
            Binder.Bind(this);

            _restartButton.onClick.AddListener(() => Event1().Publish(LoseWindow.Buttons.Restart));
        }
    }
}
