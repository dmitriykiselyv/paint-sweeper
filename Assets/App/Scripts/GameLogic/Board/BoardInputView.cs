using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace App.Gameplay.Board
{
    /// <summary>
    /// A press comes from the event system, so buttons and windows above the field keep their touches; after that the
    /// finger is followed directly, because the event system reports a drag only past its own threshold.
    /// </summary>
    public class BoardInputView : MonoBehaviour, IBoardInputView, IPointerDownHandler, IScrollHandler
    {
        private const int MousePointerId = PointerInputModule.kMouseLeftId;

        [SerializeField] private RectTransform _field;

        private readonly List<int> _pointers = new List<int>();

        public event Action<int, Vector2> PointerPressed;
        public event Action<int, Vector2> PointerMoved;
        public event Action<int, Vector2> PointerReleased;
        public event Action<int> PointerCanceled;
        public event Action<Vector2, float> Scrolled;

        private void Update()
        {
            for (int i = _pointers.Count - 1; i >= 0; i--)
                Follow(_pointers[i]);
        }

        private void OnDisable() => CancelAll();

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus)
                CancelAll();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            // Ids below the left mouse button are its other buttons.
            int id = eventData.pointerId;
            if (id < MousePointerId || _pointers.Contains(id))
                return;

            _pointers.Add(id);
            PointerPressed?.Invoke(id, ToField(eventData.position));
        }

        public void OnScroll(PointerEventData eventData) =>
            Scrolled?.Invoke(ToField(eventData.position), eventData.scrollDelta.y);

        private void Follow(int id)
        {
            if (id == MousePointerId)
            {
                FollowMouse();
                return;
            }

            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch touch = Input.GetTouch(i);
                if (touch.fingerId != id)
                    continue;

                FollowTouch(touch);
                return;
            }

            Cancel(id);
        }

        private void FollowMouse()
        {
            Vector2 position = ToField(Input.mousePosition);
            if (Input.GetMouseButton(0))
                PointerMoved?.Invoke(MousePointerId, position);
            else
                Release(MousePointerId, position);
        }

        private void FollowTouch(Touch touch)
        {
            switch (touch.phase)
            {
                case TouchPhase.Moved:
                    PointerMoved?.Invoke(touch.fingerId, ToField(touch.position));
                    break;
                case TouchPhase.Ended:
                    Release(touch.fingerId, ToField(touch.position));
                    break;
                case TouchPhase.Canceled:
                    Cancel(touch.fingerId);
                    break;
            }
        }

        private void Release(int id, Vector2 position)
        {
            _pointers.Remove(id);
            PointerReleased?.Invoke(id, position);
        }

        private void Cancel(int id)
        {
            _pointers.Remove(id);
            PointerCanceled?.Invoke(id);
        }

        private void CancelAll()
        {
            for (int i = _pointers.Count - 1; i >= 0; i--)
                Cancel(_pointers[i]);
        }

        private Vector2 ToField(Vector2 screenPoint)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_field, screenPoint, null, out Vector2 local);
            return local - _field.rect.min;
        }
    }
}
