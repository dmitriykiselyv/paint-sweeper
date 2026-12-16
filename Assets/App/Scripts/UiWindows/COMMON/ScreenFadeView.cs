using System;
using Core.UiScenario;
using Core.UiScenario.Interface;
using DG.Tweening;
using UnityEngine;

namespace App.UI.Common
{
    /// <summary>A full-screen window that fades in and out. It takes taps only while it is fully open or opening.</summary>
    public abstract class ScreenFadeView<TPresenter> : Presenter.View<TPresenter>, IWindowTransition
        where TPresenter : Presenter, new()
    {
        [Header("Fade")]
        [SerializeField] private CanvasGroup _group;
        [SerializeField] private float _openTime = .3f;
        [SerializeField] private float _closeTime = .2f;

        private Tween _fade;

        public bool IsTransitioning => _fade != null && _fade.IsActive() && _fade.IsPlaying();
        public bool IsClosing { get; private set; }
        public bool IsOpened => !IsClosing && !IsTransitioning;

        public void PlayOpenTransition(Action onComplete = null)
        {
            IsClosing = false;
            _group.alpha = 0f;
            _group.blocksRaycasts = true;
            Fade(1f, _openTime, onComplete);
        }

        public void PlayCloseTransition(Action onComplete)
        {
            if (IsClosing)
                return;

            IsClosing = true;
            _group.blocksRaycasts = false;
            Fade(0f, _closeTime, onComplete);
        }

        private void OnDestroy() => _fade?.Kill();

        private void Fade(float alpha, float duration, Action onComplete)
        {
            _fade?.Kill();
            _fade = _group.DOFade(alpha, duration).OnComplete(() => onComplete?.Invoke());
        }
    }
}
