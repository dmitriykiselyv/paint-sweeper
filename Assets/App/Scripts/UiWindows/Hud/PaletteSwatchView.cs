using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace App.UI.Hud
{
    /// <summary>A colour of the palette. The whole swatch is the button.</summary>
    public class PaletteSwatchView : MonoBehaviour
    {
        private const float SelectTime = .12f;
        private const float SelectedScale = 1.08f;

        [SerializeField] private Button _button;
        [SerializeField] private Image _fill;

        [Tooltip("Scales with the selection.")]
        [SerializeField] private Transform _body;

        [SerializeField] private Image _selectionRing;

        private Tween _motion;

        public event Action<PaletteSwatchView> Clicked;

        private void Awake() => _button.onClick.AddListener(() => Clicked?.Invoke(this));
        private void OnDestroy() => _motion?.Kill();

        public void Show(Color color, Color ink)
        {
            _fill.color = color;
            _selectionRing.color = ink;
            gameObject.SetActive(true);
        }

        public void SetSelected(bool isSelected)
        {
            _selectionRing.gameObject.SetActive(isSelected);
            _motion?.Kill();
            _motion = _body.DOScale(isSelected ? SelectedScale : 1f, SelectTime);
        }
    }
}
