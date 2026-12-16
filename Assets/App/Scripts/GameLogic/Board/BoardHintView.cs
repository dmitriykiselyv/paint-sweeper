using System.Collections.Generic;
using App.Core.Hints;
using App.Gameplay.Config;
using App.Gameplay.Level;
using DG.Tweening;
using UnityEngine;
using Zenject;

namespace App.Gameplay.Board
{
    public class BoardHintView : MonoBehaviour, IBoardHintView
    {
        private static readonly Vector2 CheckMarkOffset = new Vector2(18f, 18f);

        [Tooltip("In the colour of the background, so it is seen only where the board is.")]
        [SerializeField] private SpriteRenderer _veil;

        [Tooltip("Tiled, so the dashes keep their length whatever the size of the frame is.")]
        [SerializeField] private SpriteRenderer _frame;

        [SerializeField] private HintMarkView _paintMarkPrefab;
        [SerializeField] private HintMarkView _sharedMarkPrefab;
        [SerializeField] private HintMarkView _numberMarkPrefab;
        [SerializeField] private HintMarkView _countedMarkPrefab;

        private readonly Dictionary<HintMarkView, List<HintMarkView>> _marks = new Dictionary<HintMarkView, List<HintMarkView>>();

        private FeelConfigSO.HintFeel _feel;
        private LevelPaletteSO _palette;

        [Inject]
        private void Construct(FeelConfigSO feel)
        {
            _feel = feel.Hints;
        }

        private void Awake()
        {
            SetAlpha(_veil, 0f);
            SetAlpha(_frame, 0f);
        }

        private void OnDestroy() => KillFades();

        public void Show(Rect area, LevelPaletteSO palette)
        {
            KillFades();
            _palette = palette;
            _frame.transform.localPosition = area.center;
            _frame.size = area.size;
            _frame.color = palette.Ink;
            SetAlpha(_frame, 0f);

            _veil.DOFade(_feel.VeilAlpha, _feel.VeilTime);
            _frame.DOFade(1f, _feel.FrameTime);
        }

        public void ShowMarks(HintHighlight highlight, int color, int boardWidth)
        {
            Color tile = _palette.Colors[color];
            ShowMarks(_paintMarkPrefab, highlight.ToPaint, boardWidth, Vector2.zero, tile, _feel.PulseTime);
            ShowMarks(_sharedMarkPrefab, highlight.Shared, boardWidth, Vector2.zero, tile, 0f);
            ShowMarks(_numberMarkPrefab, highlight.Numbers, boardWidth, Vector2.zero, _palette.Ink, _feel.OutlineTime);
            ShowMarks(_countedMarkPrefab, highlight.Counted, boardWidth, CheckMarkOffset, _palette.Ink, 0f);
        }

        public void Hide()
        {
            KillFades();
            SetAlpha(_frame, 0f);
            _veil.DOFade(0f, _feel.VeilTime);
            foreach (List<HintMarkView> marks in _marks.Values)
                HideFrom(marks, 0);
        }

        private void ShowMarks(HintMarkView prefab, IReadOnlyList<int> cells, int boardWidth, Vector2 offset, Color color, float beat)
        {
            if (!_marks.TryGetValue(prefab, out List<HintMarkView> marks))
                _marks[prefab] = marks = new List<HintMarkView>();

            for (int i = 0; i < cells.Count; i++)
            {
                if (i == marks.Count)
                    marks.Add(Instantiate(prefab, transform));
                marks[i].Show(BoardMetrics.CenterOfCell(cells[i], boardWidth) + offset, color, beat);
            }

            HideFrom(marks, cells.Count);
        }

        private void KillFades()
        {
            _veil.DOKill();
            _frame.DOKill();
        }

        private static void HideFrom(List<HintMarkView> marks, int index)
        {
            for (int i = index; i < marks.Count; i++)
                marks[i].Hide();
        }

        private static void SetAlpha(SpriteRenderer part, float alpha)
        {
            Color color = part.color;
            color.a = alpha;
            part.color = color;
        }
    }
}
