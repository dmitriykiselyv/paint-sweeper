using App.Gameplay.Config;
using App.Utils;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Zenject;

namespace App.UI.HintCard
{
    /// <summary>The explanation of a hint. Lies inside the field and lets touches through to the board.</summary>
    public class HintCardView : MonoBehaviour, IHintCardView
    {
        private const float HideTime = .2f;
        private const float RiseFrom = -20f;

        private static readonly CubicBezier RiseEase = new CubicBezier(.22f, .8f, .3f, 1f);

        [SerializeField] private RectTransform _field;

        [Tooltip("Its pivot is the middle of the upper edge, its anchors are at the bottom of the field.")]
        [SerializeField] private RectTransform _card;

        [SerializeField] private CanvasGroup _group;
        [SerializeField] private TMP_Text _text;

        [Header("Text tags")]
        [SerializeField] private TMP_FontAsset _numberFont;

        [Tooltip("Names inside the sprite asset of the text.")]
        [SerializeField] private string _swatch = "swatch";
        [SerializeField] private string _checkMark = "check";

        private FeelConfigSO.HintFeel _feel;
        private Vector2 _place;
        private float _rise;
        private Sequence _motion;

        public HintTextStyle TextStyle => new HintTextStyle
        {
            NumberFont = _numberFont.name,
            Swatch = _swatch,
            CheckMark = _checkMark,
        };

        [Inject]
        private void Construct(FeelConfigSO feel)
        {
            _feel = feel.Hints;
        }

        private void Awake()
        {
            // Lets the font tag find this asset: otherwise TextMesh Pro looks only in Resources.
            MaterialReferenceManager.AddFontAsset(_numberFont);
            _card.gameObject.SetActive(false);
        }

        private void OnDestroy() => _motion?.Kill();

        public float Show(string text)
        {
            _card.gameObject.SetActive(true);
            _text.text = text;
            LayoutRebuilder.ForceRebuildLayoutImmediate(_card);

            _motion?.Kill();
            _group.alpha = 0f;
            SetRise(RiseFrom);
            _motion = DOTween.Sequence()
                .Append(_group.DOFade(1f, _feel.CardTime).SetEase(RiseEase.AsEase))
                .Join(DOVirtual.Float(RiseFrom, 0f, _feel.CardTime, SetRise).SetEase(RiseEase.AsEase));
            return _card.rect.height;
        }

        public void PlaceBeside(Rect area)
        {
            float height = _card.rect.height;
            float highest = _field.rect.height - _feel.ScreenMargin;
            float top = area.yMax + _feel.CardGap + height;
            if (top > highest)
                top = area.yMin - _feel.CardGap;

            _place = new Vector2(0f, Mathf.Min(Mathf.Max(top, height + _feel.ScreenMargin), highest));
            SetRise(_rise);
        }

        public void Hide()
        {
            if (!_card.gameObject.activeSelf)
                return;

            _motion?.Kill();
            _motion = DOTween.Sequence()
                .Append(_group.DOFade(0f, HideTime))
                .OnComplete(() => _card.gameObject.SetActive(false));
        }

        private void SetRise(float rise)
        {
            _rise = rise;
            _card.anchoredPosition = _place + new Vector2(0f, rise);
        }
    }
}
