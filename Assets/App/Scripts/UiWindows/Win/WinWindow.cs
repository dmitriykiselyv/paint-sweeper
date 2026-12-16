using System;
using App.Gameplay.Config;
using App.Gameplay.Level;
using App.Services.Vibration;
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
            private readonly IVibrationManager _vibration;
            private readonly FeelConfigSO _feel;

            public Controller(WinView view, IWindowHandler windowHandler, ILevelFlowService flow, IVibrationManager vibration,
                FeelConfigSO feel) : base(view, windowHandler)
            {
                _flow = flow;
                _vibration = vibration;
                _feel = feel;
            }

            public override void Open(object openData, bool animate = true)
            {
                base.Open(openData, animate);
                var data = (WinOpenData)openData;
                ConcreteView.ShowArt(data.Art);
                ShowStreak(data);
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

            private void ShowStreak(WinOpenData data)
            {
                if (data.Streak <= 0)
                {
                    ConcreteView.HideStreak();
                    return;
                }

                int[] pattern = data.IsStreakMilestone ? _feel.Haptics.StreakMilestone : _feel.Haptics.Streak;
                ConcreteView.PlayStreak(data.Streak, data.IsStreakMilestone, _feel.Streak, () => _vibration.Vibrate(pattern));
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
