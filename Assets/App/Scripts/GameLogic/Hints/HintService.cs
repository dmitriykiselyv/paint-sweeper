using System;
using System.Threading;
using App.Core.Board;
using App.Core.Hints;
using App.Gameplay.Config;
using App.Gameplay.Hints.Signals;
using App.Gameplay.Level;
using App.Gameplay.Level.Signals;
using App.Gateways.User;
using App.Services.Ads;
using Cysharp.Threading.Tasks;
using Zenject;

namespace App.Gameplay.Hints
{
    public class HintService : IHintService, IInitializable, IDisposable
    {
        private readonly ILevelSessionService _session;
        private readonly IUserGateway _gateway;
        private readonly IAdsService _ads;
        private readonly IGameConfigProvider _config;
        private readonly SignalBus _signalBus;
        private readonly CancellationTokenSource _lifetime = new CancellationTokenSource();

        private bool _isBusy;

        public HintService(ILevelSessionService session, IUserGateway gateway, IAdsService ads, IGameConfigProvider config,
            SignalBus signalBus)
        {
            _session = session;
            _gateway = gateway;
            _ads = ads;
            _config = config;
            _signalBus = signalBus;
        }

        public Hint Current { get; private set; }

        public int HintsLeft => _gateway.Profile.HintsLeft == UserProfile.HintsUntouched
            ? _config.Config.Hints.StartCount
            : _gateway.Profile.HintsLeft;

        public void Initialize()
        {
            _signalBus.Subscribe<LevelStartedSignal>(Close);
            _signalBus.Subscribe<CellPaintedSignal>(HandlePainted);
        }

        public void Dispose()
        {
            _signalBus.TryUnsubscribe<LevelStartedSignal>(Close);
            _signalBus.TryUnsubscribe<CellPaintedSignal>(HandlePainted);
            _lifetime.Cancel();
            _lifetime.Dispose();
        }

        public async UniTask<HintRequestResult> RequestAsync()
        {
            if (_isBusy || !_session.IsPlaying || _session.Entry.IsTutorial)
                return HintRequestResult.Ignored;

            if (Current != null)
            {
                _signalBus.Fire(new HintShownSignal { IsRepeated = true });
                return HintRequestResult.Shown;
            }

            // Looked for before the ad: nobody should watch one and get nothing.
            BoardState board = _session.Board;
            Hint hint = HintProcessor.FindHint(board);
            if (hint == null)
                return HintRequestResult.NoMove;

            if (HintsLeft <= 0)
            {
                RewardedResult ad = await EarnAsync();
                if (ad != RewardedResult.Granted)
                    return ad == RewardedResult.NotReady ? HintRequestResult.AdNotReady : HintRequestResult.AdSkipped;

                // The earned hint stays with the player for the next time.
                if (!_session.IsPlaying || _session.Board != board)
                    return HintRequestResult.Ignored;
            }

            SetHintsLeft(HintsLeft - 1);
            Current = hint;

            // Right away, so the player only has to hold the cell.
            _session.SelectColor(hint.Color);
            _signalBus.Fire(new HintShownSignal());
            return HintRequestResult.Shown;
        }

        private async UniTask<RewardedResult> EarnAsync()
        {
            _isBusy = true;
            try
            {
                RewardedResult result = await _ads.ShowRewardedAsync(AdPlacement.Hint, _lifetime.Token);
                if (result == RewardedResult.Granted)
                    SetHintsLeft(HintsLeft + _config.Config.Hints.RewardCount);
                return result;
            }
            finally
            {
                _isBusy = false;
            }
        }

        private void SetHintsLeft(int count)
        {
            _gateway.Profile.HintsLeft = count;
            _gateway.Save();
            _signalBus.Fire(new HintCountChangedSignal { Count = count });
        }

        private void HandlePainted()
        {
            if (Current == null)
                return;

            foreach (int cell in Current.Cells)
            {
                if (!_session.Board.IsEmpty(cell))
                    continue;

                _signalBus.Fire(new HintProgressedSignal());
                return;
            }

            Close();
        }

        private void Close()
        {
            if (Current == null)
                return;

            Current = null;
            _signalBus.Fire(new HintClosedSignal());
        }
    }
}
