using System;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore;
using UnityEngine.TextCore.LowLevel;
using Object = UnityEngine.Object;

namespace App.Editor.Art
{
    /// <summary>
    /// Draws the simple shapes of the game into PNG files: tiles, digits, crosses, rounded UI panels. The prototype draws
    /// them with CSS, so the source is a few numbers and not a picture. All are white and get their colour in the game.
    /// </summary>
    internal static class ShapeSpriteBaker
    {
        private const string BoardFolder = "Assets/App/UI/Sprites/Board";
        private const string SharedFolder = "Assets/App/UI/Sprites/Shared";
        private const string DigitFontPath = "Assets/App/Content/Fonts/Rubik-ExtraBold.ttf";

        // Enough for the largest zoom on a 1080 px wide screen. Mip maps cover the rest of the way down.
        private const int PixelsPerUnit = 6;

        private const float TileSize = 44f;
        private const float TileRadius = 10f;

        /// <summary>The lower edge of a painted tile: a step down in brightness that makes it look like a key.</summary>
        private const float TileEdge = 4f;

        private const float TileEdgeBrightness = .8f;

        private const float ChipSize = 12f;
        private const float ChipRadius = 3f;

        /// <summary>Without an outline a light chip is lost on a light empty cell.</summary>
        private const float ChipOutline = 1.4f;

        private const float ChipOutlineBrightness = .55f;

        private const float DigitFontSize = 19f;
        private const int MaxDigit = 8;

        private const int PanelRadius = 64;
        private const int PanelPixelsPerUnit = 400;

        [MenuItem("Art/Bake Shape Sprites")]
        private static void Bake()
        {
            Directory.CreateDirectory(BoardFolder);
            Directory.CreateDirectory(SharedFolder);

            SaveBoardSprite("tile_empty", TileSize, static p => new Color(1f, 1f, 1f, RoundedBox(p, TileSize, TileRadius)));
            SaveBoardSprite("tile_painted", TileSize, static p =>
            {
                float face = RoundedBox(p - new Vector2(0f, TileEdge), TileSize, TileRadius);
                float brightness = Mathf.Lerp(TileEdgeBrightness, 1f, face);
                return new Color(brightness, brightness, brightness, RoundedBox(p, TileSize, TileRadius));
            });
            SaveBoardSprite("cross_chip", ChipSize, static p =>
            {
                float face = RoundedBox(p, ChipSize - ChipOutline * 2f, ChipRadius - ChipOutline);
                float brightness = Mathf.Lerp(ChipOutlineBrightness, 1f, face);
                return new Color(brightness, brightness, brightness, RoundedBox(p, ChipSize, ChipRadius));
            });
            SaveBoardSprite("cross_mark", ChipSize, static p => new Color(1f, 1f, 1f, Cross(p, 2.1f, .75f)));
            BakeDigits();
            BakePanel();
            BakeBackgrounds();

            AssetDatabase.Refresh();
            Debug.Log("[Art] Shape sprites are baked.");
        }

        private static void SaveBoardSprite(string name, float size, Func<Vector2, Color> shade)
        {
            // A unit of empty space on each side, so that the soft edge is not cut off.
            int pixels = Mathf.RoundToInt((size + 2f) * PixelsPerUnit);
            var colors = new Color[pixels * pixels];
            for (int y = 0; y < pixels; y++)
            {
                for (int x = 0; x < pixels; x++)
                    colors[y * pixels + x] = shade((new Vector2(x + .5f, y + .5f) - Vector2.one * (pixels * .5f)) / PixelsPerUnit);
            }

            Save($"{BoardFolder}/{name}.png", pixels, pixels, colors, PixelsPerUnit, Vector4.zero, mipMaps: true);
        }

        /// <summary>
        /// Digits are sprites and not text: they share the atlas with the tiles, and a board with a hundred numbers stays
        /// one batch.
        /// </summary>
        private static void BakeDigits()
        {
            var font = AssetDatabase.LoadAssetAtPath<Font>(DigitFontPath);
            int fontPixels = Mathf.RoundToInt(DigitFontSize * PixelsPerUnit);
            TMP_FontAsset raster = TMP_FontAsset.CreateFontAsset(font, fontPixels, 2, GlyphRenderMode.SMOOTH, 1024, 1024);
            try
            {
                raster.TryAddCharacters("012345678");
                for (int digit = 0; digit <= MaxDigit; digit++)
                    BakeDigit(raster, digit);
            }
            finally
            {
                Object.DestroyImmediate(raster);
            }
        }

        private static void BakeDigit(TMP_FontAsset raster, int digit)
        {
            const int margin = PixelsPerUnit;

            GlyphRect rect = raster.characterLookupTable[(uint)('0' + digit)].glyph.glyphRect;
            Color32[] atlas = raster.atlasTextures[0].GetPixels32();
            int atlasWidth = raster.atlasTextures[0].width;
            int width = rect.width + margin * 2;
            int height = rect.height + margin * 2;
            var colors = new Color[width * height];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    bool isInside = x >= margin && y >= margin && x < width - margin && y < height - margin;
                    byte alpha = isInside ? atlas[(rect.y + y - margin) * atlasWidth + rect.x + x - margin].a : (byte)0;
                    colors[y * width + x] = new Color32(255, 255, 255, alpha);
                }
            }

            Save($"{BoardFolder}/digit_{digit}.png", width, height, colors, PixelsPerUnit, Vector4.zero, mipMaps: true);
        }

        /// <summary>One rounded panel for the whole UI, stretched by its middle. The radius is set by the image's multiplier.</summary>
        private static void BakePanel()
        {
            const int middle = 4;
            const int size = PanelRadius * 2 + middle;

            var colors = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    var point = new Vector2(x + .5f - size * .5f, y + .5f - size * .5f);
                    colors[y * size + x] = new Color(1f, 1f, 1f, Coverage(BoxDistance(point, size, PanelRadius)));
                }
            }

            Save($"{SharedFolder}/ui_rounded.png", size, size, colors, PanelPixelsPerUnit, Vector4.one * PanelRadius, mipMaps: false);
        }

        /// <summary>Small on purpose: a gradient loses nothing when it is stretched over the screen.</summary>
        private static void BakeBackgrounds()
        {
            SaveBackground("bg_win", static point =>
            {
                var fromCenter = new Vector2((point.x - .5f) / 1.1f, (point.y - .7f) / .7f);
                return ThreeStops(fromCenter.magnitude, .5f, "#FFF7E8", "#FFE9F1", "#E9F7F2");
            });
            SaveBackground("bg_lose", static point => ThreeStops(1f - point.y, .48f, "#3B3760", "#3A2747", "#2E1426"));
        }

        /// <param name="shade">Takes a point from the bottom left corner, 0 to 1.</param>
        private static void SaveBackground(string name, Func<Vector2, Color> shade)
        {
            const int width = 64;
            const int height = 128;

            var colors = new Color[width * height];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                    colors[y * width + x] = shade(new Vector2((x + .5f) / width, (y + .5f) / height));
            }

            Save($"{SharedFolder}/{name}.png", width, height, colors, 100, Vector4.zero, mipMaps: false);
        }

        private static Color ThreeStops(float position, float middle, string from, string through, string to) =>
            position < middle
                ? Color.Lerp(Parse(from), Parse(through), position / middle)
                : Color.Lerp(Parse(through), Parse(to), (position - middle) / (1f - middle));

        private static Color Parse(string html) =>
            ColorUtility.TryParseHtmlString(html, out Color color) ? color : throw new FormatException(html);

        private static float RoundedBox(Vector2 point, float size, float radius) =>
            Coverage(BoxDistance(point, size, radius) * PixelsPerUnit);

        private static float Cross(Vector2 point, float arm, float halfWidth)
        {
            // Both strokes are the same one mirrored, so a single diagonal is measured.
            var corner = new Vector2(Mathf.Abs(point.x), Mathf.Abs(point.y));
            float along = Mathf.Min((corner.x + corner.y) * .5f, arm);
            return Coverage(((corner - new Vector2(along, along)).magnitude - halfWidth) * PixelsPerUnit);
        }

        private static float BoxDistance(Vector2 point, float size, float radius)
        {
            float x = Mathf.Abs(point.x) - size * .5f + radius;
            float y = Mathf.Abs(point.y) - size * .5f + radius;
            return new Vector2(Mathf.Max(x, 0f), Mathf.Max(y, 0f)).magnitude + Mathf.Min(Mathf.Max(x, y), 0f) - radius;
        }

        /// <param name="distance">Pixels from the edge, negative inside.</param>
        private static float Coverage(float distance) => Mathf.Clamp01(.5f - distance);

        private static void Save(string path, int width, int height, Color[] colors, int pixelsPerUnit, Vector4 border, bool mipMaps)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.SetPixels(colors);
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);

            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = pixelsPerUnit;
            importer.spriteBorder = border;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = mipMaps;
            importer.textureCompression = TextureImporterCompression.Uncompressed;

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
        }
    }
}
