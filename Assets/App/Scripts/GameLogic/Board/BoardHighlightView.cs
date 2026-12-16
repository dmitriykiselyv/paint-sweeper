using System.Collections.Generic;
using App.Core.Board;
using App.Gameplay.Config;
using App.Gameplay.Level;
using DG.Tweening;
using UnityEngine;
using Zenject;

namespace App.Gameplay.Board
{
    public class BoardHighlightView : MonoBehaviour, IBoardHighlightView
    {
        private static readonly Vector2 CheckMarkOffset = new Vector2(18f, 18f);

        [Tooltip("In the colour of the background, so it is seen only where the board is.")]
        [SerializeField] private SpriteRenderer _veil;

        [Tooltip("Tiled, so the dashes keep their length whatever the size of the frame is.")]
        [SerializeField] private SpriteRenderer _frame;

        [SerializeField] private CellMarkView _paintMarkPrefab;
        [SerializeField] private CellMarkView _sharedMarkPrefab;
        [SerializeField] private CellMarkView _numberMarkPrefab;
        [SerializeField] private CellMarkView _targetMarkPrefab;
        [SerializeField] private CellMarkView _countedMarkPrefab;

        private readonly Dictionary<CellMarkView, List<CellMarkView>> _marks = new Dictionary<CellMarkView, List<CellMarkView>>();

        private FeelConfigSO.HintFeel _feel;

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

        private void OnDestroy()
        {
            _veil.DOKill();
            _frame.DOKill();
        }

        public void ShowVeil(float alpha)
        {
            _veil.DOKill();
            _veil.DOFade(alpha, _feel.VeilTime);
        }

        public void ShowFrame(Rect area, Color color)
        {
            _frame.DOKill();
            _frame.transform.localPosition = area.center;
            _frame.size = area.size;
            _frame.color = color;
            SetAlpha(_frame, 0f);
            _frame.DOFade(1f, _feel.FrameTime);
        }

        public void ShowMarks(BoardHighlight highlight, int color, LevelPaletteSO palette, int boardWidth)
        {
            Color tile = palette.Colors[color];
            ShowMarks(_paintMarkPrefab, highlight.ToPaint, boardWidth, Vector2.zero, tile, _feel.PulseTime);
            ShowMarks(_sharedMarkPrefab, highlight.Shared, boardWidth, Vector2.zero, tile, 0f);
            ShowMarks(_numberMarkPrefab, highlight.Numbers, boardWidth, Vector2.zero, palette.Ink, _feel.OutlineTime);
            ShowMarks(_targetMarkPrefab, highlight.Targets, boardWidth, Vector2.zero, palette.Ink, _feel.OutlineTime);
            ShowMarks(_countedMarkPrefab, highlight.Counted, boardWidth, CheckMarkOffset, palette.Ink, 0f);
        }

        public void Hide()
        {
            ShowVeil(0f);
            _frame.DOKill();
            SetAlpha(_frame, 0f);
            foreach (List<CellMarkView> marks in _marks.Values)
                HideFrom(marks, 0);
        }

        private void ShowMarks(CellMarkView prefab, IReadOnlyList<int> cells, int boardWidth, Vector2 offset, Color color, float beat)
        {
            if (!_marks.TryGetValue(prefab, out List<CellMarkView> marks))
                _marks[prefab] = marks = new List<CellMarkView>();

            for (int i = 0; i < cells.Count; i++)
            {
                if (i == marks.Count)
                    marks.Add(Instantiate(prefab, transform));
                marks[i].Show(BoardMetrics.CenterOfCell(cells[i], boardWidth) + offset, color, beat);
            }

            HideFrom(marks, cells.Count);
        }

        private static void HideFrom(List<CellMarkView> marks, int index)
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
