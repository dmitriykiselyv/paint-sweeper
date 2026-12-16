using App.Core.Board;
using App.Gameplay.Level;
using App.UI.Common;
using App.Utils;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace App.UI.Lose
{
    /// <summary>The unfinished board loses its colours while the ring shows how much of it was done.</summary>
    public class LosePictureView : MonoBehaviour
    {
        private const float DrainDelay = .4f;
        private const float DrainTime = 1.4f;
        private const float RingDelay = .5f;
        private const float RingTime = 1.2f;

        private static readonly CubicBezier RingEase = new CubicBezier(.3f, .9f, .3f, 1f);
        private static readonly Vector2 CardPadding = new Vector2(28f, 28f);

        [SerializeField] private RectTransform _card;
        [SerializeField] private MosaicView _painted;
        [SerializeField] private MosaicView _drained;
        [SerializeField] private Image _ring;
        [SerializeField] private TMP_Text _percent;

        private Sequence _motion;

        // A closed window goes back to its pool, so it is disabled and not destroyed.
        private void OnDisable() => _motion?.Kill();

        public void Play(BoardState board, LevelPaletteSO palette, float progress)
        {
            _motion?.Kill();
            _drained.Show(board, palette);
            _painted.Show(board, palette);
            _painted.Image.color = Color.white;
            _card.sizeDelta = _painted.Image.rectTransform.sizeDelta + CardPadding;
            _drained.AlignToPixels();
            _painted.AlignToPixels();

            // Down: 100 % before the last cell would be a lie.
            _percent.SetText("{0}%", Mathf.FloorToInt(progress * 100f));
            _ring.fillAmount = 0f;

            _motion = DOTween.Sequence()
                .Insert(DrainDelay, _painted.Image.DOFade(0f, DrainTime).SetEase(Ease.InQuad))
                .Insert(RingDelay, _ring.DOFillAmount(progress, RingTime).SetEase(RingEase.AsEase));
        }
    }
}
