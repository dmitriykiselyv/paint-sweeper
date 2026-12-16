using System;
using App.Utils;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace App.UI.Win
{
    /// <summary>The streak on the win screen: the old number is shown first and then grows by one.</summary>
    public class StreakCounterView : MonoBehaviour
    {
        private const float JumpScale = 1.35f;
        private const float MilestoneScale = 1.18f;
        private const float GlowAlpha = .85f;
        private const float SparkDistance = 120f;

        [SerializeField] private RectTransform _badge;
        [SerializeField] private Image _border;
        [SerializeField] private Image _face;
        [SerializeField] private Transform _flame;
        [SerializeField] private TMP_Text _count;
        [SerializeField] private TMP_Text _label;

        [Header("Round numbers")]
        [SerializeField] private Image _glow;
        [SerializeField] private Image[] _sparks;

        [Header("Colours")]
        [SerializeField] private Color _usualBorder = Color.white;
        [SerializeField] private Color _usualFace = Color.white;
        [SerializeField] private Color _usualText = Color.black;
        [SerializeField] private Color _milestoneBorder = Color.white;
        [SerializeField] private Color _milestoneFace = Color.white;
        [SerializeField] private Color _milestoneText = Color.white;

        private Sequence _motion;

        // A closed window goes back to its pool, so it is disabled and not destroyed.
        private void OnDisable() => _motion?.Kill();

        public void Hide()
        {
            _motion?.Kill();
            gameObject.SetActive(false);
        }

        /// <param name="onCount">Called when the number changes.</param>
        public void Play(int streak, bool isMilestone, float delay, float countTime, float milestoneTime, Action onCount)
        {
            _motion?.Kill();
            gameObject.SetActive(true);
            ShowUsual(streak - 1);

            _motion = DOTween.Sequence()
                .AppendInterval(delay)
                .AppendCallback(() =>
                {
                    _count.SetText("{0}", streak);
                    if (isMilestone)
                        ShowMilestone();
                    onCount?.Invoke();
                })
                .Append(Jump(_count.transform, JumpScale, countTime))
                .Join(Jump(_flame, JumpScale, countTime));

            if (isMilestone)
                _motion.Insert(delay, Celebrate(milestoneTime));
        }

        private void ShowUsual(int count)
        {
            _count.SetText("{0}", count);
            _label.text = "win streak";
            SetColors(_usualBorder, _usualFace, _usualText);

            _badge.localScale = Vector3.one;
            _count.transform.localScale = Vector3.one;
            _flame.localScale = Vector3.one;

            SetAlpha(_glow, GlowAlpha);
            _glow.transform.localScale = Vector3.one * .4f;
            _glow.gameObject.SetActive(false);
            foreach (Image spark in _sparks)
            {
                SetAlpha(spark, 1f);
                spark.rectTransform.anchoredPosition = Vector2.zero;
                spark.rectTransform.localScale = Vector3.one;
                spark.gameObject.SetActive(false);
            }
        }

        private void ShowMilestone()
        {
            _label.text = "wins in a row!";
            SetColors(_milestoneBorder, _milestoneFace, _milestoneText);
            _glow.gameObject.SetActive(true);
            foreach (Image spark in _sparks)
                spark.gameObject.SetActive(true);
        }

        private Sequence Celebrate(float duration)
        {
            Sequence celebration = DOTween.Sequence()
                .Append(Jump(_badge, MilestoneScale, duration * .6f))
                .Insert(0f, _glow.transform.DOScale(1f, duration * .5f).SetEase(CubicBezier.EaseOut.AsEase))
                .Insert(duration * .5f, _glow.DOFade(.35f, duration * .5f));

            for (int i = 0; i < _sparks.Length; i++)
                celebration.Insert(0f, FlySpark(_sparks[i], i, duration));
            return celebration;
        }

        /// <summary>Sparks leave the badge in all directions. Every other one flies nearer, so they do not form a ring.</summary>
        private Sequence FlySpark(Image spark, int index, float duration)
        {
            float angle = Mathf.PI * 2f * index / _sparks.Length;
            float distance = SparkDistance * (index % 2 == 0 ? 1f : .7f);

            // The badge is wide, and so is the burst.
            var target = new Vector2(Mathf.Cos(angle) * distance * 1.35f, Mathf.Sin(angle) * distance * .75f);
            return DOTween.Sequence()
                .Append(spark.rectTransform.DOAnchorPos(target, duration).SetEase(Ease.OutCubic))
                .Join(spark.rectTransform.DOScale(.3f, duration).SetEase(Ease.InQuad))
                .Insert(duration * .5f, spark.DOFade(0f, duration * .5f));
        }

        private void SetColors(Color border, Color face, Color text)
        {
            _border.color = border;
            _face.color = face;
            _count.color = text;
            _label.color = text;
        }

        private static void SetAlpha(Graphic part, float alpha)
        {
            Color color = part.color;
            color.a = alpha;
            part.color = color;
        }

        private static Sequence Jump(Transform target, float scale, float duration) => DOTween.Sequence()
            .Append(target.DOScale(scale, duration * .3f).SetEase(CubicBezier.EaseOut.AsEase))
            .Append(target.DOScale(1f, duration * .7f).SetEase(CubicBezier.Spring.AsEase));
    }
}
