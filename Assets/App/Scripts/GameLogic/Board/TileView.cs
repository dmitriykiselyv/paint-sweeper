using System.Collections.Generic;
using App.Core.Board;
using App.Gameplay.Config;
using App.Utils;
using DG.Tweening;
using UnityEngine;

namespace App.Gameplay.Board
{
    /// <summary>One cell: its tile, number and crosses.</summary>
    public class TileView : MonoBehaviour
    {
        private const float CrossStep = 14f;

        private static readonly Color PlaceRingColor = new Color32(42, 26, 34, 91);
        private static readonly Color RevealRingColor = new Color32(42, 26, 34, 97);
        private static readonly Color NudgeRingColor = new Color32(42, 26, 34, 64);
        private static readonly Color MistakeRingColor = new Color32(214, 40, 40, 217);

        [Tooltip("Everything that moves with the tile.")]
        [SerializeField] private Transform _body;

        [SerializeField] private SpriteRenderer _tile;
        [SerializeField] private SpriteRenderer _number;

        [Tooltip("A copy of the tile under it. Larger than the tile, it looks like a ring around it.")]
        [SerializeField] private SpriteRenderer _ring;

        [SerializeField] private CrossView _crossPrefab;

        [Header("Sprites")]
        [SerializeField] private Sprite _emptySprite;
        [SerializeField] private Sprite _paintedSprite;
        [SerializeField] private Sprite[] _digits;

        private readonly List<CrossView> _crosses = new List<CrossView>();

        private FeelConfigSO.TileFeel _feel;
        private ClueState? _shownClue;
        private int _tileOrder;
        private int _numberOrder;
        private int _ringOrder;
        private bool _isRaised;
        private Sequence _bodyMotion;
        private Sequence _ringMotion;
        private Sequence _numberMotion;

        /// <summary>Where the tile lies at rest. While it moves, it is over the others.</summary>
        public TileLayer Layer { get; private set; }

        private TileLayer ShownLayer => _isRaised ? TileLayer.Raised : Layer;

        private void Awake()
        {
            _tileOrder = _tile.sortingOrder;
            _numberOrder = _number.sortingOrder;
            _ringOrder = _ring.sortingOrder;
        }

        private void OnDestroy() => KillMotion();

        public void ResetTo(Vector2 position, FeelConfigSO.TileFeel feel)
        {
            KillMotion();
            _feel = feel;
            _shownClue = null;
            transform.localPosition = position;
            _body.localPosition = Vector3.zero;
            _body.localScale = Vector3.one;
            HideNumber();
            HideRing();
            Layer = TileLayer.Board;
            Lower();
            HideCrossesFrom(0);
            gameObject.SetActive(true);
        }

        public void SetLayer(TileLayer layer)
        {
            if (Layer == layer)
                return;

            Layer = layer;
            ApplyLayer();
        }

        public void ShowEmpty(Color color)
        {
            _tile.sprite = _emptySprite;
            _tile.color = color;
        }

        public void ShowPainted(Color color)
        {
            _tile.sprite = _paintedSprite;
            _tile.color = color;
            HideCrossesFrom(0);
        }

        /// <param name="appears">A number that has just woken up jumps out; one that was there from the start does not.</param>
        public void ShowNumber(int number, Color color, ClueState state, bool appears)
        {
            if (_shownClue == state)
                return;

            ClueState? previous = _shownClue;
            _shownClue = state;
            if (state == ClueState.Gone)
            {
                if (previous.HasValue)
                    PlayNumberOut();
                return;
            }

            float alpha = state == ClueState.Used ? _feel.UsedNumberAlpha : 1f;
            if (previous.HasValue)
            {
                PlayNumberFade(alpha);
                return;
            }

            _number.sprite = _digits[number];
            _number.enabled = true;
            _number.transform.localScale = Vector3.one;
            _number.color = WithAlpha(color, alpha);
            if (appears)
                PlayNumberIn(alpha);
        }

        /// <param name="count">How many crosses the cell has in all: the layout depends on it.</param>
        public void ShowCross(int index, int count, Color chipColor, Color markColor)
        {
            if (index == _crosses.Count)
            {
                _crosses.Add(Instantiate(_crossPrefab, _body));
                _crosses[index].SetLayer(ShownLayer);
            }

            _crosses[index].Show(CrossPosition(index, count), chipColor, markColor);
        }

        public void HideCrossesFrom(int index)
        {
            for (int i = index; i < _crosses.Count; i++)
                _crosses[i].Hide();
        }

        public void PlayPlaced()
        {
            _bodyMotion?.Kill(complete: true);
            Raise();
            _body.localScale = Vector3.one * _feel.PlaceScale;
            _bodyMotion = DOTween.Sequence()
                .Append(_body.DOScale(1f, _feel.PlaceTime).SetEase(CubicBezier.Spring.AsEase))
                .OnComplete(Lower);
            PlayRing(PlaceRingColor, 1f, 10f, _feel.PlaceRingTime);
        }

        /// <summary>The tile lands like a drop of thick paint: wide, tall, and at rest again.</summary>
        public void PlaySplash()
        {
            float time = _feel.SplashTime;
            Color color = _tile.color;

            _bodyMotion?.Kill(complete: true);
            Raise();
            _body.localScale = Vector3.one * .86f;
            _tile.color = Color.Lerp(color, Color.white, .7f);
            _bodyMotion = DOTween.Sequence()
                .Append(_body.DOScale(new Vector3(1.2f, .9f, 1f), time * .3f).SetEase(Ease.OutQuad))
                .Append(_body.DOScale(new Vector3(.93f, 1.08f, 1f), time * .22f).SetEase(Ease.InOutQuad))
                .Append(_body.DOScale(new Vector3(1.04f, .97f, 1f), time * .2f).SetEase(Ease.InOutQuad))
                .Append(_body.DOScale(Vector3.one, time * .28f).SetEase(Ease.InOutQuad))
                .Insert(0f, _tile.DOColor(color, time * .6f))
                .OnComplete(Lower);
            PlayRing(WithAlpha(color, .9f), 0f, 14f, time);
        }

        /// <summary>Makes room for a tile that splashes next to it.</summary>
        public void PlayPush(Vector2 offset)
        {
            _bodyMotion?.Kill(complete: true);
            _bodyMotion = DOTween.Sequence()
                .Append(_body.DOLocalMove(offset, _feel.PushTime * .4f).SetEase(Ease.OutQuad))
                .Append(_body.DOLocalMove(Vector3.zero, _feel.PushTime * .6f).SetEase(CubicBezier.Spring.AsEase));
        }

        /// <summary>Leaves the body to whoever calls <see cref="SetBodyScale"/>.</summary>
        public void StopBody() => _bodyMotion?.Kill(complete: true);

        public void SetBodyScale(float scale) => _body.localScale = Vector3.one * scale;

        /// <summary>Takes the place of the ring of a painted tile: this one closes in on the number instead of spreading.</summary>
        public void PlayRevealRing() => PlayRing(RevealRingColor, 8f, 0f, _feel.NumberInTime);

        /// <summary>The cell shudders with a red outline. Its colour stays, so it does not look painted.</summary>
        public void PlayMistake(float delay)
        {
            const float outline = 4f;
            float step = _feel.MistakeTime / 5f;

            _bodyMotion?.Kill(complete: true);
            _bodyMotion = DOTween.Sequence()
                .AppendInterval(delay)
                .AppendCallback(Raise)
                .Append(_body.DOLocalMoveX(-4f, step))
                .Append(_body.DOLocalMoveX(4f, step))
                .Append(_body.DOLocalMoveX(-3f, step))
                .Append(_body.DOLocalMoveX(2f, step))
                .Append(_body.DOLocalMoveX(0f, step))
                .OnComplete(Lower);

            _ringMotion?.Kill();
            _ring.transform.localScale = RingScale(0f);
            _ring.color = WithAlpha(MistakeRingColor, 0f);
            _ring.enabled = true;
            _ringMotion = DOTween.Sequence()
                .AppendInterval(delay)
                .Append(_ring.transform.DOScale(RingScale(outline), step))
                .Join(_ring.DOFade(MistakeRingColor.a, step))
                .AppendInterval(step * 2f)
                .Append(_ring.transform.DOScale(RingScale(0f), step * 2f))
                .Join(_ring.DOFade(0f, step * 2f))
                .OnComplete(HideRing);
        }

        public void PlayNudge()
        {
            const float width = 5f;
            const float time = .32f;

            _ringMotion?.Kill();
            _ring.transform.localScale = RingScale(0f);
            _ring.color = WithAlpha(NudgeRingColor, 0f);
            _ring.enabled = true;
            _ringMotion = DOTween.Sequence()
                .Append(_ring.transform.DOScale(RingScale(width), time * .45f))
                .Join(_ring.DOFade(NudgeRingColor.a, time * .45f))
                .Append(_ring.transform.DOScale(RingScale(0f), time * .55f))
                .Join(_ring.DOFade(0f, time * .55f))
                .OnComplete(HideRing);
        }

        private void PlayRing(Color color, float fromWidth, float toWidth, float duration)
        {
            _ringMotion?.Kill();
            _ring.transform.localScale = RingScale(fromWidth);
            _ring.color = color;
            _ring.enabled = true;
            _ringMotion = DOTween.Sequence()
                .Append(_ring.transform.DOScale(RingScale(toWidth), duration).SetEase(CubicBezier.EaseOut.AsEase))
                .Join(_ring.DOFade(0f, duration).SetEase(CubicBezier.EaseOut.AsEase))
                .OnComplete(HideRing);
        }

        private void PlayNumberIn(float alpha)
        {
            _numberMotion?.Kill();
            _number.transform.localScale = Vector3.one * .3f;
            _number.color = WithAlpha(_number.color, 0f);
            _numberMotion = DOTween.Sequence()
                .Append(_number.transform.DOScale(1f, _feel.NumberInTime).SetEase(CubicBezier.Spring.AsEase))
                .Join(_number.DOFade(alpha, _feel.NumberInTime).SetEase(CubicBezier.EaseOut.AsEase));
        }

        private void PlayNumberFade(float alpha)
        {
            _numberMotion?.Kill();
            _numberMotion = DOTween.Sequence()
                .Append(_number.DOFade(alpha, _feel.NumberFadeTime).SetEase(CubicBezier.Ease.AsEase))
                .Join(_number.transform.DOScale(1f, _feel.NumberFadeTime));
        }

        /// <summary>Fades from whatever brightness it had: a number that was already faint must not flash first.</summary>
        private void PlayNumberOut()
        {
            _numberMotion?.Kill();
            _numberMotion = DOTween.Sequence()
                .Append(_number.transform.DOScale(.4f, _feel.NumberOutTime).SetEase(CubicBezier.Ease.AsEase))
                .Join(_number.DOFade(0f, _feel.NumberOutTime).SetEase(CubicBezier.Ease.AsEase))
                .OnComplete(HideNumber);
        }

        private void HideRing() => _ring.enabled = false;
        private void HideNumber() => _number.enabled = false;

        private void Raise()
        {
            _isRaised = true;
            ApplyLayer();
        }

        private void Lower()
        {
            _isRaised = false;
            ApplyLayer();
        }

        private void ApplyLayer()
        {
            int order = (int)ShownLayer;
            _tile.sortingOrder = _tileOrder + order;
            _number.sortingOrder = _numberOrder + order;
            _ring.sortingOrder = _ringOrder + order;
            foreach (CrossView cross in _crosses)
                cross.SetLayer(ShownLayer);
        }

        private void KillMotion()
        {
            _bodyMotion?.Kill();
            _ringMotion?.Kill();
            _numberMotion?.Kill();
        }

        /// <summary>Two in a row, centred; a lone one in the last row stays in the middle.</summary>
        private static Vector2 CrossPosition(int index, int count)
        {
            int rowCount = (count + 1) / 2;
            int row = index / 2;
            int inRow = row == rowCount - 1 && count % 2 == 1 ? 1 : 2;
            return new Vector2((index % 2 - (inRow - 1) * .5f) * CrossStep, ((rowCount - 1) * .5f - row) * CrossStep);
        }

        private static Vector3 RingScale(float width) =>
            Vector3.one * ((BoardMetrics.CellSize + width * 2f) / BoardMetrics.CellSize);

        private static Color WithAlpha(Color color, float alpha)
        {
            color.a = alpha;
            return color;
        }
    }
}
