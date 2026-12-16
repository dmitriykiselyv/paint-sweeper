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
        private const float TileRadius = 4f;
        private const int SmallestStep = 4;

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

            // One pixel of the texture is one pixel of the screen, and a tile takes a whole number of them: stretched tiles have
            // blurred edges and gaps of different width.
            var size = new Vector2(BoardMetrics.LengthOf(board.Level.Width), BoardMetrics.LengthOf(board.Level.Height));
            float scale = Mathf.Min(_maxTileSize / BoardMetrics.CellSize, _maxSize.x / size.x, _maxSize.y / size.y);
            float pixelsPerUnit = _image.transform.parent.lossyScale.x;
            int step = Mathf.Max(SmallestStep, Mathf.FloorToInt(BoardMetrics.Step * scale * pixelsPerUnit));
            int gap = Mathf.Max(1, Mathf.RoundToInt(step * BoardMetrics.Gap / BoardMetrics.Step));

            _texture = Draw(board, palette, step, gap);
            _image.texture = _texture;
            _image.rectTransform.sizeDelta = new Vector2(_texture.width, _texture.height) / pixelsPerUnit;
        }

        /// <summary>
        /// Moves the picture by less than a pixel, so that its pixels are not spread over two of the screen. The canvas is a
        /// screen space overlay: its world units are pixels.
        /// </summary>
        public void AlignToPixels()
        {
            RectTransform place = _image.rectTransform;
            Vector3 corner = place.TransformPoint(place.rect.min);
            place.position += new Vector3(Mathf.Round(corner.x) - corner.x, Mathf.Round(corner.y) - corner.y);
        }

        private Texture2D Draw(BoardState board, LevelPaletteSO palette, int step, int gap)
        {
            int tileSize = step - gap;
            int width = board.Level.Width * step - gap;
            int height = board.Level.Height * step - gap;
            var pixels = new Color32[width * height];
            float[] tile = DrawTile(tileSize);

            for (int cell = 0; cell < board.Level.CellCount; cell++)
            {
                if (!board.Level.IsInside(cell))
                    continue;

                Color color = board.IsEmpty(cell) ? _emptyColor : Paint(palette.Colors[board.ColorAt(cell)]);
                int corner = cell / board.Level.Width * step * width + cell % board.Level.Width * step;
                Color32 pixel = color;
                for (int i = 0; i < tile.Length; i++)
                {
                    pixel.a = (byte)(color.a * tile[i] * 255f);
                    pixels[corner + i / tileSize * width + i % tileSize] = pixel;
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

        /// <summary>Flat, as in the prototype: the edge of a tile on the board would be a smear at this size.</summary>
        private static float[] DrawTile(int size)
        {
            float radius = TileRadius / BoardMetrics.CellSize * size;
            float straight = size * .5f - radius;
            var tile = new float[size * size];
            for (int i = 0; i < tile.Length; i++)
            {
                float x = Mathf.Abs(i % size + .5f - size * .5f) - straight;
                float y = Mathf.Abs(i / size + .5f - size * .5f) - straight;
                float outside = new Vector2(Mathf.Max(0f, x), Mathf.Max(0f, y)).magnitude - radius;
                tile[i] = Mathf.Clamp01(.5f - outside);
            }

            return tile;
        }

        private void DestroyTexture()
        {
            if (_texture != null)
                Destroy(_texture);
        }
    }
}
