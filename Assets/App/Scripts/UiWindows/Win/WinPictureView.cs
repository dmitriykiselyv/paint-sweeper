using App.Core.Board;
using App.Gameplay.Config;
using App.Gameplay.Level;
using App.UI.Common;
using App.Utils;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace App.UI.Win
{
    /// <summary>The board flies from the field into a card, stays there as a mosaic and turns into the picture.</summary>
    public class WinPictureView : MonoBehaviour
    {
        private const float CardTime = .35f;
        private const float NameRise = 6f;

        private static readonly CubicBezier FlightEase = new CubicBezier(.22f, .9f, .24f, 1f);
        private static readonly Vector2 CardPadding = new Vector2(32f, 32f);

        [SerializeField] private MosaicView _mosaic;
        [SerializeField] private Image _art;
        [SerializeField] private TMP_Text _name;

        [Tooltip("As large as this object. Comes when the board has landed on it.")]
        [SerializeField] private CanvasGroup _card;

        private Vector2 _namePlace;
        private Sequence _motion;

        private void Awake() => _namePlace = _name.rectTransform.anchoredPosition;

        // A closed window goes back to its pool, so it is disabled and not destroyed.
        private void OnDisable() => _motion?.Kill();

        public void Show(BoardState board, LevelPaletteSO palette, Sprite art, string pictureName)
        {
            _motion?.Kill();
            _mosaic.Show(board, palette);
            SetAlpha(_mosaic.Image, 1f);

            Vector2 size = _mosaic.Image.rectTransform.sizeDelta;
            ((RectTransform)transform).sizeDelta = size + CardPadding;
            _card.alpha = 0f;

            _art.sprite = art;
            _art.enabled = art != null;
            _art.rectTransform.sizeDelta = size;
            SetAlpha(_art, 0f);

            _name.text = pictureName;
            _name.alpha = 0f;
        }

        /// <param name="boardOnScreen">In pixels. The canvas is a screen space overlay, so they are its world units.</param>
        public void PlayFlight(Rect boardOnScreen, FeelConfigSO.WinFeel feel)
        {
            RectTransform mosaic = _mosaic.Image.rectTransform;
            mosaic.localScale = Vector3.one;
            mosaic.localPosition = Vector3.zero;
            _mosaic.AlignToPixels();
            Vector3 place = mosaic.localPosition;
            mosaic.position = boardOnScreen.center;
            Vector3 start = mosaic.localPosition;
            float scale = boardOnScreen.width / (mosaic.rect.width * mosaic.parent.lossyScale.x);

            RectTransform label = _name.rectTransform;
            label.anchoredPosition = _namePlace - new Vector2(0f, NameRise);

            _motion = DOTween.Sequence()
                .Append(mosaic.DOLocalMove(place, feel.BoardFlightTime).From(start).SetEase(FlightEase.AsEase))
                .Join(mosaic.DOScale(1f, feel.BoardFlightTime).From(scale).SetEase(FlightEase.AsEase))
                .Append(_card.DOFade(1f, CardTime));

            float nameAt = feel.BoardFlightTime;
            if (_art.enabled)
            {
                nameAt = feel.PictureDelay;
                _motion
                    .Insert(feel.PictureDelay, _art.DOFade(1f, feel.PictureTime))
                    .Insert(feel.PictureDelay + feel.PictureTime * .5f, _mosaic.Image.DOFade(0f, feel.PictureTime));
            }

            _motion
                .Insert(nameAt, _name.DOFade(1f, CardTime))
                .Insert(nameAt, label.DOAnchorPos(_namePlace, CardTime));
        }

        private static void SetAlpha(Graphic part, float alpha)
        {
            Color color = part.color;
            color.a = alpha;
            part.color = color;
        }
    }
}
