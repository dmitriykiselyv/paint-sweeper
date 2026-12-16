using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace App.UI.Hud
{
    /// <summary>The screen around the board: hearts, level name, tools and palette.</summary>
    public class HudView : MonoBehaviour
    {
        [Header("Header")]
        [SerializeField] private TMP_Text _levelName;
        [SerializeField] private Transform _hearts;
        [SerializeField] private HeartView _heartPrefab;

        [Header("Bottom")]
        [SerializeField] private RectTransform _field;
        [SerializeField] private RectTransform _bottomPanel;
        [SerializeField] private GameObject _tools;
        [SerializeField] private Button _zoomButton;
        [SerializeField] private Graphic[] _zoomIcon;
        [SerializeField] private Button _hintButton;
        [SerializeField] private Graphic[] _hintIcon;
        [SerializeField] private HintBadgeView _hintBadge;
        [SerializeField] private Transform _palette;
        [SerializeField] private PaletteSwatchView _swatchPrefab;
        [SerializeField] private GameObject _paletteOutline;

        [Tooltip("Height of the tools row with its spacing: the board gets it on levels without tools.")]
        [SerializeField] private float _toolsHeight = 82f;

        [Header("Development builds only")]
        [SerializeField] private Button _previousLevelButton;
        [SerializeField] private Button _nextLevelButton;

        private readonly List<HeartView> _heartViews = new List<HeartView>();
        private readonly List<PaletteSwatchView> _swatches = new List<PaletteSwatchView>();

        private float _fullBottomHeight;

        public event Action ZoomClicked;
        public event Action HintClicked;
        public event Action<int> ColorClicked;
        public event Action PreviousLevelClicked;
        public event Action NextLevelClicked;

        /// <summary>The debug menu opens from it.</summary>
        public Graphic LevelName => _levelName;

        private void Awake()
        {
            _fullBottomHeight = _bottomPanel.sizeDelta.y;
            _zoomButton.onClick.AddListener(() => ZoomClicked?.Invoke());
            _hintButton.onClick.AddListener(() => HintClicked?.Invoke());
            _previousLevelButton.onClick.AddListener(() => PreviousLevelClicked?.Invoke());
            _nextLevelButton.onClick.AddListener(() => NextLevelClicked?.Invoke());
        }

        public void SetLevelSwitchVisible(bool isVisible)
        {
            _previousLevelButton.gameObject.SetActive(isVisible);
            _nextLevelButton.gameObject.SetActive(isVisible);
        }

        public void ShowLevelName(int number) => _levelName.SetText("Level {0}", number);

        public void ShowColors(Color ink, Color accent)
        {
            _levelName.color = ink;
            PaintIcon(_zoomIcon, ink);
            PaintIcon(_hintIcon, accent);
            _hintBadge.SetAccent(accent);
        }

        public void ShowHints(int count) => _hintBadge.Show(count);

        /// <summary>Tutorial levels have neither hearts nor tools: they are not explained yet.</summary>
        public void SetHeartsAndToolsVisible(bool isVisible)
        {
            _hearts.gameObject.SetActive(isVisible);
            _tools.SetActive(isVisible);

            float height = _fullBottomHeight - (isVisible ? 0f : _toolsHeight);
            _field.offsetMin += new Vector2(0f, height - _bottomPanel.sizeDelta.y);
            _bottomPanel.sizeDelta = new Vector2(_bottomPanel.sizeDelta.x, height);
        }

        public void ShowHearts(int current, int max)
        {
            while (_heartViews.Count < max)
                _heartViews.Add(Instantiate(_heartPrefab, _hearts));

            for (int i = 0; i < _heartViews.Count; i++)
            {
                _heartViews[i].gameObject.SetActive(i < max);
                _heartViews[i].Show(i < current);
            }
        }

        public void PlayHeartsChange(int previous, int current)
        {
            for (int i = current; i < previous; i++)
                _heartViews[i].PlayLost();
            for (int i = previous; i < current; i++)
                _heartViews[i].PlayGained();
        }

        public void ShowPalette(IReadOnlyList<Color32> colors, int count, Color ink)
        {
            while (_swatches.Count < count)
            {
                PaletteSwatchView swatch = Instantiate(_swatchPrefab, _palette);
                swatch.Clicked += HandleSwatchClicked;
                _swatches.Add(swatch);
            }

            for (int i = 0; i < _swatches.Count; i++)
            {
                if (i < count)
                    _swatches[i].Show(colors[i], ink);
                else
                    _swatches[i].gameObject.SetActive(false);
            }
        }

        public void SelectColor(int color)
        {
            for (int i = 0; i < _swatches.Count; i++)
                _swatches[i].SetSelected(i == color);
        }

        public RectTransform SwatchOf(int color) => (RectTransform)_swatches[color].transform;
        public void NudgeColor(int color) => _swatches[color].PlayNudge();
        public void SetPaletteHighlighted(bool isHighlighted) => _paletteOutline.SetActive(isHighlighted);

        /// <summary>Every part keeps its transparency.</summary>
        private static void PaintIcon(Graphic[] parts, Color color)
        {
            foreach (Graphic part in parts)
                part.color = new Color(color.r, color.g, color.b, part.color.a);
        }

        private void HandleSwatchClicked(PaletteSwatchView swatch) => ColorClicked?.Invoke(_swatches.IndexOf(swatch));
    }
}
