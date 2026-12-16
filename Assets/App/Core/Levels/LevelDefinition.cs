using System;
using System.Collections.Generic;

namespace App.Core.Levels
{
    /// <summary>
    /// An immutable level. Cells are addressed by index <c>y * Width + x</c>, with row 0 at the bottom.
    /// </summary>
    public sealed class LevelDefinition
    {
        public const int NoColor = -1;

        private readonly bool[] _inside;
        private readonly int[] _solution;
        private readonly Clue?[] _clues;
        private readonly int[][] _neighbours;

        public LevelDefinition(string id, string name, int width, int height, int colorCount,
            bool[] inside, int[] solution, Clue?[] clues,
            bool allowsCrosses = true, bool isNameHidden = false, float? fieldDrop = null)
        {
            Id = id;
            Name = name;
            Width = width;
            Height = height;
            ColorCount = colorCount;
            _inside = inside;
            _solution = solution;
            _clues = clues;
            AllowsCrosses = allowsCrosses;
            IsNameHidden = isNameHidden;
            FieldDrop = fieldDrop;
            _neighbours = BuildNeighbours();
        }

        public string Id { get; }
        public string Name { get; }
        public int Width { get; }
        public int Height { get; }
        public int ColorCount { get; }
        public int CellCount => _inside.Length;

        /// <summary>The first two tutorials have not explained crosses yet, so tapping does nothing there.</summary>
        public bool AllowsCrosses { get; }

        public bool IsNameHidden { get; }

        /// <summary>Share of the free height that goes above the board when it stands over the tutorial card. Null is the default.</summary>
        public float? FieldDrop { get; }

        public bool IsInside(int cell) => _inside[cell];
        public int SolutionAt(int cell) => _solution[cell];
        public Clue? ClueAt(int cell) => _clues[cell];

        /// <summary>Neighbours inside the shape, bottom row first. Hints depend on this order.</summary>
        public ReadOnlySpan<int> NeighboursOf(int cell) => _neighbours[cell];

        private int[][] BuildNeighbours()
        {
            var result = new int[CellCount][];
            var buffer = new List<int>(8);
            for (int cell = 0; cell < CellCount; cell++)
            {
                buffer.Clear();
                int x = cell % Width;
                int y = cell / Width;
                for (int ny = y - 1; ny <= y + 1; ny++)
                {
                    for (int nx = x - 1; nx <= x + 1; nx++)
                    {
                        if ((nx == x && ny == y) || nx < 0 || ny < 0 || nx >= Width || ny >= Height)
                            continue;

                        int neighbour = ny * Width + nx;
                        if (_inside[neighbour])
                            buffer.Add(neighbour);
                    }
                }

                result[cell] = buffer.ToArray();
            }

            return result;
        }
    }
}
