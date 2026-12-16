using App.Core.Board;
using App.Gameplay.Board;
using App.Gameplay.Level;
using UnityEngine;
using UnityEngine.UI;

namespace App.UI.Common
{
    /// <summary>
    /// A small copy of the board with the colours the player has painted. It is drawn into a texture: three hundred
    /// separate images would cost a window more than everything else in it.
    /// </summary>
    public class MosaicView : MonoBehaviour
    {
        private const int CellPixels = 16;
        private const float TileRadius = 10f;
        private const float TileEdge = 4f;
        private const float TileEdgeBrightness = .8f;

        [SerializeField] private RawImage _image;

        [Tooltip("The picture is fitted into this.")]
        [SerializeField] private Vector2 _maxSize = new Vector2(230f, 230f);

        [Tooltip("Tiles of a small level do not grow beyond this.")]
        [SerializeField] private float _maxTileSize = 30f;

        [SerializeField] private Color _emptyColor = Color.clear;

        [Tooltip("The paint has run off: all that is left of the colours is how bright they were.")]
        [SerializeField] private bool _isDrained;

        private Texture2D _texture;

        public RawImage Image => _image;

        private void OnDestroy() => DestroyTexture();

        public void Show(BoardState board, LevelPaletteSO palette)
        {
            DestroyTexture();
            _texture = Draw(board, palette);
            _image.texture = _texture;

            var size = new Vector2(BoardMetrics.LengthOf(board.Level.Width), BoardMetrics.LengthOf(board.Level.Height));
            float scale = Mathf.Min(_maxTileSize / BoardMetrics.CellSize, _maxSize.x / size.x, _maxSize.y / size.y);
            _image.rectTransform.sizeDelta = size * scale;

            // There is a gap after the last tile too, and it is not a part of the board.
            _image.uvRect = new Rect(0f, 0f, size.x / (board.Level.Width * BoardMetrics.Step), size.y / (board.Level.Height * BoardMetrics.Step));
        }

        private Texture2D Draw(BoardState board, LevelPaletteSO palette)
        {
            int width = board.Level.Width * CellPixels;
            int height = board.Level.Height * CellPixels;
            var pixels = new Color32[width * height];
            (float Alpha, float Brightness)[] tile = DrawTile();

            for (int cell = 0; cell < board.Level.CellCount; cell++)
            {
                if (!board.Level.IsInside(cell))
                    continue;

                bool isEmpty = board.IsEmpty(cell);
                Color color = isEmpty ? _emptyColor : Paint(palette.Colors[board.ColorAt(cell)]);
                int corner = cell / board.Level.Width * CellPixels * width + cell % board.Level.Width * CellPixels;
                for (int i = 0; i < tile.Length; i++)
                {
                    Color pixel = isEmpty ? color : color * tile[i].Brightness;
                    pixel.a = color.a * tile[i].Alpha;
                    pixels[corner + i / CellPixels * width + i % CellPixels] = pixel;
                }
            }

            var texture = new Texture2D(width, height, TextureFormat.RGBA32, mipChain: false) { wrapMode = TextureWrapMode.Clamp };
            texture.SetPixels32(pixels);
            texture.Apply(updateMipmaps: false, makeNoLongerReadable: true);
            return texture;
        }

        private Color Paint(Color color)
        {
            if (!_isDrained)
                return color;

            float brightness = Mathf.Lerp(color.grayscale, 1f, .15f);
            return new Color(brightness, brightness, brightness, .5f);
        }

        /// <summary>The same shape as the sprite of a tile, with the gap on its right and top.</summary>
        private static (float, float)[] DrawTile()
        {
            const float unitsPerPixel = BoardMetrics.Step / CellPixels;

            var tile = new (float, float)[CellPixels * CellPixels];
            for (int i = 0; i < tile.Length; i++)
            {
                Vector2 point = new Vector2(i % CellPixels + .5f, i / CellPixels + .5f) * unitsPerPixel
                                - Vector2.one * (BoardMetrics.CellSize * .5f);
                float face = Coverage(point - new Vector2(0f, TileEdge), unitsPerPixel);
                tile[i] = (Coverage(point, unitsPerPixel), Mathf.Lerp(TileEdgeBrightness, 1f, face));
            }

            return tile;
        }

        private static float Coverage(Vector2 point, float unitsPerPixel)
        {
            float straight = BoardMetrics.CellSize * .5f - TileRadius;
            var corner = new Vector2(Mathf.Max(0f, Mathf.Abs(point.x) - straight), Mathf.Max(0f, Mathf.Abs(point.y) - straight));
            return Mathf.Clamp01(.5f - (corner.magnitude - TileRadius) / unitsPerPixel);
        }

        private void DestroyTexture()
        {
            if (_texture != null)
                Destroy(_texture);
        }
    }
}
