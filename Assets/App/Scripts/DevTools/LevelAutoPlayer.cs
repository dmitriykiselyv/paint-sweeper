#if UNITY_EDITOR || DEVELOPMENT_BUILD || DEBUG_MENU
using System;
using System.Threading;
using App.Core.Solving;
using App.Gameplay.Level;
using App.UI.AdStub;
using App.UI.Win;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace App.DevTools
{
    /// <summary>
    /// Plays all the levels in a row the way a player does: moves found by the solver, the win screen, its button, ads. It
    /// takes the first error in the log for a failure and stops. Tutorial levels are painted past their steps: that the
    /// steps lead to the end is checked by <c>TutorialServiceTests</c>.
    /// </summary>
    public class LevelAutoPlayer : IDisposable
    {
        private const int MovesPerFrame = 3;
        private const float Speed = 4f;
        private const float StepTimeout = 60f;

        private readonly ILevelSessionService _session;
        private readonly ILevelFlowService _flow;
        private readonly LevelCatalogSO _catalog;

        private CancellationTokenSource _run;
        private string _firstError;

        public LevelAutoPlayer(ILevelSessionService session, ILevelFlowService flow, LevelCatalogSO catalog)
        {
            _session = session;
            _flow = flow;
            _catalog = catalog;
        }

        public bool IsRunning => _run != null;
        public string Status { get; private set; } = "Auto-play has not run yet";

        public void Dispose() => Stop();

        public void Start() => RunAsync().Forget();

        public void Stop()
        {
            _run?.Cancel();
            _run?.Dispose();
            _run = null;
        }

        private async UniTask RunAsync()
        {
            Stop();
            _run = new CancellationTokenSource();
            CancellationToken token = _run.Token;
            float startedAt = Time.realtimeSinceStartup;
            _firstError = null;
            Application.logMessageReceived += HandleLog;
            Time.timeScale = Speed;
            try
            {
                _flow.OpenLevel(0);
                for (int i = 0; i < _catalog.Levels.Count; i++)
                {
                    Status = $"Auto-play: level {i + 1} of {_catalog.Levels.Count}";
                    await PlayLevelAsync(i, token);
                }

                Status = $"Auto-play: all {_catalog.Levels.Count} levels won in {Time.realtimeSinceStartup - startedAt:F0} s";
                Debug.Log($"[AutoPlay] {Status}");
            }
            catch (OperationCanceledException)
            {
                Status = "Auto-play was stopped";
            }
            catch (InvalidOperationException e)
            {
                Status = $"Auto-play failed on level {_session.LevelNumber}: {e.Message}";
                Debug.LogWarning($"[AutoPlay] {Status}");
            }
            finally
            {
                Time.timeScale = 1f;
                Application.logMessageReceived -= HandleLog;
                if (_run != null && _run.Token == token)
                    Stop();
            }
        }

        private async UniTask PlayLevelAsync(int index, CancellationToken token)
        {
            await WaitAsync(() => _session.LevelIndex == index && _session.IsPlaying, "the level did not start", token);
            int hearts = _session.Hearts;
            while (!_session.Board.IsSolved)
            {
                for (int i = 0; i < MovesPerFrame && !_session.Board.IsSolved; i++)
                    MakeMove();
                await UniTask.NextFrame(token);
            }

            if (_session.Hearts != hearts)
                throw new InvalidOperationException("the solver has made a mistake.");

            WinView win = null;
            await WaitAsync(() => (win = Object.FindFirstObjectByType<WinView>()) != null && win.IsOpened, "the win screen did not open", token);
            win.GetComponentInChildren<Button>().onClick.Invoke();
            await WaitAsync(() => _session.IsPlaying && Object.FindFirstObjectByType<WinView>() == null, "the next level did not open", token);
        }

        private void MakeMove()
        {
            SolverStep move = LogicSolver.FindMove(_session.Board) ?? throw new InvalidOperationException("the solver sees no move.");
            _session.SelectColor(move.Color);
            _session.Paint(move.Cell);
        }

        private async UniTask WaitAsync(Func<bool> isDone, string problem, CancellationToken token)
        {
            float startedAt = Time.realtimeSinceStartup;
            while (!isDone())
            {
                if (_firstError != null)
                    throw new InvalidOperationException(_firstError);
                if (Time.realtimeSinceStartup - startedAt > StepTimeout)
                    throw new InvalidOperationException(problem);

                CloseAd();
                await UniTask.NextFrame(token);
            }
        }

        private static void CloseAd()
        {
            foreach (Button button in Object.FindFirstObjectByType<AdStubView>().GetComponentsInChildren<Button>())
            {
                if (button.interactable)
                    button.onClick.Invoke();
            }
        }

        private void HandleLog(string message, string stackTrace, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
                _firstError ??= message;
        }
    }
}
#endif
