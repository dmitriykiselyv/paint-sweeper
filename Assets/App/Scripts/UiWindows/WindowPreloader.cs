using System;
using System.Threading;
using App.Modules.UIScenarioSystem.UiScenario.Concrete;
using Core.UiScenario;
using Core.UiScenario.Interface;
using Cysharp.Threading.Tasks;
using UnityEngine;
using Zenject;

namespace App.UI
{
    /// <summary>
    /// Creates and draws the result windows once at the start. Otherwise the first win stops for 50-80 ms right when the board
    /// begins its flight (measured on a Pixel 6a, release build).
    /// </summary>
    public class WindowPreloader : IInitializable, IDisposable
    {
        // Not zero: an invisible canvas is not drawn, and it is the first drawing that takes long.
        private const float WarmUpAlpha = .01f;
        private const int WarmUpFrames = 3;

        private static readonly WindowType[] Windows = { WindowType.Win, WindowType.Lose };

        private readonly WindowBuilder _builder;
        private readonly CancellationTokenSource _lifetime = new CancellationTokenSource();

        public WindowPreloader(WindowBuilder builder)
        {
            _builder = builder;
        }

        public void Initialize()
        {
            foreach (WindowType window in Windows)
                WarmUpAsync(window, _lifetime.Token).Forget();
        }

        public void Dispose()
        {
            _lifetime.Cancel();
            _lifetime.Dispose();
        }

        private async UniTask WarmUpAsync(WindowType window, CancellationToken token)
        {
            IWindowController controller = _builder.Preload(window);
            if (controller == null)
                return;

            GameObject canvas = controller.View.Canvas.gameObject;
            var group = canvas.GetComponentInChildren<CanvasGroup>();
            group.alpha = WarmUpAlpha;
            group.blocksRaycasts = false;
            await UniTask.DelayFrame(WarmUpFrames, cancellationToken: token);

            // Opened in the meantime: the save can lead straight to the lose screen.
            if (!group.blocksRaycasts)
                canvas.SetActive(false);
        }
    }
}
