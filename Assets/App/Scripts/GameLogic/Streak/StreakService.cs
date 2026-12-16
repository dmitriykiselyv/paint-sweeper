using System;
using App.Gameplay.Config;
using App.Gameplay.Level;
using App.Gameplay.Level.Signals;
using App.Gateways.User;
using Zenject;

namespace App.Gameplay.Streak
{
    public class StreakService : IStreakService, IInitializable, IDisposable
    {
        private readonly IUserGateway _gateway;
        private readonly ILevelSessionService _session;
        private readonly IGameConfigProvider _config;
        private readonly SignalBus _signalBus;

        public StreakService(IUserGateway gateway, ILevelSessionService session, IGameConfigProvider config, SignalBus signalBus)
        {
            _gateway = gateway;
            _session = session;
            _config = config;
            _signalBus = signalBus;
        }

        public int Current => _gateway.Profile.WinStreak;
        public bool IsMilestone => Current > 0 && Current % Math.Max(1, _config.Config.Streak.MilestoneEvery) == 0;

        public void Initialize() => _signalBus.Subscribe<LevelCompletedSignal>(HandleCompleted);
        public void Dispose() => _signalBus.TryUnsubscribe<LevelCompletedSignal>(HandleCompleted);

        public void Burn() => Change(0);

        /// <summary>At the moment of the win and not on the Next button: closing the game on the win screen loses nothing.</summary>
        private void HandleCompleted()
        {
            if (!_session.Entry.IsTutorial)
                Change(Current + 1);
        }

        private void Change(int value)
        {
            int previous = Current;
            if (previous == value)
                return;

            _gateway.Profile.WinStreak = value;
            _gateway.Save();
            _signalBus.Fire(new StreakChangedSignal { Previous = previous, Current = value });
        }
    }
}
