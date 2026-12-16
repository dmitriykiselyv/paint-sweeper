using System;
using App.Gameplay.Level;
using Core.EventAggregator;
using Core.UiScenario;
using Core.UiScenario.Interface;
using Cysharp.Threading.Tasks;

namespace App.UI.Win
{
    public class WinWindow : Presenter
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
            Next,
        }

        private class Controller : Controller<WinView>, BtnClick.ISubscribed
        {
            private readonly ILevelFlowService _flow;

            public Controller(WinView view, IWindowHandler windowHandler, ILevelFlowService flow)
                : base(view, windowHandler)
            {
                _flow = flow;
            }

            public override void Open(object openData, bool animate = true)
            {
                base.Open(openData, animate);
                ConcreteView.ShowArt(((WinOpenData)openData).Art);
                ConcreteView.PlayOpenTransition();
            }

            public void OnEvent(Buttons value)
            {
                switch (value)
                {
                    case Buttons.Next:
                        GoToNextLevelAsync().Forget();
                        break;
                    default:
                        throw new ArgumentOutOfRangeException(nameof(value), value, null);
                }
            }

            private async UniTask GoToNextLevelAsync()
            {
                if (ConcreteView.IsClosing)
                    return;

                // The next level is ready under the window before the window fades out.
                if (await _flow.GoToNextLevelAsync())
                    ConcreteView.PlayCloseTransition(Close);
            }
        }
    }
}
