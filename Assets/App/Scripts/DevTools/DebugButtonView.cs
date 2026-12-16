#if UNITY_EDITOR || DEVELOPMENT_BUILD || DEBUG_MENU
using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace App.DevTools
{
    /// <summary>
    /// A small button in the corner of the header, created by code. It belongs to the HUD, so windows and ads cover it: the
    /// menu changes the level, and it must not do that under an open window.
    /// </summary>
    public class DebugButtonView : MonoBehaviour
    {
        private const float FpsPeriod = .5f;

        private static readonly Vector2 Size = new Vector2(66f, 34f);
        private static readonly Vector2 Place = new Vector2(10f, -14f);

        private TMP_Text _label;
        private bool _showsFps;
        private float _measuredFor;
        private int _frames;

        public event Action Clicked;

        public bool ShowsFps
        {
            get => _showsFps;
            set
            {
                _showsFps = value;
                _measuredFor = 0f;
                _frames = 0;
                if (!value)
                    _label.text = "DEBUG";
            }
        }

        /// <param name="sample">A text of the header: the button takes its parent and its font.</param>
        public static DebugButtonView Create(Graphic sample)
        {
            var button = new GameObject("DebugButton", typeof(RectTransform), typeof(Image), typeof(Button));
            var place = (RectTransform)button.transform;
            place.SetParent(sample.transform.parent, worldPositionStays: false);
            place.anchorMin = place.anchorMax = place.pivot = new Vector2(0f, 1f);
            place.anchoredPosition = Place;
            place.sizeDelta = Size;
            button.GetComponent<Image>().color = new Color(.16f, .1f, .13f, .55f);

            var text = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            var textPlace = (RectTransform)text.transform;
            textPlace.SetParent(place, worldPositionStays: false);
            textPlace.anchorMin = Vector2.zero;
            textPlace.anchorMax = Vector2.one;
            textPlace.sizeDelta = Vector2.zero;

            var view = button.AddComponent<DebugButtonView>();
            view._label = text.GetComponent<TMP_Text>();
            view._label.font = ((TMP_Text)sample).font;
            view._label.fontSize = 13f;
            view._label.alignment = TextAlignmentOptions.Center;
            view._label.raycastTarget = false;
            view._label.text = "DEBUG";
            button.GetComponent<Button>().onClick.AddListener(() => view.Clicked?.Invoke());
            return view;
        }

        public void Hide() => gameObject.SetActive(false);

        private void Update()
        {
            if (!_showsFps)
                return;

            _frames++;
            _measuredFor += Time.unscaledDeltaTime;
            if (_measuredFor < FpsPeriod)
                return;

            _label.SetText("{0} fps", Mathf.RoundToInt(_frames / _measuredFor));
            _measuredFor = 0f;
            _frames = 0;
        }
    }
}
#endif
