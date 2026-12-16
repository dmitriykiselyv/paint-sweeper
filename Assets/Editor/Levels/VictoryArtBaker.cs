using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace App.Editor.Levels
{
    /// <summary>
    /// Turns a source picture into the one shown on the win screen: cropped to what is drawn and repainted from the
    /// palette it was drawn in to the palette the level is played in.
    /// </summary>
    /// <remarks>
    /// Each pixel goes to the nearest source colour, then to the level colour of the same rank by lightness: dark stays
    /// dark and light stays light, so the drawing keeps its volume whatever the hues are. The prototype does the same
    /// at runtime; done once here it costs the phone nothing.
    /// </remarks>
    internal static class VictoryArtBaker
    {
        private const byte OpaqueAlpha = 60;
        private const byte VisibleAlpha = 20;

        private readonly struct Lab
        {
            public readonly double L;
            private readonly double _a;
            private readonly double _b;

            public Lab(Color32 color)
            {
                double r = ToLinear(color.r), g = ToLinear(color.g), b = ToLinear(color.b);
                double x = Pivot((r * .4124 + g * .3576 + b * .1805) / .95047);
                double y = Pivot(r * .2126 + g * .7152 + b * .0722);
                double z = Pivot((r * .0193 + g * .1192 + b * .9505) / 1.08883);
                L = 116 * y - 16;
                _a = 500 * (x - y);
                _b = 200 * (y - z);
            }

            public double SqrDistance(Lab other) =>
                (L - other.L) * (L - other.L) + (_a - other._a) * (_a - other._a) + (_b - other._b) * (_b - other._b);

            private static double ToLinear(byte channel)
            {
                double v = channel / 255.0;
                return v > .04045 ? Math.Pow((v + .055) / 1.055, 2.4) : v / 12.92;
            }

            private static double Pivot(double t) => t > .008856 ? Math.Pow(t, 1.0 / 3.0) : 7.787 * t + 16.0 / 116.0;
        }

        public static void Bake(string sourceFile, string assetPath, Color32[] sourcePalette, Color32[] levelPalette)
        {
            var source = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            Texture2D result = null;
            try
            {
                if (!source.LoadImage(File.ReadAllBytes(sourceFile)))
                    throw new InvalidDataException($"{sourceFile} is not an image.");

                result = Crop(source);
                result.SetPixels32(Repaint(result.GetPixels32(), sourcePalette, levelPalette));
                Directory.CreateDirectory(Path.GetDirectoryName(assetPath));
                File.WriteAllBytes(assetPath, result.EncodeToPNG());
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(source);
                if (result != null)
                    UnityEngine.Object.DestroyImmediate(result);
            }
        }

        public static void ApplyImportSettings(string assetPath)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(assetPath);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.maxTextureSize = 512;

            TextureImporterPlatformSettings android = importer.GetPlatformTextureSettings("Android");
            android.overridden = true;
            android.maxTextureSize = 512;
            android.format = TextureImporterFormat.ASTC_6x6;
            importer.SetPlatformTextureSettings(android);
            importer.SaveAndReimport();
        }

        // The frame of the drawing is laid over the frame of the board, so the margins of the source have to go.
        private static Texture2D Crop(Texture2D source)
        {
            Color32[] pixels = source.GetPixels32();
            int minX = source.width, minY = source.height, maxX = -1, maxY = -1;
            for (int i = 0; i < pixels.Length; i++)
            {
                if (pixels[i].a <= OpaqueAlpha)
                    continue;

                int x = i % source.width, y = i / source.width;
                minX = Math.Min(minX, x);
                maxX = Math.Max(maxX, x);
                minY = Math.Min(minY, y);
                maxY = Math.Max(maxY, y);
            }

            if (maxX < 0)
                throw new InvalidDataException("The picture is empty.");

            int width = maxX - minX + 1, height = maxY - minY + 1;
            var result = new Texture2D(width, height, TextureFormat.RGBA32, false);
            result.SetPixels(source.GetPixels(minX, minY, width, height));
            return result;
        }

        private static Color32[] Repaint(Color32[] pixels, Color32[] sourcePalette, Color32[] levelPalette)
        {
            Lab[] sourceLabs = sourcePalette.Select(static c => new Lab(c)).ToArray();
            int[] sourceByLightness = ByLightness(sourceLabs);
            int[] levelByLightness = ByLightness(levelPalette.Select(static c => new Lab(c)).ToArray());
            var map = new Color32[sourcePalette.Length];
            for (int rank = 0; rank < map.Length; rank++)
                map[sourceByLightness[rank]] = levelPalette[levelByLightness[rank]];

            var known = new Dictionary<int, Color32>();
            for (int i = 0; i < pixels.Length; i++)
            {
                Color32 pixel = pixels[i];
                if (pixel.a < VisibleAlpha)
                    continue;

                int key = pixel.r << 16 | pixel.g << 8 | pixel.b;
                if (!known.TryGetValue(key, out Color32 painted))
                    known[key] = painted = map[Nearest(new Lab(pixel), sourceLabs)];

                pixels[i] = new Color32(painted.r, painted.g, painted.b, pixel.a);
            }

            return pixels;
        }

        private static int[] ByLightness(Lab[] labs) =>
            Enumerable.Range(0, labs.Length).OrderBy(i => labs[i].L).ToArray();

        private static int Nearest(Lab color, Lab[] palette)
        {
            int best = 0;
            for (int i = 1; i < palette.Length; i++)
            {
                if (color.SqrDistance(palette[i]) < color.SqrDistance(palette[best]))
                    best = i;
            }

            return best;
        }
    }
}
