using System;
using App.Core.Board;
using App.Core.Levels;
using App.Gameplay.Config;
using App.Gameplay.Level.Signals;
using App.Gateways.User;
using Zenject;

namespace App.Gameplay.Level
{
    public class LevelSessionService : ILevelSessionService
    {
        private readonly LevelCatalogSO _catalog;
        private readonly IGameConfigProvider _config;
        private readonly SignalBus _signalBus;

        public LevelSessionService(LevelCatalogSO catalog, IGameConfigProvider config, SignalBus signalBus)
        {
            _catalog = catalog;
            _config = config;
            _signalBus = signalBus;
        }

        public int LevelIndex { get; private set; } = -1;
        public int LevelNumber => LevelIndex + 1;
        public LevelEntry Entry { get; private set; }
        public BoardState Board { get; private set; }
        public int Hearts { get; private set; }
        public int SelectedColor { get; private set; }
        public bool IsPlaying { get; private set; }

        public void StartLevel(int index, LevelSnapshot snapshot = null)
        {
            if (index < 0 || index >= _catalog.Levels.Count)
                throw new ArgumentOutOfRangeException(nameof(index), index, $"The catalog has {_catalog.Levels.Count} levels.");

            LevelEntry entry = _catalog.Levels[index];
            LevelDefinition level = LevelParser.Parse(entry.Level.text);

            LevelIndex = index;
            Entry = entry;
            Board = snapshot == null ? new BoardState(level) : new BoardState(level, snapshot.Board);
            Hearts = snapshot?.Hearts ?? _config.Config.MaxHearts;
            SelectedColor = FindFirstColor(level);
            IsPlaying = Hearts > 0;
            _signalBus.Fire(new LevelStartedSignal { LevelIndex = index, IsResumed = snapshot != null });
            if (!IsPlaying)
                _signalBus.Fire(new LevelFailedSignal { LevelIndex = index, IsResumed = true });
        }

        public LevelSnapshot CreateSnapshot() => new LevelSnapshot
        {
            LevelId = Board.Level.Id,
            Hearts = Hearts,
            Board = Board.CreateSnapshot(),
        };

        public void SelectColor(int color)
        {
            if (Board == null || color < 0 || color >= Board.Level.ColorCount || color == SelectedColor)
                return;

            SelectedColor = color;
            _signalBus.Fire(new ColorSelectedSignal { Color = color });
        }

        public void Paint(int cell)
        {
            if (!IsPlaying)
                return;

            PaintResult result = Board.Paint(cell, SelectedColor);
            if (result == PaintResult.Ignored)
                return;

            if (result == PaintResult.Wrong)
            {
                HandleMistake(cell);
                return;
            }

            // Set before any signal goes out, so nobody who reacts to the last cell can still make a move.
            IsPlaying = !Board.IsSolved;
            _signalBus.Fire(new CellPaintedSignal
            {
                Cell = cell,
                IsNumberRevealed = result == PaintResult.PaintedWithNumber,
            });

            if (Board.IsSolved)
                _signalBus.Fire(new LevelCompletedSignal { LevelIndex = LevelIndex, LastCell = cell });
        }

        public void ToggleCross(int cell)
        {
            if (IsPlaying && Board.ToggleCross(cell, SelectedColor))
                _signalBus.Fire(new CellCrossedSignal { Cell = cell });
        }

        public void Revive(bool isFree)
        {
            if (Board == null || IsPlaying || Board.IsSolved)
                return;

            int previous = Hearts;
            Hearts = _config.Config.Revive.Hearts;
            IsPlaying = true;
            _signalBus.Fire(new HeartsChangedSignal { Previous = previous, Current = Hearts });
            _signalBus.Fire(new LevelRevivedSignal { IsFree = isFree });
        }

        private void HandleMistake(int cell)
        {
            int previous = Hearts;

            // The tutorial explains the rules, so mistakes are free there.
            if (!Entry.IsTutorial)
                Hearts--;

            // The prototype keeps taking crosses until its lose screen shows up; here the last heart ends the level at once.
            IsPlaying = Hearts > 0;
            _signalBus.Fire(new MistakeMadeSignal { Cell = cell, Color = SelectedColor });
            if (Hearts != previous)
                _signalBus.Fire(new HeartsChangedSignal { Previous = previous, Current = Hearts });
            if (!IsPlaying)
                _signalBus.Fire(new LevelFailedSignal { LevelIndex = LevelIndex });
        }

        /// <summary>When every number has one colour, it is chosen right away: otherwise the very first move costs a heart.</summary>
        private static int FindFirstColor(LevelDefinition level)
        {
            int found = LevelDefinition.NoColor;
            for (int cell = 0; cell < level.CellCount; cell++)
            {
                if (!(level.ClueAt(cell) is { } clue) || clue.Color == found)
                    continue;
                if (found != LevelDefinition.NoColor)
                    return 0;

                found = clue.Color;
            }

            return Math.Max(found, 0);
        }
    }
}
