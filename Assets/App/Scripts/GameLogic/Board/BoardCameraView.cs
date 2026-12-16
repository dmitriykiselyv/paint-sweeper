using App.Utils;
using DG.Tweening;
using UnityEngine;

namespace App.Gameplay.Board
{
    /// <summary>Points the camera so that the board shows up inside the field, a rectangle of the UI canvas.</summary>
    public class BoardCameraView : MonoBehaviour, IBoardCameraView
    {
        private static readonly CubicBezier FlightEase = new CubicBezier(.4f, .05f, .2f, 1f);

        [SerializeField] private Camera _camera;
        [SerializeField] private Canvas _canvas;
        [SerializeField] private RectTransform _field;

        private readonly Vector3[] _corners = new Vector3[4];

        private Vector2 _offset;
        private float _scale = 1f;
        private Tween _flight;

        public Vector2 FieldSize => _field.rect.size;

        private void OnDestroy() => _flight?.Kill();

        public void Show(Vector2 offset, float scale)
        {
            _flight?.Kill();
            Apply(offset, scale);
        }

        public void FlyTo(Vector2 offset, float scale, float duration)
        {
            _flight?.Kill();
            Vector2 fromOffset = _offset;
            float fromScale = _scale;
            _flight = DOVirtual.Float(0f, 1f, duration, t =>
                    Apply(Vector2.LerpUnclamped(fromOffset, offset, t), Mathf.LerpUnclamped(fromScale, scale, t)))
                .SetEase(FlightEase.AsEase);
        }

        public Rect ToScreen(Rect area)
        {
            Vector2 min = _camera.WorldToScreenPoint(area.min);
            Vector2 max = _camera.WorldToScreenPoint(area.max);
            return new Rect(min, max - min);
        }

        private void Apply(Vector2 offset, float scale)
        {
            _offset = offset;
            _scale = scale;

            // The canvas is a screen space overlay, so its world corners are screen pixels.
            _field.GetWorldCorners(_corners);
            float pixelsPerUnit = _canvas.scaleFactor;
            Vector2 screenCenter = new Vector2(Screen.width, Screen.height) * .5f;
            Vector2 centerInField = (screenCenter - (Vector2)_corners[0]) / pixelsPerUnit;

            Vector2 position = (centerInField - offset) / scale;
            Transform cameraTransform = _camera.transform;
            cameraTransform.position = new Vector3(position.x, position.y, cameraTransform.position.z);
            _camera.orthographicSize = Screen.height * .5f / pixelsPerUnit / scale;
        }
    }
}
