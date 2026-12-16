using DG.Tweening;
using UnityEngine;

namespace App.Gameplay.Board
{
    /// <summary>Grows inwards while a finger holds a cell, so it shows how long is left. One for the whole board.</summary>
    public class HoldRingView : MonoBehaviour
    {
        private const float Inset = 4f;
        private const float FullWidth = 9f;
        private const float OuterSize = BoardMetrics.CellSize - Inset * 2f;

        [SerializeField] private SpriteRenderer _ring;

        [Tooltip("Drawn over the ring in the colour of an empty cell: the part the ring has not reached yet.")]
        [SerializeField] private Transform _hole;

        private Tween _growth;

        private void OnDestroy() => _growth?.Kill();

        public void Show(Vector2 position, Color color, float duration)
        {
            Vector3 outerScale = Vector3.one * (OuterSize / BoardMetrics.CellSize);
            transform.localPosition = position;
            _ring.color = color;
            _ring.transform.localScale = outerScale;
            _hole.localScale = outerScale;
            gameObject.SetActive(true);

            _growth?.Kill();
            _growth = _hole.DOScale((OuterSize - FullWidth * 2f) / BoardMetrics.CellSize, duration).SetEase(Ease.Linear);
        }

        public void Hide()
        {
            _growth?.Kill();
            gameObject.SetActive(false);
        }
    }
}
