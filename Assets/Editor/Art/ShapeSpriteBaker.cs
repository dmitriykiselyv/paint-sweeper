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

        private const float DigitFontSize = 23f;
        private const int MaxDigit = 8;

        private const int GlyphPixels = 128;
        private const float GlyphPixelsPerUnit = 8f;

        private const int PanelRadius = 64;
        private const int PanelPixelsPerUnit = 400;

        private static readonly Rect GlyphRect = new Rect(-8f, -8f, 16f, 16f);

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
            SaveBoardSprite("cross_mark", ChipSize, static p => new Color(1f, 1f, 1f, Cross(p, 2.1f, .75f, PixelsPerUnit)));
            BakeDigits();
            BakeHintMarks();
            BakeTextGlyphs();
            BakeTutorialShapes();
            BakePanel();
            BakeBackgrounds();
            BakeStreak();
            BakeCelebration();
            BakeWinButton();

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

        /// <summary>
        /// Small pictures inside the text of cards, side by side: the sheet of the sprite asset "Text Glyphs". The order is
        /// the order of its glyphs.
        /// </summary>
        private static void BakeTextGlyphs()
        {
            Texture2D hand = LoadPicture("Assets/App/UI/Sprites/Tutorial/tutorial_hand.png");
            Texture2D zoomFill = LoadPicture("Assets/App/UI/Sprites/Hud/hud_icon_zoom_fill.png");
            Texture2D zoomLine = LoadPicture("Assets/App/UI/Sprites/Hud/hud_icon_zoom_line.png");
            Texture2D hintFill = LoadPicture("Assets/App/UI/Sprites/Hud/hud_icon_hint_fill.png");
            Texture2D hintLine = LoadPicture("Assets/App/UI/Sprites/Hud/hud_icon_hint_line.png");
            Texture2D heart = LoadPicture("Assets/App/UI/Sprites/Hud/hud_icon_heart.png");
            Color ink = Parse("#34121F");
            Color accent = Parse("#E32D53");

            // Points are in units of the text, 16 to a glyph, from its middle.
            var fingertip = new Vector2(-.8f, 3.4f);
            var handPlace = new Rect(-6.6f, -9f, 13f, 13f);
            var glyphs = new Func<Vector2, Color>[]
            {
                static p =>
                {
                    float face = Coverage(BoxDistance(p, 10f, 1.5f) * GlyphPixelsPerUnit);
                    float brightness = Mathf.Lerp(.84f, 1f, face);
                    return new Color(brightness, brightness, brightness, Coverage(BoxDistance(p, 13f, 3f) * GlyphPixelsPerUnit));
                },
                static p => new Color(1f, 1f, 1f, CheckMark(p, .9f, GlyphPixelsPerUnit)),
                p => Over(Sample(hand, p, handPlace), Tinted(accent, Ring(p - fingertip, 3.1f, .75f))),
                p => Over(Sample(hand, p, handPlace), Tinted(accent, Rays(p - fingertip))),
                p => Over(Tinted(ink, Sample(zoomLine, p, GlyphRect).a), Tinted(ink, Sample(zoomFill, p, GlyphRect).a * .2f)),
                p => Over(Tinted(accent, Sample(hintLine, p, GlyphRect).a), Tinted(accent, Sample(hintFill, p, GlyphRect).a * .28f)),
                p => Tinted(Parse("#F0506A"), Sample(heart, p, new Rect(-7f, -7f, 14f, 14f)).a),
                p => Tinted(ink, Cross(p, 3.6f, .95f, GlyphPixelsPerUnit)),
            };

            int width = GlyphPixels * glyphs.Length;
            var colors = new Color[width * GlyphPixels];
            for (int y = 0; y < GlyphPixels; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    var pixel = new Vector2(x % GlyphPixels + .5f, y + .5f);
                    Vector2 point = (pixel - Vector2.one * (GlyphPixels * .5f)) / GlyphPixelsPerUnit;
                    colors[y * width + x] = glyphs[x / GlyphPixels](point);
                }
            }

            Save($"{SharedFolder}/text_glyphs.png", width, GlyphPixels, colors, 100, Vector4.zero, mipMaps: false);
            foreach (Texture2D picture in new[] { hand, zoomFill, zoomLine, hintFill, hintLine, heart })
                Object.DestroyImmediate(picture);
        }

        private static void BakeTutorialShapes()
        {
            const int ringSize = 192;
            const float ringWidth = 20f;
            const int outlineSize = PanelRadius * 2 + 4;
            const float outlineWidth = 7f;

            var ring = new Color[ringSize * ringSize];
            for (int i = 0; i < ring.Length; i++)
            {
                Vector2 point = new Vector2(i % ringSize + .5f, i / ringSize + .5f) - Vector2.one * (ringSize * .5f);
                float distance = Mathf.Abs(point.magnitude - (ringSize - ringWidth) * .5f + 1f) - ringWidth * .5f;
                ring[i] = new Color(1f, 1f, 1f, Coverage(distance));
            }

            Save($"{SharedFolder}/ui_ring.png", ringSize, ringSize, ring, 100, Vector4.zero, mipMaps: true);

            var outline = new Color[outlineSize * outlineSize];
            for (int i = 0; i < outline.Length; i++)
            {
                Vector2 point = new Vector2(i % outlineSize + .5f, i / outlineSize + .5f) - Vector2.one * (outlineSize * .5f);
                float distance = BoxDistance(point, outlineSize, PanelRadius);
                outline[i] = new Color(1f, 1f, 1f, Coverage(Mathf.Max(distance, -distance - outlineWidth)));
            }

            Save($"{SharedFolder}/ui_outline.png", outlineSize, outlineSize, outline, PanelPixelsPerUnit, Vector4.one * PanelRadius, mipMaps: false);
        }

        /// <summary>The win: rays behind the picture, confetti, the rings of the wave, drops of paint, the light on a button.</summary>
        private static void BakeCelebration()
        {
            // Eleven degrees of light in every twenty four: the turn has to come out even.
            BakeSquare($"{SharedFolder}/ui_rays.png", 512, mipMaps: false, static p =>
            {
                const float period = 24f;
                const float beam = 11f;

                float distance = p.magnitude;
                float angle = Mathf.Repeat(Mathf.Atan2(p.y, p.x) * Mathf.Rad2Deg, period);
                float fromEdge = (Mathf.Abs(angle - beam * .5f) - beam * .5f) * Mathf.Deg2Rad * distance;
                return Coverage(fromEdge) * Mathf.InverseLerp(188f, 65f, distance);
            });
            BakeSquare($"{BoardFolder}/wave_ring.png", 512, mipMaps: true, static p => Coverage(Mathf.Abs(p.magnitude - 251f) - 2.5f));
            BakeSquare($"{BoardFolder}/paint_drop.png", 64, mipMaps: true, static p => Coverage(p.magnitude - 30f));
            BakeSquare($"{SharedFolder}/ui_shine.png", 64, mipMaps: false, static p => Mathf.SmoothStep(1f, 0f, Mathf.Abs(p.x) / 30f));

            const int piece = 64;
            var confetti = new Color[piece * 3 * piece];
            for (int i = 0; i < confetti.Length; i++)
            {
                int x = i % (piece * 3);
                Vector2 point = new Vector2(x % piece + .5f, i / (piece * 3) + .5f) - Vector2.one * (piece * .5f);
                float alpha = (x / piece) switch
                {
                    0 => Coverage(Mathf.Max(Mathf.Abs(point.x), Mathf.Abs(point.y)) - 31f),
                    1 => Coverage(point.magnitude - 30f),
                    _ => Star(point, 31f),
                };
                confetti[i] = new Color(1f, 1f, 1f, alpha);
            }

            Save($"{SharedFolder}/confetti_shapes.png", piece * 3, piece, confetti, 100, Vector4.zero, mipMaps: true);
        }

        /// <summary>The button of the win screen, the arrow on it and the soft shadow under it.</summary>
        private static void BakeWinButton()
        {
            const float scale = 4f;
            const float edge = 5f;
            var size = new Vector2(220f, 63f);

            BakeColored($"{SharedFolder}/win_button.png", size, scale, p =>
            {
                float down = .5f - p.y / size.y;
                Color face = ThreeStops(down, .48f, "#4FD38F", "#2AAE6A", "#1E8F55");
                float lower = 1f - Coverage(BoxDistance(p - new Vector2(0f, edge), size, 22f) * scale);
                Color color = Color.Lerp(face, Color.black, lower * .18f);
                color = Color.Lerp(color, Color.white, Gloss(p, size, scale));
                color.a = Coverage(BoxDistance(p, size, 22f) * scale);
                return color;
            });

            BakeColored($"{SharedFolder}/win_button_arrow.png", Vector2.one * 36f, scale, static p =>
            {
                const float radius = 17f;

                var tip = new Vector2(6.2f, 0f);
                float arrow = Mathf.Min(SegmentDistance(p, new Vector2(-6f, 0f), tip),
                    Mathf.Min(SegmentDistance(p, new Vector2(1.4f, 4.8f), tip), SegmentDistance(p, new Vector2(1.4f, -4.8f), tip)));
                float lower = 1f - Coverage(((p - new Vector2(0f, 2f)).magnitude - radius) * scale);
                Color color = Color.Lerp(Color.white, Color.black, lower * .1f);
                color = Color.Lerp(color, Parse("#1E8F55"), Coverage((arrow - 1.35f) * scale));
                color.a = Coverage((p.magnitude - radius) * scale);
                return color;
            });

            const int shadow = 112;
            const float blur = 26f;
            BakeColored($"{SharedFolder}/ui_shadow.png", Vector2.one * shadow, 1f, static p =>
            {
                float distance = BoxDistance(p, shadow - blur * 2f, 22f);
                return new Color(1f, 1f, 1f, Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(-blur, blur, distance)));
            }, Vector4.one * 52f);
        }

        /// <summary>The light on the upper half of the button. Its lower corners are long and flat.</summary>
        private static float Gloss(Vector2 point, Vector2 button, float scale)
        {
            const float top = 4f;
            const float side = 8f;
            const float radius = 16f;

            var size = new Vector2(button.x - side * 2f, button.y * .42f);
            float down = button.y * .5f - top - point.y;
            var corner = down < size.y * .5f ? new Vector2(radius, radius) : size * .4f;
            var fromEdge = new Vector2(size.x * .5f - Mathf.Abs(point.x), Mathf.Min(down, size.y - down));
            if (fromEdge.x <= 0f || fromEdge.y <= 0f)
                return 0f;

            float inside = 1f;
            if (fromEdge.x < corner.x && fromEdge.y < corner.y)
            {
                var rounding = new Vector2(1f - fromEdge.x / corner.x, 1f - fromEdge.y / corner.y);
                inside = Coverage((rounding.magnitude - 1f) * corner.y * scale);
            }

            return inside * .38f * (1f - down / size.y);
        }

        private static void BakeColored(string path, Vector2 size, float scale, Func<Vector2, Color> shade, Vector4 border = default)
        {
            int width = Mathf.RoundToInt(size.x * scale);
            int height = Mathf.RoundToInt(size.y * scale);
            var colors = new Color[width * height];
            for (int i = 0; i < colors.Length; i++)
                colors[i] = shade((new Vector2(i % width + .5f, i / width + .5f) - new Vector2(width, height) * .5f) / scale);
            Save(path, width, height, colors, Mathf.RoundToInt(100f * scale), border, mipMaps: false);
        }

        private static void BakeSquare(string path, int size, bool mipMaps, Func<Vector2, float> alpha)
        {
            var colors = new Color[size * size];
            for (int i = 0; i < colors.Length; i++)
                colors[i] = new Color(1f, 1f, 1f, alpha(new Vector2(i % size + .5f, i / size + .5f) - Vector2.one * (size * .5f)));
            Save(path, size, size, colors, 100, Vector4.zero, mipMaps);
        }

        /// <summary>Five points. One tenth of the star is enough, the rest are its reflections.</summary>
        private static float Star(Vector2 point, float radius)
        {
            const float tenth = Mathf.PI / 5f;

            float angle = Mathf.Abs(Mathf.Repeat(Mathf.Atan2(point.x, point.y) + tenth, tenth * 2f) - tenth);
            Vector2 folded = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)) * point.magnitude;
            var tip = new Vector2(0f, radius);
            Vector2 notch = new Vector2(Mathf.Sin(tenth), Mathf.Cos(tenth)) * (radius * .45f);
            Vector2 side = (notch - tip).normalized;
            return Coverage(side.x * (folded.y - tip.y) - side.y * (folded.x - tip.x));
        }

        private static Texture2D LoadPicture(string path)
        {
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            texture.LoadImage(File.ReadAllBytes(path));
            return texture;
        }

        /// <summary>Averages the pixels a glyph pixel covers: the pictures are larger than the glyphs.</summary>
        private static Color Sample(Texture2D picture, Vector2 point, Rect place)
        {
            const int samples = 3;

            var sum = new Vector4();
            for (int i = 0; i < samples * samples; i++)
            {
                Vector2 offset = new Vector2(i % samples - 1, i / samples - 1) / (samples * GlyphPixelsPerUnit);
                Vector2 uv = (point + offset - place.position) / place.size;
                if (uv.x < 0f || uv.y < 0f || uv.x > 1f || uv.y > 1f)
                    continue;

                Color color = picture.GetPixelBilinear(uv.x, uv.y);
                sum += new Vector4(color.r * color.a, color.g * color.a, color.b * color.a, color.a);
            }

            return sum.w <= 0f
                ? Color.clear
                : new Color(sum.x / sum.w, sum.y / sum.w, sum.z / sum.w, sum.w / (samples * samples));
        }

        private static Color Tinted(Color color, float alpha) => new Color(color.r, color.g, color.b, alpha);

        private static Color Over(Color top, Color bottom)
        {
            float alpha = top.a + bottom.a * (1f - top.a);
            if (alpha <= 0f)
                return Color.clear;

            Color color = (top * top.a + bottom * (bottom.a * (1f - top.a))) / alpha;
            color.a = alpha;
            return color;
        }

        private static float Ring(Vector2 point, float radius, float halfWidth) =>
            Coverage((Mathf.Abs(point.magnitude - radius) - halfWidth) * GlyphPixelsPerUnit);

        /// <summary>Three short strokes over the fingertip.</summary>
        private static float Rays(Vector2 point)
        {
            float distance = float.MaxValue;
            for (int i = -1; i <= 1; i++)
            {
                float angle = i * 52f * Mathf.Deg2Rad;
                var direction = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle));
                distance = Mathf.Min(distance, SegmentDistance(point, direction * 1.9f, direction * 3.6f));
            }

            return Coverage((distance - .6f) * GlyphPixelsPerUnit);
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

        private static float Cross(Vector2 point, float arm, float halfWidth, float pixelsPerUnit)
        {
            // Both strokes are the same one mirrored, so a single diagonal is measured.
            var corner = new Vector2(Mathf.Abs(point.x), Mathf.Abs(point.y));
            float along = Mathf.Min((corner.x + corner.y) * .5f, arm);
            return Coverage(((corner - new Vector2(along, along)).magnitude - halfWidth) * pixelsPerUnit);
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

        private static float BoxDistance(Vector2 point, float size, float radius) =>
            BoxDistance(point, new Vector2(size, size), radius);

        private static float BoxDistance(Vector2 point, Vector2 size, float radius)
        {
            float x = Mathf.Abs(point.x) - size.x * .5f + radius;
            float y = Mathf.Abs(point.y) - size.y * .5f + radius;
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
