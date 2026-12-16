using App.Utils;
using DG.Tweening;
using UnityEngine;

namespace App.Gameplay.Board
{
    /// <summary>Drops of paint that fly up from a cell. One set is enough: by the next hold they have all but faded.</summary>
    public class PaintSplashView : MonoBehaviour
    {
        private static readonly CubicBezier FlyEase = new CubicBezier(.2f, .8f, .4f, 1f);

        [SerializeField] private SpriteRenderer[] _drops;

        [Tooltip("Between neighbouring drops, in radians.")]
        [SerializeField] private float _spread = .55f;
        [SerializeField] private Vector2 _distance = new Vector2(26f, 44f);
        [SerializeField] private Vector2 _size = new Vector2(4f, 8f);

        private Sequence _motion;

        private void Awake() => Hide();
        private void OnDisable() => Hide();
        private void OnDestroy() => _motion?.Kill();

        public void Play(Vector2 center, Color color, float duration)
        {
            Hide();
            transform.localPosition = center;
            _motion = DOTween.Sequence().OnComplete(Hide);
            for (int i = 0; i < _drops.Length; i++)
            {
                SpriteRenderer drop = _drops[i];
                float angle = Mathf.PI * .5f + (i - (_drops.Length - 1) * .5f) * _spread + Random.Range(-.15f, .15f);
                var direction = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle));
                float scale = Random.Range(_size.x, _size.y) / drop.sprite.bounds.size.x;

                drop.enabled = true;
                drop.color = color;
                drop.transform.localPosition = Vector3.zero;
                drop.transform.localScale = Vector3.one * scale;
                _motion
                    .Insert(0f, drop.transform.DOLocalMove(direction * Random.Range(_distance.x, _distance.y), duration).SetEase(FlyEase.AsEase))
                    .Insert(0f, drop.transform.DOScale(scale * .2f, duration).SetEase(FlyEase.AsEase))
                    .Insert(0f, drop.DOFade(0f, duration).SetEase(FlyEase.AsEase));
            }
        }

        private void Hide()
        {
            _motion?.Kill();
            foreach (SpriteRenderer drop in _drops)
                drop.enabled = false;
        }
    }
}
