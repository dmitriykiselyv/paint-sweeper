using System;
using System.Collections.Generic;
using App.UI.Common;
using App.Utils;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace App.UI.Tutorial
{
    /// <summary>A card at the bottom of the field. Apart from its button it lets touches through to the board.</summary>
    public class TutorialCardView : MonoBehaviour, ITutorialCardView
    {
        private const float ShowTime = .5f;
        private const float HideTime = .32f;
        private const float RiseFrom = -20f;
        private const float SinkTo = -12f;
        private const float TextOutTime = .15f;
        private const float TextInTime = .24f;
        private const float PokeTime = .6f;

        private static readonly CubicBezier RiseEase = new CubicBezier(.22f, .8f, .3f, 1f);

        [SerializeField] private RectTransform _card;
        [SerializeField] private CanvasGroup _group;
        [SerializeField] private LayoutElement _cardSize;

        [Header("Content")]
        [SerializeField] private CanvasGroup _content;
        [SerializeField] private TMP_Text _text;
        [SerializeField] private TMP_Text _reminder;
        [SerializeField] private Button _button;

        [Tooltip("For the numbers inside the text.")]
        [SerializeField] private TMP_FontAsset _numberFont;

        [Header("The line under the text")]
        [SerializeField] private float _reminderSize = 14f;
        [SerializeField] private Color _reminderColor = Color.gray;
        [SerializeField] private float _aloneSize = 16.5f;
        [SerializeField] private Color _aloneColor = Color.black;

        private Vector2 _place;
        private CardContent _shown;
        private bool _isShown;
        private Sequence _motion;
        private Sequence _swap;
        private Tween _poke;

        public event Action ButtonClicked;

        public CardTextStyle TextStyle => new CardTextStyle(_numberFont.name);

        private void Awake()
        {
            // Lets the font tag find this asset: otherwise TextMesh Pro looks only in Resources.
            MaterialReferenceManager.AddFontAsset(_numberFont);
            _place = _card.anchoredPosition;
            _button.onClick.AddListener(() => ButtonClicked?.Invoke());
            _card.gameObject.SetActive(false);
        }

        private void OnDestroy() => KillMotion();

        public float FitHeight(IEnumerable<CardContent> contents)
        {
            bool wasActive = _card.gameObject.activeSelf;
            _card.gameObject.SetActive(true);
            _cardSize.minHeight = 0f;

            float highest = 0f;
            foreach (CardContent content in contents)
            {
                Fill(content);
                LayoutRebuilder.ForceRebuildLayoutImmediate(_card);
                highest = Mathf.Max(highest, _card.rect.height);
            }

            _cardSize.minHeight = highest;
            _card.gameObject.SetActive(wasActive);
            return highest;
        }

        public void Show(CardContent content, float delay = 0f)
        {
            if (_isShown && content.Equals(_shown))
                return;

            bool isOnScreen = _isShown && _card.gameObject.activeSelf && !(_motion != null && _motion.IsActive() && _motion.IsPlaying());
            _isShown = true;
            _shown = content;
            if (isOnScreen)
            {
                SwapText(content);
                return;
            }

            KillMotion();
            _card.gameObject.SetActive(true);
            _content.alpha = 1f;
            _group.alpha = 0f;
            _group.blocksRaycasts = true;
            Fill(content);
            SetRise(RiseFrom);
            _motion = DOTween.Sequence()
                .AppendInterval(delay)
                .Append(_group.DOFade(1f, ShowTime).SetEase(RiseEase.AsEase))
                .Join(DOVirtual.Float(RiseFrom, 0f, ShowTime, SetRise).SetEase(RiseEase.AsEase));
        }

        public void Hide()
        {
            if (!_isShown)
                return;

            _isShown = false;
            KillMotion();
            _group.blocksRaycasts = false;
            _motion = DOTween.Sequence()
                .Append(_group.DOFade(0f, HideTime))
                .Join(DOVirtual.Float(0f, SinkTo, HideTime, SetRise))
                .OnComplete(() => _card.gameObject.SetActive(false));
        }

        public void PokeButton()
        {
            if (!_button.gameObject.activeInHierarchy)
                return;

            _poke?.Kill(complete: true);
            _poke = _button.transform.DOPunchScale(Vector3.one * .1f, PokeTime, 4, .5f);
        }

        /// <summary>Several changes in a row end with the last one: the text is taken when the old one has faded.</summary>
        private void SwapText(CardContent content)
        {
            _swap?.Kill();
            _swap = DOTween.Sequence()
                .Append(_content.DOFade(0f, TextOutTime))
                .AppendCallback(() => Fill(content))
                .Append(_content.DOFade(1f, TextInTime));
        }

        private void Fill(CardContent content)
        {
            bool hasText = !string.IsNullOrEmpty(content.Text);
            bool hasReminder = !string.IsNullOrEmpty(content.Reminder);
            _text.gameObject.SetActive(hasText);
            _text.text = content.Text;
            _reminder.gameObject.SetActive(hasReminder);
            _reminder.text = content.Reminder;
            _reminder.fontSize = hasText ? _reminderSize : _aloneSize;
            _reminder.color = hasText ? _reminderColor : _aloneColor;
            _button.gameObject.SetActive(content.HasButton);
        }

        private void SetRise(float rise) => _card.anchoredPosition = _place + new Vector2(0f, rise);

        private void KillMotion()
        {
            _motion?.Kill();
            _swap?.Kill();
            _poke?.Kill(complete: true);
        }
    }
}
