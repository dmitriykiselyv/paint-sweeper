using System;
using Core.EventAggregator;
using Core.UiScenario;
using Core.UiScenario.Interface;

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
            Restart,
        }

        private class Controller : Controller<LoseView>, BtnClick.ISubscribed
        {
            public Controller(LoseView view, IWindowHandler windowHandler)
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
                    case Buttons.Restart:
                        HandleRestart();
                        break;
                    default:
                        throw new ArgumentOutOfRangeException(nameof(value), value, null);
                }
            }

            private void HandleRestart()
            {
                // TODO: restart the level - inject a SignalBus and fire, or call a gameplay
                // controller. Keep CloseWithAnim() last: the close is guarded, and a guard that
                // returns early after the restart already ran leaves this popup over a fresh level.
                CloseWithAnim();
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
