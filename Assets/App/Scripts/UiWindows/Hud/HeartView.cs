using App.Utils;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace App.UI.Hud
{
    public class HeartView : MonoBehaviour
    {
        private const float LoseTime = .6f;
        private const float GainTime = .5f;

        private static readonly Color FullColor = new Color32(0xF0, 0x50, 0x6A, 0xFF);
        private static readonly Color LostColor = new Color32(0xDC, 0xD6, 0xCF, 0xFF);

        [SerializeField] private Image _icon;

        [Tooltip("Shadow and highlight, only on a heart the player still has.")]
        [SerializeField] private GameObject[] _volume;

        private Sequence _motion;

        private void OnDestroy() => _motion?.Kill();

        public void Show(bool isFull)
        {
            _motion?.Kill();
            transform.localScale = Vector3.one;
            transform.localRotation = Quaternion.identity;
            _icon.color = isFull ? FullColor : LostColor;
            foreach (GameObject part in _volume)
                part.SetActive(isFull);
        }

        public void PlayLost()
        {
            Show(isFull: false);
            _motion = DOTween.Sequence()
                .Append(transform.DOScale(1.25f, LoseTime * .25f))
                .Join(transform.DOLocalRotate(new Vector3(0f, 0f, 8f), LoseTime * .25f))
                .Append(transform.DOScale(.8f, LoseTime * .25f))
                .Join(transform.DOLocalRotate(new Vector3(0f, 0f, -8f), LoseTime * .25f))
                .Append(transform.DOScale(1f, LoseTime * .5f))
                .Join(transform.DOLocalRotate(Vector3.zero, LoseTime * .5f));
        }

        public void PlayGained()
        {
            Show(isFull: true);
            transform.localScale = Vector3.zero;
            _motion = DOTween.Sequence().Append(transform.DOScale(1f, GainTime).SetEase(CubicBezier.Spring.AsEase));
        }
    }
}
