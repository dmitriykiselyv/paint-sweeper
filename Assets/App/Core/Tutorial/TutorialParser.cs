using System;
using System.Collections.Generic;
using System.Linq;
using App.Core.Board;
using App.Core.Levels;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace App.Core.Tutorial
{
    /// <summary>Reads the guided steps of a level. Throws <see cref="FormatException"/> on a step that cannot work on it.</summary>
    public static class TutorialParser
    {
        public static IReadOnlyList<TutorialStep> ParseSteps(string json, LevelDefinition level)
        {
            JArray items = ReadArray(json, "steps");
            var steps = new List<TutorialStep>(items.Count);
            for (int i = 0; i < items.Count; i++)
            {
                try
                {
                    steps.Add(ReadStep((JObject)items[i], level));
                }
                catch (Exception e) when (e is ArgumentException || e is InvalidCastException || e is InvalidOperationException || e is FormatException)
                {
                    throw new FormatException($"Tutorial of {level.Id}, step {i + 1}: {e.Message}", e);
                }
            }

            return steps;
        }

        /// <summary>One tip for each of the first levels after the tutorial.</summary>
        public static IReadOnlyList<LevelTip> ParseTips(string json) => ReadArray(json, "tips")
            .Select(static tip => new LevelTip(ReadText(tip, "text"), ReadText(tip, "reminder"), (float?)tip["autoHide"] / 1000f ?? 0f))
            .ToList();

        private static TutorialStep ReadStep(JObject source, LevelDefinition level)
        {
            var kind = ReadEnum<TutorialStepKind>(source["type"], "type");
            JToken until = source["until"];
            var step = new TutorialStep
            {
                Kind = kind,
                Text = ReadText(source, "text"),
                Reminder = ReadText(source, "reminder"),
                Color = ReadColor(source["color"], level),
                ColorAfter = ReadColor(source["setColor"], level),
                WaitsForPalette = (bool?)source["palette"] ?? false,
                Subject = ReadCell(source["subject"], level),
                Cell = ReadCell(source["cell"], level),
                Highlight = ReadCells(source["highlight"], level),
            };

            if (step.Subject != TutorialStep.None && !level.ClueAt(step.Subject).HasValue)
                throw new ArgumentException("the subject is not a number.");
            if (step.WaitsForPalette && step.ColorAfter == TutorialStep.None)
                throw new ArgumentException("the palette step does not say which colour to wait for.");

            if (kind == TutorialStepKind.Action)
            {
                step.Move = ReadMove(source["action"], paint: "hold", cross: "tap");
                if (step.Cell == TutorialStep.None)
                    throw new ArgumentException("an action needs a cell.");
            }
            else if (kind == TutorialStepKind.Goal)
            {
                ReadGoal(step, until, level);
            }

            return step;
        }

        private static void ReadGoal(TutorialStep step, JToken until, LevelDefinition level)
        {
            if (until == null)
                throw new ArgumentException("a goal does not say when it is reached.");

            step.GoalCells = ReadCells(until["cells"], level);
            if (step.GoalCells.Count > 0)
            {
                step.Move = ReadMove(until["do"], paint: "paint", cross: "cross");
                return;
            }

            // The state of a number changes with crosses around it.
            step.Move = TutorialMove.Cross;
            step.GoalClue = ReadCell(until["at"], level);
            step.GoalState = ReadEnum<ClueState>(until["state"], "state");
            if (step.GoalClue == TutorialStep.None || step.Subject == TutorialStep.None)
                throw new ArgumentException("a goal needs cells or a number.");
        }

        private static TutorialMove ReadMove(JToken token, string paint, string cross)
        {
            var name = (string)token;
            if (name == paint)
                return TutorialMove.Paint;

            return name == cross ? TutorialMove.Cross : throw new ArgumentException($"unknown move \"{name}\".");
        }

        private static JArray ReadArray(string json, string key)
        {
            try
            {
                return JObject.Parse(json)[key] as JArray ?? throw new FormatException($"\"{key}\" is missing.");
            }
            catch (JsonException e)
            {
                throw new FormatException($"Tutorial is not valid JSON: {e.Message}", e);
            }
        }

        private static string ReadText(JToken source, string key) => (string)source[key] ?? string.Empty;

        private static T ReadEnum<T>(JToken token, string key) where T : struct =>
            Enum.TryParse((string)token, ignoreCase: true, out T value) ? value : throw new ArgumentException($"unknown {key} \"{token}\".");

        private static int ReadColor(JToken token, LevelDefinition level)
        {
            int color = (int?)token ?? TutorialStep.None;
            return color < level.ColorCount ? color : throw new ArgumentException($"there is no colour {color}.");
        }

        private static IReadOnlyList<int> ReadCells(JToken token, LevelDefinition level) =>
            token is JArray cells ? cells.Select(cell => ReadCell(cell, level)).ToList() : (IReadOnlyList<int>)Array.Empty<int>();

        private static int ReadCell(JToken token, LevelDefinition level)
        {
            if (token == null)
                return TutorialStep.None;

            int x = (int)token[0];
            int y = (int)token[1];
            if (x < 0 || y < 0 || x >= level.Width || y >= level.Height || !level.IsInside(y * level.Width + x))
                throw new ArgumentException($"there is no cell ({x},{y}).");

            return y * level.Width + x;
        }
    }
}
