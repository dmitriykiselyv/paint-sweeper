using System;
using App.UI.Common;
using Core.EventAggregator.Interface;
using UnityEngine;
using UnityEngine.UI;

namespace App.UI.Win
{
    public class WinView : PopupScaleView<WinWindow>, IPublisher<WinWindow.BtnClick>
    {
        [Header("Buttons")]
        [SerializeField] private Button _continueButton;

        public Func<WinWindow.BtnClick> Event1 { get; set; }

        public override void Initialize()
        {
            Binder.Bind(this);

            _continueButton.onClick.AddListener(() => Event1().Publish(WinWindow.Buttons.Continue));
        }
    }
}
