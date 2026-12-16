using System;
using App.Utils;
using DG.Tweening;
using UnityEngine;

namespace App.Gameplay.Board
{
    /// <summary>Rings that spread one after another from the cell the level was finished with.</summary>
    public class WaveRingsView : MonoBehaviour
    {
        private const float SpreadTime = .75f;
        private const float FromShare = .15f;

        [Serializable]
        private struct Ring
        {
            public SpriteRenderer Sprite;
            public float Delay;

            [Tooltip("Across, in screen units.")]
            public float Size;
        }

        [SerializeField] private Ring[] _rings;

        private Sequence _motion;

        private void Awake() => Hide();
        private void OnDisable() => Hide();
        private void OnDestroy() => _motion?.Kill();

        /// <param name="unit">A screen unit in units of the board.</param>
        public void Play(Vector2 center, float unit)
        {
            Hide();
            transform.localPosition = center;
            _motion = DOTween.Sequence().OnComplete(Hide);
            foreach (Ring ring in _rings)
            {
                float scale = ring.Size * unit / ring.Sprite.sprite.bounds.size.x;
                ring.Sprite.transform.localScale = Vector3.one * (scale * FromShare);
                _motion
                    .InsertCallback(ring.Delay, () => SetAlpha(ring.Sprite, 1f))
                    .Insert(ring.Delay, ring.Sprite.transform.DOScale(scale, SpreadTime).SetEase(CubicBezier.EaseOut.AsEase))
                    .Insert(ring.Delay + .01f, ring.Sprite.DOFade(0f, SpreadTime).SetEase(CubicBezier.EaseOut.AsEase));
            }
        }

        private void Hide()
        {
            _motion?.Kill();
            foreach (Ring ring in _rings)
                SetAlpha(ring.Sprite, 0f);
        }

        private static void SetAlpha(SpriteRenderer sprite, float alpha)
        {
            Color color = sprite.color;
            color.a = alpha;
            sprite.color = color;
        }
    }
}
