using System;
using App.Gameplay.Board;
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
            private readonly IBoardView _board;
            private readonly IBoardCameraController _camera;
            private readonly IVibrationManager _vibration;
            private readonly FeelConfigSO _feel;

            public Controller(WinView view, IWindowHandler windowHandler, ILevelFlowService flow, IBoardView board,
                IBoardCameraController camera, IVibrationManager vibration, FeelConfigSO feel) : base(view, windowHandler)
            {
                _flow = flow;
                _board = board;
                _camera = camera;
                _vibration = vibration;
                _feel = feel;
            }

            public override void Open(object openData, bool animate = true)
            {
                base.Open(openData, animate);
                var data = (WinOpenData)openData;
                ConcreteView.Show(data);
                ShowStreak(data);

                // The copy in the window takes the place of the board and flies on from there.
                ConcreteView.PlayCelebration(_camera.BoardOnScreen, _feel.Win);
                _board.Hide();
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
