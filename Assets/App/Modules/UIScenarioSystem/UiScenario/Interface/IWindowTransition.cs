using System;

namespace Core.UiScenario.Interface
{
    public interface IWindowTransition
    {
        bool IsTransitioning { get; }

        /// <summary>
        /// A close has been started and not finished. The guard a close button wants - unlike
        /// <see cref="IsTransitioning"/>, which is also true while the window is still opening, so a
        /// tap during the open would be swallowed and the window left on screen for good.
        /// </summary>
        bool IsClosing { get; }

        bool IsOpened { get; }
        void PlayOpenTransition(Action onComplete = null);
        void PlayCloseTransition(Action onComplete);
    }
}
