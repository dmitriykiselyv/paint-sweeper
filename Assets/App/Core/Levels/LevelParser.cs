using System;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace App.Core.Levels
{
    /// <summary>
    /// Reads a level file. Throws <see cref="FormatException"/> when the file cannot be turned into a board at all;
    /// whether the board makes a fair puzzle is for <see cref="LevelValidator"/> to say.
    /// </summary>
    /// <remarks>
    /// Goes through <see cref="JObject"/> instead of mapping onto a class: reflection-based mapping is what IL2CPP
    /// code stripping breaks, and only in a player build.
    /// </remarks>
    public static class LevelParser
    {
        public static LevelDefinition Parse(string json)
        {
            JObject root;
            try
            {
                root = JObject.Parse(json);
            }
            catch (JsonException e)
            {
                throw new FormatException($"Level is not valid JSON: {e.Message}", e);
            }

            string id = (string)root["id"] ?? throw new FormatException("Level has no id.");
            try
            {
                return Build(id, root);
            }
            catch (Exception e) when (e is ArgumentException || e is InvalidCastException || e is FormatException || e is OverflowException)
            {
                throw new FormatException($"Level {id}: {e.Message}", e);
            }
        }

        private static LevelDefinition Build(string id, JObject root)
        {
            int width = Required<int>(root, "width");
            int height = Required<int>(root, "height");
            if (width <= 0 || height <= 0)
                throw new ArgumentException($"size {width}x{height} is not a board.");

            return new LevelDefinition(id, Required<string>(root, "name"), width, height, Required<int>(root, "colors"),
                ReadMask(root, width, height), ReadSolution(root, width, height), ReadClues(root, width, height),
                allowsCrosses: !Optional(root, "noCross", false),
                isNameHidden: Optional(root, "hideName", false),
                fieldDrop: Optional<float?>(root, "fieldDrop", null));
        }

        private static bool[] ReadMask(JObject root, int width, int height)
        {
            JArray rows = Rows(root, "mask", height);
            var inside = new bool[width * height];
            for (int y = 0; y < height; y++)
            {
                var row = (string)rows[y];
                if (row == null || row.Length != width)
                    throw new ArgumentException($"mask row {y} must be {width} characters.");

                for (int x = 0; x < width; x++)
                    inside[y * width + x] = row[x] == '1';
            }

            return inside;
        }

        private static int[] ReadSolution(JObject root, int width, int height)
        {
            JArray rows = Rows(root, "solution", height);
            var solution = new int[width * height];
            for (int y = 0; y < height; y++)
            {
                if (!(rows[y] is JArray row) || row.Count != width)
                    throw new ArgumentException($"solution row {y} must have {width} numbers.");

                for (int x = 0; x < width; x++)
                    solution[y * width + x] = (int)row[x];
            }

            return solution;
        }

        private static Clue?[] ReadClues(JObject root, int width, int height)
        {
            if (!(root["clues"] is JArray items))
                throw new ArgumentException("no clues.");

            var clues = new Clue?[width * height];
            foreach (JToken token in items)
            {
                if (!(token is JObject item))
                    throw new ArgumentException("a clue is not an object.");

                int x = Required<int>(item, "x");
                int y = Required<int>(item, "y");
                if (x < 0 || y < 0 || x >= width || y >= height)
                    throw new ArgumentException($"clue ({x},{y}) is off the board.");

                int cell = y * width + x;
                if (clues[cell].HasValue)
                    throw new ArgumentException($"two clues at ({x},{y}).");

                clues[cell] = new Clue(Required<int>(item, "color"), Required<int>(item, "num"), Optional(item, "latent", false));
            }

            return clues;
        }

        private static JArray Rows(JObject root, string key, int height)
        {
            if (!(root[key] is JArray rows) || rows.Count != height)
                throw new ArgumentException($"{key} must have {height} rows.");

            return rows;
        }

        private static T Required<T>(JObject source, string key)
        {
            JToken token = source[key];
            if (token == null || token.Type == JTokenType.Null)
                throw new ArgumentException($"\"{key}\" is missing.");

            return token.Value<T>();
        }

        private static T Optional<T>(JObject source, string key, T fallback)
        {
            JToken token = source[key];
            return token == null || token.Type == JTokenType.Null ? fallback : token.Value<T>();
        }
    }
}
