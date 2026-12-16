using System.Collections.Generic;
using App.Core.Board;
using App.Gameplay.Config;
using App.Gameplay.Level;
using App.Utils;
using DG.Tweening;
using UnityEngine;
using Zenject;

namespace App.Gameplay.Board
{
    public class BoardView : MonoBehaviour, IBoardView
    {
        private static readonly Color EmptyColor = new Color32(0xEC, 0xEB, 0xE7, 0xFF);
        private static readonly CubicBezier WaveEase = new CubicBezier(.34f, 1.6f, .5f, 1f);

        [SerializeField] private TileView _tilePrefab;
        [SerializeField] private HoldRingView _holdRing;
        [SerializeField] private WaveRingsView _waveRings;
        [SerializeField] private PaintSplashView _splash;

        // Tiles stay between levels: the biggest board has over 300 of them.
        private readonly List<TileView> _tiles = new List<TileView>();

        private FeelConfigSO _feel;
        private TileView[] _tileByCell;
        private BoardState _board;
        private LevelPaletteSO _palette;
        private Tween _wave;

        [Inject]
        private void Construct(FeelConfigSO feel)
        {
            _feel = feel;
        }

        private void OnDestroy() => _wave?.Kill();

        public void Build(BoardState board, LevelPaletteSO palette)
        {
            _wave?.Kill();
            gameObject.SetActive(true);
            _board = board;
            _palette = palette;
            _tileByCell = new TileView[board.Level.CellCount];
            _holdRing.Hide();

            int used = 0;
            for (int cell = 0; cell < board.Level.CellCount; cell++)
            {
                if (!board.Level.IsInside(cell))
                    continue;

                if (used == _tiles.Count)
                    _tiles.Add(Instantiate(_tilePrefab, transform));

                TileView tile = _tiles[used++];
                tile.ResetTo(PositionOf(cell), _feel.Tiles);
                _tileByCell[cell] = tile;
                Refresh(cell);
            }

            for (int i = used; i < _tiles.Count; i++)
                _tiles[i].gameObject.SetActive(false);
        }

        public void RefreshAround(int cell)
        {
            Refresh(cell);
            foreach (int neighbour in _board.Level.NeighboursOf(cell))
                Refresh(neighbour);
        }

        public void PlayPlaced(int cell, bool isNumberRevealed)
        {
            TileView tile = _tileByCell[cell];
            if (_feel.Tiles.HasSplash)
                PlaySplash(cell);
            else
                tile.PlayPlaced();

            if (isNumberRevealed)
                tile.PlayRevealRing();
        }

        public void PlayMistake(int cell, IReadOnlyList<int> brokenClues)
        {
            _tileByCell[cell].PlayMistake(0f);
            for (int i = 0; i < brokenClues.Count; i++)
                _tileByCell[brokenClues[i]].PlayMistake(_feel.Tiles.BrokenClueDelay);
        }

        /// <summary>One tween drives all the tiles: a tween for each would be a thousand of them on the biggest shape.</summary>
        public void PlayWave(int lastCell, float boardScale)
        {
            FeelConfigSO.WinFeel feel = _feel.Win;
            Vector2 start = PositionOf(lastCell);
            float farthest = 0f;
            for (int i = 0; i < _tileByCell.Length; i++)
            {
                if (_tileByCell[i] == null)
                    continue;

                _tileByCell[i].StopBody();
                farthest = Mathf.Max(farthest, DistanceInCells(start, i));
            }

            float step = Mathf.Min(feel.WaveStep, feel.LongestWave / Mathf.Max(1f, farthest));
            float duration = farthest * step + feel.WaveTime;
            _wave?.Kill();
            _wave = DOVirtual.Float(0f, duration, duration, time => ShowWave(start, step, time)).SetEase(Ease.Linear);
            _waveRings.Play(start, 1f / boardScale);
        }

        public void Hide()
        {
            _wave?.Kill();
            gameObject.SetActive(false);
        }

        public void PlayNudge(int cell) => _tileByCell[cell].PlayNudge();

        public void ShowHighlight(BoardHighlight highlight)
        {
            ClearHighlight();
            SetLayer(highlight.ToPaint, TileLayer.Lit);
            SetLayer(highlight.Shared, TileLayer.Lit);
            SetLayer(highlight.Counted, TileLayer.Lit);
            SetLayer(highlight.Lit, TileLayer.Lit);

            // Last: a number can be one of the counted cells too.
            SetLayer(highlight.Numbers, TileLayer.Subject);
            SetLayer(highlight.Targets, TileLayer.Subject);
        }

        public void ClearHighlight()
        {
            foreach (TileView tile in _tiles)
                tile.SetLayer(TileLayer.Board);
        }

        public void ShowHold(int cell, int color) => _holdRing.Show(PositionOf(cell), _palette.Colors[color],
            _feel.Gestures.HoldTime, _tileByCell[cell].Layer);

        public void HideHold() => _holdRing.Hide();

        private void PlaySplash(int cell)
        {
            Vector2 center = PositionOf(cell);
            _tileByCell[cell].PlaySplash();
            _splash.Play(center, _palette.Colors[_board.ColorAt(cell)], _feel.Tiles.SplashTime);
            foreach (int neighbour in _board.Level.NeighboursOf(cell))
                _tileByCell[neighbour].PlayPush((PositionOf(neighbour) - center) / BoardMetrics.Step * _feel.Tiles.PushDistance);
        }

        private void ShowWave(Vector2 start, float step, float time)
        {
            const float peak = .35f;

            for (int i = 0; i < _tileByCell.Length; i++)
            {
                if (_tileByCell[i] == null)
                    continue;

                float progress = Mathf.Clamp01((time - DistanceInCells(start, i) * step) / _feel.Win.WaveTime);
                float swell = progress < peak
                    ? WaveEase.Evaluate(progress / peak)
                    : 1f - WaveEase.Evaluate((progress - peak) / (1f - peak));
                _tileByCell[i].SetBodyScale(1f + (_feel.Win.WaveScale - 1f) * swell);
            }
        }

        private float DistanceInCells(Vector2 start, int cell) => (PositionOf(cell) - start).magnitude / BoardMetrics.Step;

        private void SetLayer(IReadOnlyList<int> cells, TileLayer layer)
        {
            for (int i = 0; i < cells.Count; i++)
                _tileByCell[cells[i]].SetLayer(layer);
        }

        private void Refresh(int cell)
        {
            TileView tile = _tileByCell[cell];
            if (_board.IsEmpty(cell))
            {
                tile.ShowEmpty(EmptyColor);
                ShowCrosses(cell, tile);
                return;
            }

            int color = _board.ColorAt(cell);
            tile.ShowPainted(_palette.Colors[color]);
            if (_board.VisibleClueAt(cell) is { } clue)
                tile.ShowNumber(clue.Number, _palette.TextColorOn(color), _board.GetClueState(cell), appears: clue.IsLatent);
        }

        private void ShowCrosses(int cell, TileView tile)
        {
            int count = 0;
            for (int color = 0; color < _board.Level.ColorCount; color++)
            {
                if (_board.HasCross(cell, color))
                    count++;
            }

            int index = 0;
            for (int color = 0; color < _board.Level.ColorCount; color++)
            {
                if (_board.HasCross(cell, color))
                    tile.ShowCross(index++, count, _palette.Colors[color], _palette.TextColorOn(color));
            }

            tile.HideCrossesFrom(count);
        }

        private Vector2 PositionOf(int cell) => BoardMetrics.CenterOfCell(cell, _board.Level.Width);
    }
}
