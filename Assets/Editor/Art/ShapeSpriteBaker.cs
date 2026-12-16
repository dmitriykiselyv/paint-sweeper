using System;
using System.Globalization;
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

        private const float HintStroke = 3f;

        /// <summary>The corner of the hint frame with a piece of its straight sides. The rest of a side is tiled.</summary>
        private const float FrameBorder = 17f;

        private const float FrameRadius = 14f;
        private const float FrameDash = 6f;

        /// <summary>One dash with its gap: the tiled part of a side.</summary>
        private const float FramePeriod = 9f;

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
            BakeHintMarks();
            BakeHintTextGlyphs();
            BakePanel();
            BakeBackgrounds();
            BakeStreak();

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

        private static void BakeHintMarks()
        {
            SaveBoardSprite("hint_shared", TileSize, static p =>
            {
                const float size = TileSize - 8f;
                const float radius = 10f;
                const float middle = size * .5f - HintStroke * .5f;
                const int dotsPerQuarter = 5;

                // A dotted line along the middle of the border, over a faint fill.
                Vector2 corner = Mirror(p);
                float length = QuarterLength(middle, radius - HintStroke * .5f);
                float step = length / dotsPerQuarter;
                float distance = float.MaxValue;
                for (int i = 0; i <= dotsPerQuarter; i++)
                {
                    Vector2 dot = PointOnQuarter(i * step, middle, radius - HintStroke * .5f);
                    distance = Mathf.Min(distance, (corner - dot).magnitude - HintStroke * .5f);
                }

                return new Color(1f, 1f, 1f, Mathf.Max(Coverage(distance * PixelsPerUnit), RoundedBox(p, size, radius) * .16f));
            });

            BakeHintFrame();

            SaveBoardSprite("hint_badge", 32f, static p =>
            {
                float face = RoundedBox(p, 24f, 12f);
                float shadow = Mathf.Clamp01(1f - ((p + new Vector2(0f, 1f)).magnitude - 11f) / 4f) * .3f;
                return Color.Lerp(new Color(.12f, .17f, .27f, shadow), Color.white, face);
            });
            SaveBoardSprite("hint_check", 24f, static p => new Color(1f, 1f, 1f, CheckMark(p, 1f, PixelsPerUnit)));

            // Not in the atlas: stretched over the whole screen, its edges would blend with the neighbours there.
            var white = new Color[16];
            Array.Fill(white, Color.white);
            Save($"{SharedFolder}/solid.png", 4, 4, white, 4, Vector4.zero, mipMaps: false);
        }

        private static void BakeHintFrame()
        {
            const float size = FrameBorder * 2f + FramePeriod;
            const float middle = size * .5f - HintStroke * .5f;
            const float radius = FrameRadius - HintStroke * .5f;
            const int cornerDashes = 3;

            // The corner gets whole dashes between the tiled parts, with the gaps stretched to fit.
            float quarter = QuarterLength(middle, radius);
            float cornerStart = FramePeriod * .5f;
            float cornerStep = (quarter - cornerStart * 2f) / cornerDashes;

            int pixels = Mathf.RoundToInt(size * PixelsPerUnit);
            var colors = new Color[pixels * pixels];
            for (int y = 0; y < pixels; y++)
            {
                for (int x = 0; x < pixels; x++)
                {
                    Vector2 point = (new Vector2(x + .5f, y + .5f) - Vector2.one * (pixels * .5f)) / PixelsPerUnit;
                    float along = PositionOnQuarter(Mirror(point), middle, radius);
                    float fromDash = Mathf.Min(along, quarter - along);
                    for (int dash = 0; dash < cornerDashes; dash++)
                        fromDash = Mathf.Min(fromDash, Mathf.Abs(along - cornerStart - (dash + .5f) * cornerStep));

                    float across = Mathf.Abs(BoxDistance(point, size - HintStroke, radius)) - HintStroke * .5f;
                    float distance = Mathf.Max(across, fromDash - FrameDash * .5f);
                    colors[y * pixels + x] = new Color(1f, 1f, 1f, Coverage(distance * PixelsPerUnit));
                }
            }

            Save($"{BoardFolder}/hint_frame.png", pixels, pixels, colors, PixelsPerUnit,
                Vector4.one * (FrameBorder * PixelsPerUnit), mipMaps: true);
        }

        /// <summary>A colour and a check mark inside the text of a hint, side by side: the sheet of its sprite asset.</summary>
        private static void BakeHintTextGlyphs()
        {
            const int glyphPixels = 128;
            const float pixelsPerUnit = 8f;

            var colors = new Color[glyphPixels * glyphPixels * 2];
            for (int y = 0; y < glyphPixels; y++)
            {
                for (int x = 0; x < glyphPixels; x++)
                {
                    Vector2 point = (new Vector2(x + .5f, y + .5f) - Vector2.one * (glyphPixels * .5f)) / pixelsPerUnit;
                    float shape = Coverage(BoxDistance(point, 13f, 3f) * pixelsPerUnit);
                    float face = Coverage(BoxDistance(point, 10f, 1.5f) * pixelsPerUnit);
                    float brightness = Mathf.Lerp(.84f, 1f, face);
                    colors[y * glyphPixels * 2 + x] = new Color(brightness, brightness, brightness, shape);
                    colors[y * glyphPixels * 2 + glyphPixels + x] = new Color(1f, 1f, 1f, CheckMark(point, .9f, pixelsPerUnit));
                }
            }

            Save($"{SharedFolder}/hint_text_glyphs.png", glyphPixels * 2, glyphPixels, colors, 100, Vector4.zero, mipMaps: false);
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

        private static void BakeStreak()
        {
            const int size = 192;
            const int samples = 4;

            // Cubic curves on a 24 by 24 grid with y down, like the icons of the prototype: a start and three points each.
            Vector2[] flame = Outline("12 2 13 6 18 8.5 18 14.5 18 18.6 15.3 21.5 12 21.5 8.7 21.5 6 18.6 6 14.8 " +
                                      "6 12.2 7.3 10.6 8.4 9.2 8.7 10.8 9.5 11.6 10.3 11.8 9.9 8.5 10.5 4.6 12 2");
            Vector2[] core = Outline("12 12.5 12.6 14.4 14.8 15.2 14.8 17.6 14.8 19.4 13.6 20.6 12 20.6 " +
                                     "10.4 20.6 9.2 19.4 9.2 17.8 9.2 15.8 11.2 14.6 12 12.5");
            Color outside = Parse("#F2702B");
            Color inside = Parse("#FFC83D");

            var colors = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float flameHits = 0f;
                    float coreHits = 0f;
                    for (int i = 0; i < samples * samples; i++)
                    {
                        var offset = new Vector2(i % samples + .5f, i / samples + .5f) / samples;
                        Vector2 point = new Vector2(x + offset.x, size - y - offset.y) * (24f / size);
                        flameHits += IsInside(point, flame) ? 1f : 0f;
                        coreHits += IsInside(point, core) ? 1f : 0f;
                    }

                    Color color = Color.Lerp(outside, inside, coreHits / (samples * samples));
                    color.a = flameHits / (samples * samples);
                    colors[y * size + x] = color;
                }
            }

            Save($"{SharedFolder}/streak_flame.png", size, size, colors, 100, Vector4.zero, mipMaps: true);

            const int glowSize = 128;
            var glow = new Color[glowSize * glowSize];
            for (int y = 0; y < glowSize; y++)
            {
                for (int x = 0; x < glowSize; x++)
                {
                    float distance = (new Vector2(x + .5f, y + .5f) / glowSize - Vector2.one * .5f).magnitude * 2f;
                    float alpha = Mathf.Clamp01(1f - distance);
                    glow[y * glowSize + x] = new Color(1f, 1f, 1f, alpha * alpha);
                }
            }

            Save($"{SharedFolder}/ui_glow.png", glowSize, glowSize, glow, 100, Vector4.zero, mipMaps: false);
        }

        private static Vector2[] Outline(string curves)
        {
            const int steps = 24;

            float[] numbers = Array.ConvertAll(curves.Split(' '), static n => float.Parse(n, CultureInfo.InvariantCulture));
            var points = new Vector2[numbers.Length / 2];
            for (int i = 0; i < points.Length; i++)
                points[i] = new Vector2(numbers[i * 2], numbers[i * 2 + 1]);

            var outline = new Vector2[(points.Length - 1) / 3 * steps];
            for (int i = 0; i < outline.Length; i++)
            {
                int start = i / steps * 3;
                float t = i % steps / (float)steps;
                float rest = 1f - t;
                outline[i] = rest * rest * rest * points[start] + 3f * rest * rest * t * points[start + 1] +
                             3f * rest * t * t * points[start + 2] + t * t * t * points[start + 3];
            }

            return outline;
        }

        private static bool IsInside(Vector2 point, Vector2[] outline)
        {
            bool isInside = false;
            for (int i = 0, j = outline.Length - 1; i < outline.Length; j = i++)
            {
                Vector2 a = outline[i];
                Vector2 b = outline[j];
                if (a.y > point.y != b.y > point.y && point.x < (b.x - a.x) * (point.y - a.y) / (b.y - a.y) + a.x)
                    isInside = !isInside;
            }

            return isInside;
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

        private static float CheckMark(Vector2 point, float scale, float pixelsPerUnit)
        {
            const float halfWidth = 1.15f;

            point /= scale;
            var low = new Vector2(-1.2f, -3.2f);
            float distance = Mathf.Min(SegmentDistance(point, new Vector2(-4.2f, -.2f), low), SegmentDistance(point, low, new Vector2(4.4f, 3.6f)));
            return Coverage((distance - halfWidth) * scale * pixelsPerUnit);
        }

        private static float SegmentDistance(Vector2 point, Vector2 from, Vector2 to)
        {
            Vector2 line = to - from;
            float position = Mathf.Clamp01(Vector2.Dot(point - from, line) / line.sqrMagnitude);
            return (point - from - line * position).magnitude;
        }

        // A rounded box is the same in all four quarters, so a line along it is measured in one: from the middle of the
        // upper side, round the corner, to the middle of the right side.

        private static Vector2 Mirror(Vector2 point) => new Vector2(Mathf.Abs(point.x), Mathf.Abs(point.y));

        private static float QuarterLength(float halfSize, float radius) =>
            (halfSize - radius) * 2f + Mathf.PI * .5f * radius;

        private static Vector2 PointOnQuarter(float along, float halfSize, float radius)
        {
            float straight = halfSize - radius;
            if (along <= straight)
                return new Vector2(along, halfSize);

            float angle = (along - straight) / radius;
            if (angle >= Mathf.PI * .5f)
                return new Vector2(halfSize, straight - (along - straight - Mathf.PI * .5f * radius));

            return new Vector2(straight + Mathf.Sin(angle) * radius, straight + Mathf.Cos(angle) * radius);
        }

        private static float PositionOnQuarter(Vector2 corner, float halfSize, float radius)
        {
            float straight = halfSize - radius;
            if (corner.x <= straight && corner.y >= corner.x)
                return corner.x;
            if (corner.y <= straight)
                return QuarterLength(halfSize, radius) - corner.y;

            return straight + Mathf.Atan2(corner.x - straight, corner.y - straight) * radius;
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
