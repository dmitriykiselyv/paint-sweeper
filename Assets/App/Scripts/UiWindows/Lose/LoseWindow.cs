using System;
using App.Gameplay.Level;
using App.Services.Ads;
using App.UI.Toast;
using Core.EventAggregator;
using Core.UiScenario;
using Core.UiScenario.Interface;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace App.UI.Lose
{
    public class LoseWindow : Presenter
    {
        protected override void InstallBindings()
        {
            BindController<Controller>()
                .BindEvent<BtnClick>();
        }

        public class BtnClick : EventHub<BtnClick, Buttons>
        {
        }

        public enum Buttons
        {
            Revive,
            Restart,
        }

        private class Controller : Controller<LoseView>, BtnClick.ISubscribed
        {
            private readonly ILevelFlowService _flow;
            private readonly IToastView _toast;

            public Controller(LoseView view, IWindowHandler windowHandler, ILevelFlowService flow, IToastView toast)
                : base(view, windowHandler)
            {
                _flow = flow;
                _toast = toast;
            }

            public override void Open(object openData, bool animate = true)
            {
                base.Open(openData, animate);
                var data = (LoseOpenData)openData;
                ConcreteView.Show(data.IsReviveFree, Mathf.FloorToInt(data.Progress * 100f), data.Streak);
                ConcreteView.PlayOpenTransition();
            }

            public void OnEvent(Buttons value)
            {
                if (ConcreteView.IsClosing)
                    return;

                switch (value)
                {
                    case Buttons.Revive:
                        ReviveAsync().Forget();
                        break;
                    case Buttons.Restart:
                        RestartAsync().Forget();
                        break;
                    default:
                        throw new ArgumentOutOfRangeException(nameof(value), value, null);
                }
            }

            /// <summary>
            /// The window stays until the life is really there. The prototype hides it first, and when the ad is not ready
            /// the player is left on a board that takes no moves.
            /// </summary>
            private async UniTask ReviveAsync()
            {
                RewardedResult? result = await _flow.ReviveAsync();
                if (result == RewardedResult.Granted)
                    ConcreteView.PlayCloseTransition(Close);
                else if (result == RewardedResult.NotReady)
                    _toast.Show("Ad is not ready — try again later");
            }

            private async UniTask RestartAsync()
            {
                if (await _flow.RestartAsync())
                    ConcreteView.PlayCloseTransition(Close);
            }
        }
    }
}
