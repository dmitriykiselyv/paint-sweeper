using System.Collections.Generic;
using App.Core.Board;
using App.Gameplay.Config;
using App.Gameplay.Level;
using UnityEngine;
using Zenject;

namespace App.Gameplay.Board
{
    public class BoardView : MonoBehaviour, IBoardView
    {
        private static readonly Color EmptyColor = new Color32(0xEC, 0xEB, 0xE7, 0xFF);

        [SerializeField] private TileView _tilePrefab;
        [SerializeField] private HoldRingView _holdRing;

        // Tiles stay between levels: the biggest board has over 300 of them.
        private readonly List<TileView> _tiles = new List<TileView>();

        private FeelConfigSO _feel;
        private TileView[] _tileByCell;
        private BoardState _board;
        private LevelPaletteSO _palette;

        [Inject]
        private void Construct(FeelConfigSO feel)
        {
            _feel = feel;
        }

        public void Build(BoardState board, LevelPaletteSO palette)
        {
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
