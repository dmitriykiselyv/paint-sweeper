using System;
using Core.EventAggregator;
using Core.UiScenario;
using Core.UiScenario.Interface;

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
            Continue,
        }

        private class Controller : Controller<WinView>, BtnClick.ISubscribed
        {
            public Controller(WinView view, IWindowHandler windowHandler)
                : base(view, windowHandler)
            {
            }

            public override void Open(object openData, bool animate = true)
            {
                base.Open(openData, animate);
                (ConcreteView as IWindowTransition)?.PlayOpenTransition();
            }

            public void OnEvent(Buttons value)
            {
                switch (value)
                {
                    case Buttons.Continue:
                        CloseWithAnim();
                        break;
                    default:
                        throw new ArgumentOutOfRangeException(nameof(value), value, null);
                }
            }

            private void CloseWithAnim()
            {
                var transition = ConcreteView as IWindowTransition;
                if (transition.IsClosing) return;
                transition?.PlayCloseTransition(Close);
            }
        }
    }
}
