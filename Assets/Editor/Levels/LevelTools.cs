using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using App.Core.Levels;
using App.Core.Tutorial;
using App.Gameplay.Level;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;

namespace App.Editor.Levels
{
    /// <summary>The Levels menu: building the catalog from the prototype export, repainting the pictures, checking the levels.</summary>
    internal static class LevelTools
    {
        private const string MenuRoot = "Levels/";
        private const string CatalogPath = "Assets/App/Settings/LevelCatalog.asset";
        private const string PalettesFolder = "Assets/App/Settings/Palettes";
        private const string LevelsFolder = "Assets/App/Content/Levels";
        private const string TutorialFolder = "Assets/App/Content/Tutorial";
        private const string VictoryFolder = "Assets/App/Content/Victory";

        // Outside Assets on purpose: the sources are drawn in other palettes and must not be imported or built.
        private const string SourceFolder = "ArtSource/Victory";
        private const string SourceCatalog = SourceFolder + "/catalog.json";

        [MenuItem(MenuRoot + "Validate", false, 0)]
        private static void Validate()
        {
            LevelCatalogSO catalog = LoadCatalog();
            List<string> problems = FindProblems(catalog);
            foreach (string problem in problems)
                Debug.LogError($"[Levels] {problem}", catalog);

            if (problems.Count == 0)
                Debug.Log($"[Levels] {catalog.Levels.Count} levels are fine.", catalog);
        }

        /// <summary>Run it after giving a level another palette.</summary>
        [MenuItem(MenuRoot + "Repaint Victory Art", false, 1)]
        private static void RepaintVictoryArt() => BakeVictoryArt(LoadCatalog(), ReadSourceCatalog());

        [MenuItem(MenuRoot + "Rebuild Catalog From Prototype Export", false, 20)]
        private static void RebuildCatalog()
        {
            JObject source = ReadSourceCatalog();
            Dictionary<string, LevelPaletteSO> palettes = source["palettes"]
                .ToDictionary(static p => (string)p["name"], static p => SavePalette((string)p["name"], ReadColors(p["colors"])));

            LevelCatalogSO catalog = LoadOrCreate<LevelCatalogSO>(CatalogPath);
            catalog.Levels = source["levels"].Select(level => new LevelEntry
            {
                Level = Load<TextAsset>($"{LevelsFolder}/{level["id"]}.json"),
                Palette = palettes[(string)level["palette"]],
                Tutorial = AssetDatabase.LoadAssetAtPath<TextAsset>($"{TutorialFolder}/{level["id"]}.json"),
            }).ToList();

            catalog.Tips = Load<TextAsset>($"{TutorialFolder}/free_tips.json");

            BakeVictoryArt(catalog, source);
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Levels] Catalog rebuilt: {catalog.Levels.Count} levels, {palettes.Count} palettes.", catalog);
            Validate();
        }

        internal static List<string> FindProblems(LevelCatalogSO catalog)
        {
            var problems = new List<string>();
            var ids = new HashSet<string>();
            for (int i = 0; i < catalog.Levels.Count; i++)
            {
                LevelEntry entry = catalog.Levels[i];
                string label = $"Level {i + 1}";
                if (entry.Level == null)
                {
                    problems.Add($"{label}: no level file");
                    continue;
                }

                label += $" ({entry.Level.name})";
                if (entry.Palette == null)
                    problems.Add($"{label}: no palette");
                if (entry.VictoryArt == null && !entry.IsTutorial)
                    problems.Add($"{label}: no victory art");

                try
                {
                    LevelDefinition level = LevelParser.Parse(entry.Level.text);
                    if (entry.IsTutorial)
                        TutorialParser.ParseSteps(entry.Tutorial.text, level);
                    problems.AddRange(LevelValidator.Validate(level).Select(problem => $"{label}: {problem}"));
                    if (!ids.Add(level.Id))
                        problems.Add($"{label}: id {level.Id} is used twice");
                }
                catch (FormatException e)
                {
                    problems.Add($"{label}: {e.Message}");
                }
            }

            return problems;
        }

        private static void BakeVictoryArt(LevelCatalogSO catalog, JObject source)
        {
            Dictionary<string, Color32[]> sourcePalettes = source["levels"]
                .Where(static level => level["artPalette"] != null)
                .ToDictionary(static level => (string)level["id"], static level => ReadColors(level["artPalette"]));

            var baked = new List<(LevelEntry Entry, string Path)>();
            foreach (LevelEntry entry in catalog.Levels)
            {
                string id = entry.Level.name;
                if (!sourcePalettes.TryGetValue(id, out Color32[] sourcePalette))
                    continue;

                string path = $"{VictoryFolder}/{id}.png";
                VictoryArtBaker.Bake($"{SourceFolder}/{id}.png", path, sourcePalette, entry.Palette.Colors);
                baked.Add((entry, path));
            }

            AssetDatabase.Refresh();
            foreach ((LevelEntry entry, string path) in baked)
            {
                VictoryArtBaker.ApplyImportSettings(path);
                entry.VictoryArt = Load<Sprite>(path);
            }

            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Levels] {baked.Count} victory pictures painted.");
        }

        private static LevelPaletteSO SavePalette(string name, Color32[] colors)
        {
            LevelPaletteSO palette = LoadOrCreate<LevelPaletteSO>($"{PalettesFolder}/{name}.asset");
            palette.Colors = colors;
            EditorUtility.SetDirty(palette);
            return palette;
        }

        private static Color32[] ReadColors(JToken hexColors) => hexColors.Select(static hex =>
            ColorUtility.TryParseHtmlString((string)hex, out Color color)
                ? (Color32)color
                : throw new FormatException($"{hex} is not a colour.")).ToArray();

        private static JObject ReadSourceCatalog() => JObject.Parse(File.ReadAllText(SourceCatalog));

        private static LevelCatalogSO LoadCatalog() => Load<LevelCatalogSO>(CatalogPath);

        private static T Load<T>(string path) where T : UnityEngine.Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            return asset != null ? asset : throw new FileNotFoundException($"{typeof(T).Name} not found at {path}.");
        }

        private static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null)
                return asset;

            Directory.CreateDirectory(Path.GetDirectoryName(path));
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }
    }
}
