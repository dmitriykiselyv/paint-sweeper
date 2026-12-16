#if UNITY_EDITOR || DEVELOPMENT_BUILD || DEBUG_MENU
using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace App.DevTools
{
    /// <summary>Tells when a finger has stayed on a piece of UI for a while.</summary>
    public class LongPressArea : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        private const float HoldTime = .8f;

        private float _heldFor;
        private bool _isHeld;

        public event Action Pressed;

        private void Update()
        {
            if (!_isHeld)
                return;

            _heldFor += Time.unscaledDeltaTime;
            if (_heldFor < HoldTime)
                return;

            _isHeld = false;
            Pressed?.Invoke();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            _isHeld = true;
            _heldFor = 0f;
        }

        public void OnPointerUp(PointerEventData eventData) => _isHeld = false;
        public void OnPointerExit(PointerEventData eventData) => _isHeld = false;
    }
}
#endif
