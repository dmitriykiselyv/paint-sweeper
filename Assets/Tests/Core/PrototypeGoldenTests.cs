using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using App.Core.Board;
using App.Core.Hints;
using App.Core.Levels;
using App.Core.Solving;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace App.Tests.Core
{
    /// <summary>
    /// The port against the prototype: the same level and the same board must give the same answer. The reference
    /// answers come from the prototype's own code, see Tools/prototype-export/goldens.mjs.
    /// </summary>
    [TestFixture]
    public class PrototypeGoldenTests
    {
        private const string GoldenFolder = "Assets/Tests/Golden";
        private const string LevelsFolder = "Assets/App/Content/Levels";
        private const float SpotTolerance = 0.0001f;

        private static readonly Lazy<JObject> Solver = new Lazy<JObject>(static () => Read("solver"));
        private static readonly Lazy<JObject> Hints = new Lazy<JObject>(static () => Read("hints"));
        private static readonly Lazy<JObject> Positions = new Lazy<JObject>(static () => Read("positions"));

        private static IEnumerable<string> LevelIds() => Solver.Value.Properties().Select(static p => p.Name);

        // The first two tutorials have no crosses yet.
        private static IEnumerable<string> LevelIdsWithCrosses() =>
            LevelIds().Where(static id => Hints.Value[id]["wrongCrosses"] != null);

        [Test]
        public void EveryLevelHasReferenceAnswers() => 
            Assert.That((LevelIds().Count(), LevelIdsWithCrosses().Count()), Is.EqualTo((100, 98)));

        [TestCaseSource(nameof(LevelIds))]
        public void TheSolverProvesCellsInTheSameOrder(string id)
        {
            IEnumerable<string> steps = LogicSolver.SolveFromStart(LoadLevel(id))
                .Select(static s => $"{s.Cell}:{s.Color}:{(s.Technique == SolverTechnique.SingleClue ? "T1" : "T2")}");

            Assert.That(steps, Is.EqualTo(Strings(Solver.Value[id])));
        }

        [TestCaseSource(nameof(LevelIds))]
        public void TheStartOfTheLevelIsTheSame(string id)
        {
            JToken golden = Hints.Value[id];
            var board = new BoardState(LoadLevel(id));

            AssertSpot(StartSpotProcessor.FindDensestGroup(board), golden["startSpot"]);
            Assert.That(Pack(LogicSolver.FindMove(board)), Is.EqualTo((string)golden["firstMove"]));
        }

        [TestCaseSource(nameof(LevelIds))]
        public void HintsLeadThroughTheLevelTheSameWay(string id) =>
            AssertPlaythrough(new BoardState(LoadLevel(id)), Hints.Value[id]["steps"]);

        [TestCaseSource(nameof(LevelIdsWithCrosses))]
        public void HintsCopeWithWrongCrossesTheSameWay(string id)
        {
            JToken golden = Hints.Value[id];
            var board = new BoardState(LoadLevel(id));
            AddCrosses(board, (string)golden["wrongCrosses"]);
            AssertPlaythrough(board, golden["stepsWithWrongCrosses"]);
        }

        [TestCaseSource(nameof(LevelIds))]
        public void TheMiddleOfAGameIsTheSame(string id)
        {
            foreach (JToken golden in Positions.Value[id])
            {
                var board = new BoardState(LoadLevel(id));
                foreach (int cell in Numbers((string)golden["painted"]))
                    board.Paint(cell, board.Level.SolutionAt(cell));
                AddCrosses(board, (string)golden["crosses"]);

                Assert.That(PackClueStates(board), Is.EqualTo((string)golden["clueStates"]), "clue states");
                foreach (string blamed in Strings(golden["blamed"]))
                {
                    string[] parts = blamed.Split(':');
                    Assert.That(board.FindBrokenClues(int.Parse(parts[0]), int.Parse(parts[1])),
                        Is.EqualTo(Numbers(parts[2])), $"broken clues for {blamed}");
                }

                AssertSpot(StartSpotProcessor.FindDensestGroup(board), golden["startSpot"]);
                Assert.That(Pack(HintProcessor.FindHint(board)), Is.EqualTo((string)golden["hint"]), "hint");
                Assert.That(Pack(LogicSolver.FindMove(board)), Is.EqualTo((string)golden["move"]), "move");
            }
        }

        private static void AssertPlaythrough(BoardState board, JToken golden)
        {
            var steps = new List<string>();
            for (Hint hint = HintProcessor.FindHint(board); hint != null; hint = HintProcessor.FindHint(board))
            {
                steps.Add(Pack(hint));
                int emptyBefore = board.EmptyCount;
                foreach (int cell in hint.Cells)
                    board.Paint(cell, hint.Color);

                if (board.EmptyCount != emptyBefore - hint.Cells.Count)
                    Assert.Fail($"Step {steps.Count} ({steps[steps.Count - 1]}) hints at a wrong colour or a painted cell.");
            }

            Assert.That(steps, Is.EqualTo(Strings(golden)));
            Assert.That(board.IsSolved, "The hints ended before the level did.");
        }

        private static void AssertSpot((float X, float Y)? spot, JToken golden)
        {
            Assert.That(spot.HasValue, Is.EqualTo(golden.Type != JTokenType.Null), "start spot");
            if (!spot.HasValue)
                return;

            Assert.That(spot.Value.X, Is.EqualTo((float)golden[0]).Within(SpotTolerance));
            Assert.That(spot.Value.Y, Is.EqualTo((float)golden[1]).Within(SpotTolerance));
        }

        private static string Pack(SolverStep? step) => step.HasValue ? $"{step.Value.Cell}:{step.Value.Color}" : null;

        // The same packing as packHint in goldens.mjs.
        private static string Pack(Hint hint)
        {
            if (hint == null)
                return null;

            string kind = hint.Kind == HintKind.Elimination ? "elim" : hint.Kind.ToString().ToLowerInvariant();
            string other = hint.Other == Hint.NoCell ? "" : hint.Other.ToString(CultureInfo.InvariantCulture);
            return string.Join(";", kind, hint.Subject, other, hint.Color, string.Join(",", hint.Cells),
                string.Join(",", hint.Reasons), string.Join(",", hint.Shared), string.Join(",", hint.RuledOutColors));
        }

        private static string PackClueStates(BoardState board) => string.Concat(Enumerable.Range(0, board.Level.CellCount)
            .Where(cell => board.VisibleClueAt(cell).HasValue)
            .Select(cell => char.ToLowerInvariant(board.GetClueState(cell).ToString()[0])));

        private static void AddCrosses(BoardState board, string crosses)
        {
            foreach (string cross in crosses.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string[] parts = cross.Split(':');
                Assert.That(board.ToggleCross(int.Parse(parts[0]), int.Parse(parts[1])));
            }
        }

        private static IEnumerable<string> Strings(JToken array) => array.Select(static t => (string)t);

        private static List<int> Numbers(string list) =>
            list.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries).Select(int.Parse).ToList();

        private static JObject Read(string name) => JObject.Parse(File.ReadAllText($"{GoldenFolder}/{name}.json"));

        private static LevelDefinition LoadLevel(string id) =>
            LevelParser.Parse(File.ReadAllText($"{LevelsFolder}/{id}.json"));
    }
}
