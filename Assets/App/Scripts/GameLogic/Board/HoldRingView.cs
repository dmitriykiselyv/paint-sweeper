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
        [SerializeField] private SpriteRenderer _hole;

        private int _ringOrder;
        private int _holeOrder;
        private Tween _growth;

        private void Awake()
        {
            _ringOrder = _ring.sortingOrder;
            _holeOrder = _hole.sortingOrder;
        }

        private void OnDestroy() => _growth?.Kill();

        public void Show(Vector2 position, Color color, float duration, TileLayer layer)
        {
            // First of all: the object starts switched off, and Awake has to run before the orders are used.
            gameObject.SetActive(true);
            _ring.sortingOrder = _ringOrder + (int)layer;
            _hole.sortingOrder = _holeOrder + (int)layer;

            Vector3 outerScale = Vector3.one * (OuterSize / BoardMetrics.CellSize);
            transform.localPosition = position;
            _ring.color = color;
            _ring.transform.localScale = outerScale;
            _hole.transform.localScale = outerScale;

            _growth?.Kill();
            _growth = _hole.transform.DOScale((OuterSize - FullWidth * 2f) / BoardMetrics.CellSize, duration).SetEase(Ease.Linear);
        }

        public void Hide()
        {
            _growth?.Kill();
            gameObject.SetActive(false);
        }
    }
}
