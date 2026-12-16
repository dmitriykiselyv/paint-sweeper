using UnityEngine;

namespace App.Gameplay.Board
{
    /// <summary>A small chip with a cross: this colour is ruled out in the cell.</summary>
    public class CrossView : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer _chip;
        [SerializeField] private SpriteRenderer _mark;

        private int _chipOrder;
        private int _markOrder;

        private void Awake()
        {
            _chipOrder = _chip.sortingOrder;
            _markOrder = _mark.sortingOrder;
        }

        public void Show(Vector2 position, Color chipColor, Color markColor)
        {
            transform.localPosition = position;
            _chip.color = chipColor;
            _mark.color = markColor;
            gameObject.SetActive(true);
        }

        public void SetLayer(TileLayer layer)
        {
            _chip.sortingOrder = _chipOrder + (int)layer;
            _mark.sortingOrder = _markOrder + (int)layer;
        }

        public void Hide() => gameObject.SetActive(false);
    }
}
