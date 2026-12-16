using App.Gameplay.Config;
using DG.Tweening;
using TMPro;
using UnityEngine;
using Zenject;

namespace App.UI.Toast
{
    public class ToastView : MonoBehaviour, IToastView
    {
        private const float FadeTime = .35f;

        [SerializeField] private CanvasGroup _group;
        [SerializeField] private TMP_Text _text;

        private FeelConfigSO.ScreenFeel _feel;
        private Sequence _motion;

        [Inject]
        private void Construct(FeelConfigSO feel)
        {
            _feel = feel.Screens;
        }

        private void Awake() => _group.alpha = 0f;
        private void OnDestroy() => _motion?.Kill();

        public void Show(string text, float delay = 0f)
        {
            _motion?.Kill();
            _group.alpha = 0f;
            _motion = DOTween.Sequence()
                .AppendInterval(delay)
                .AppendCallback(() => _text.text = text)
                .Append(_group.DOFade(1f, FadeTime))
                .AppendInterval(_feel.ToastTime)
                .Append(_group.DOFade(0f, FadeTime));
        }
    }
}
