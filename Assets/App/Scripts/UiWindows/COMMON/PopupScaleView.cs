using System;
using Core.UiScenario;
using Core.UiScenario.Interface;
using DG.Tweening;
using UnityEngine;

namespace App.UI.Common
{
    public abstract class PopupScaleView<TPresenter> : Presenter.View<TPresenter>, IWindowTransition
        where TPresenter : Presenter, new()
    {
        [Header("Popup Animation")]
        [SerializeField] protected RectTransform _animatedRoot;
        [SerializeField] protected float _scaleUpDuration = 0.5f;
        [SerializeField] protected float _scaleDownDuration = 0.1f;
        [SerializeField] protected float _overshootScale = 1.01f;
        [SerializeField] protected float _closeDuration = 0.55f;

        public bool IsTransitioning => _isTransitioning;

        // Narrower than IsTransitioning on purpose: the state machine below already knows the
        // difference, and a close guard that cannot tell opening from closing swallows the first
        // tap of every popup. See IWindowTransition for the failure it produces.
        public bool IsClosing => _transitionState == TransitionState.Closing;
        public bool IsOpened => !_isTransitioning && _animatedRoot != null && _animatedRoot.localScale.x >= 0.999f;

        private bool _isTransitioning;
        private Sequence _transitionSequence;
        private Action _closeComplete;
        private Action _openComplete;
        private TransitionState _transitionState;

        private enum TransitionState
        {
            None,
            Opening,
            Closing
        }

        public virtual void PlayOpenTransition(Action onComplete)
        {
            if (_transitionState == TransitionState.Opening)
                return;

            float currentScale = _animatedRoot.localScale.x;
            bool isReversingClose = _transitionState == TransitionState.Closing;

            KillTransition();
            _openComplete = onComplete;
            _closeComplete = null;
            _isTransitioning = true;
            _transitionState = TransitionState.Opening;

            if (!isReversingClose)
            {
                currentScale = 0f;
                _animatedRoot.localScale = Vector3.zero;
            }

            float remainingScale = Mathf.Clamp01(_overshootScale - currentScale);
            float normalizedScaleUp = _overshootScale <= 0f ? 0f : remainingScale / _overshootScale;
            float adjustedScaleUpDuration = _scaleUpDuration * normalizedScaleUp;

            _transitionSequence = DOTween.Sequence();

            if (adjustedScaleUpDuration > 0f)
            {
                _transitionSequence.Append(
                    _animatedRoot.DOScale(_overshootScale, adjustedScaleUpDuration)
                        .SetEase(Ease.OutBack));
            }

            _transitionSequence.Append(
                _animatedRoot.DOScale(1f, _scaleDownDuration)
                    .SetEase(Ease.OutQuad));
            _transitionSequence.OnComplete(OnOpenCompleted);
        }

        public virtual void PlayCloseTransition(Action onComplete)
        {
            if (_transitionState == TransitionState.Closing)
                return;

            float currentScale = _animatedRoot.localScale.x;

            KillTransition();
            _closeComplete = onComplete;
            _openComplete = null;
            _isTransitioning = true;
            _transitionState = TransitionState.Closing;

            float normalizedCloseDuration = Mathf.Clamp01(currentScale);
            float adjustedCloseDuration = _closeDuration * normalizedCloseDuration;

            _transitionSequence = DOTween.Sequence();

            if (adjustedCloseDuration > 0f)
            {
                _transitionSequence.Append(
                    _animatedRoot.DOScale(0f, adjustedCloseDuration)
                        .SetEase(Ease.InBack));
            }

            _transitionSequence.OnComplete(OnCloseTransitionCompleted);
        }

        protected virtual void OnCloseTransitionCompleted()
        {
            _isTransitioning = false;
            _transitionState = TransitionState.None;

            _closeComplete?.Invoke();
            _closeComplete = null;
        }

        protected virtual void KillTransition()
        {
            if (_transitionSequence == null)
                return;

            _transitionSequence.Kill();
            _transitionSequence = null;
        }

        private void OnOpenCompleted()
        {
            _isTransitioning = false;
            _transitionState = TransitionState.None;

            _openComplete?.Invoke();
            _openComplete = null;
        }
    }
}
