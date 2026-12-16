using App.Core.Levels;
using App.Gameplay.Config;
using UnityEngine;

namespace App.Gameplay.Board
{
    /// <summary>
    /// Where the board sits inside the field - the part of the screen between the header and the palette. A board point
    /// <c>p</c> is seen at <c>Offset + p * Scale</c>, counted from the bottom left corner of the field.
    /// </summary>
    public class BoardCameraModel
    {
        private readonly FeelConfigSO.CameraFeel _feel;

        private LevelDefinition _level;
        private Vector2 _boardSize;
        private float _cardHeight;
        private float _cardDrop;

        public BoardCameraModel(FeelConfigSO feel)
        {
            _feel = feel.Camera;
        }

        public Vector2 FieldSize { get; private set; }
        public Vector2 Offset { get; private set; }
        public float Scale { get; private set; } = 1f;

        /// <summary>The scale that shows the whole shape.</summary>
        public float FitScale { get; private set; } = 1f;

        public bool IsZoomedOut => Scale < FitScale * _feel.OverviewRatio;

        /// <summary>Zoomed out on a big level: a tap there flies in instead of making a move.</summary>
        public bool IsOverview => FitScale < _feel.OverviewMaxFitScale && IsZoomedOut;

        /// <summary>Comes from the size of a cell under the finger, not from a fixed zoom, so a narrow screen zooms in more.</summary>
        public float PlayScale
        {
            get
            {
                float screenRatio = FieldSize.x / _feel.DesignWidth;
                float scale = Mathf.Clamp(_feel.TargetCellSize / (BoardMetrics.CellSize * screenRatio),
                    _feel.MinPlayScale, _feel.MaxPlayScale);
                return Mathf.Max(scale, FitScale);
            }
        }

        public void SetBoard(LevelDefinition level)
        {
            _level = level;
            _boardSize = new Vector2(BoardMetrics.LengthOf(level.Width), BoardMetrics.LengthOf(level.Height));
            ReserveForCard(0f, 0f);
        }

        /// <summary>Shows the whole board in what a card at the bottom leaves of the field. 0 gives the field back.</summary>
        /// <param name="drop">Share of the free height that goes above the board.</param>
        public void ReserveForCard(float cardHeight, float drop)
        {
            _cardHeight = cardHeight;
            _cardDrop = drop;
            UpdateFitScale();
            Fit();
        }

        /// <summary>Keeps the whole shape in view if it was, otherwise the cell in the middle of the field.</summary>
        public void SetFieldSize(Vector2 size)
        {
            if (_level == null)
            {
                FieldSize = size;
                return;
            }

            bool wasFit = Scale <= FitScale;
            Vector2 center = CenterCell();
            FieldSize = size;
            UpdateFitScale();
            if (wasFit)
                Fit();
            else
                CenterOn(center, Mathf.Max(Scale, FitScale));
        }

        public void Fit()
        {
            SetView(Vector2.zero, FitScale);
            if (_cardHeight <= 0f)
                return;

            float height = _boardSize.y * Scale;
            float free = FieldSize.y - CardSpace - height;
            float above = Mathf.Max(_feel.CardFitMargin.y, free * _cardDrop);
            Offset = new Vector2(Offset.x, FieldSize.y - above - height);
        }

        /// <param name="cell">Column and row from the bottom left, may point between cells.</param>
        public void CenterOn(Vector2 cell, float scale)
        {
            var point = new Vector2(BoardMetrics.CenterOf(cell.x), BoardMetrics.CenterOf(cell.y));
            scale = ClampScale(scale);
            SetView(FieldSize * .5f - point * scale, scale);
        }

        /// <summary>
        /// Puts the area and the free space above it in the middle of the field as one group, at the play scale or closer.
        /// A group too big for that is shown smaller, so that it fits.
        /// </summary>
        /// <returns>Where the area is seen: at the edge of the board it cannot be in the middle.</returns>
        public Rect ShowArea(Rect area, float spaceAbove, float margin)
        {
            float widest = (FieldSize.x - margin * 2f) / area.width;
            float tallest = (FieldSize.y - margin * 2f - spaceAbove) / area.height;
            float scale = ClampScale(Mathf.Min(Mathf.Max(Scale, PlayScale), Mathf.Min(widest, tallest)));

            Vector2 middle = FieldSize * .5f - new Vector2(0f, spaceAbove * .5f);
            SetView(middle - area.center * scale, scale);
            return new Rect(Offset + area.position * scale, area.size * scale);
        }

        public void Pan(Vector2 offset) => SetView(offset, Scale);

        /// <summary>
        /// Puts the board point that was between the fingers back between them. Beyond the edge the board still follows a
        /// part of the way: a hard stop on every frame tears that point off the fingers and the board twitches.
        /// </summary>
        public void Pinch(Vector2 boardPoint, Vector2 fieldPoint, float scale, float rubber)
        {
            scale = ClampScale(scale);
            Vector2 wanted = fieldPoint - boardPoint * scale;
            SetView(wanted, scale);
            Offset += (wanted - Offset) * rubber;
        }

        public void ZoomAt(Vector2 fieldPoint, float scale)
        {
            Vector2 boardPoint = ToBoard(fieldPoint);
            scale = ClampScale(scale);
            SetView(fieldPoint - boardPoint * scale, scale);
        }

        /// <summary>Returns the board within its bounds after a pinch.</summary>
        public void Settle() => SetView(Offset, Scale);

        public Vector2 ToBoard(Vector2 fieldPoint) => (fieldPoint - Offset) / Scale;

        /// <summary>Column and row in the middle of the field, may be between cells.</summary>
        public Vector2 CenterCell()
        {
            Vector2 point = ToBoard(FieldSize * .5f);
            return (point - Vector2.one * (BoardMetrics.CellSize * .5f)) / BoardMetrics.Step;
        }

        /// <returns>Null in a gap between cells and outside the shape.</returns>
        public int? CellAt(Vector2 fieldPoint)
        {
            Vector2 point = ToBoard(fieldPoint);
            int x = Mathf.FloorToInt(point.x / BoardMetrics.Step);
            int y = Mathf.FloorToInt(point.y / BoardMetrics.Step);
            if (x < 0 || y < 0 || x >= _level.Width || y >= _level.Height)
                return null;
            if (point.x - x * BoardMetrics.Step > BoardMetrics.CellSize || point.y - y * BoardMetrics.Step > BoardMetrics.CellSize)
                return null;

            int cell = y * _level.Width + x;
            return _level.IsInside(cell) ? cell : (int?)null;
        }

        /// <summary>On a low screen the card gets only its share, otherwise the board shrinks to a dot.</summary>
        private float CardSpace => Mathf.Min(_cardHeight + _feel.CardMargin, FieldSize.y * _feel.MaxCardShare);

        private void UpdateFitScale()
        {
            // Tutorial boards are small and need every unit of height, so their margins are smaller too.
            Vector2 free = _cardHeight > 0f
                ? FieldSize - _feel.CardFitMargin - new Vector2(0f, CardSpace)
                : FieldSize - Vector2.one * _feel.FitMargin;
            float scale = Mathf.Min(free.x / _boardSize.x, free.y / _boardSize.y);
            FitScale = Mathf.Clamp(scale, .01f, _feel.MaxScale);
        }

        private float ClampScale(float scale) => Mathf.Clamp(scale, FitScale, _feel.MaxScale);

        private void SetView(Vector2 offset, float scale)
        {
            Scale = scale;
            Offset = new Vector2(
                ClampAxis(offset.x, _boardSize.x, scale, FieldSize.x),
                ClampAxis(offset.y, _boardSize.y, scale, FieldSize.y));
        }

        /// <summary>
        /// The whole shape is held in the middle of the field. From there the freedom to move grows with every bit of zoom, up to
        /// the full margin past the edge. In the prototype all of it comes at once, when the board outgrows the field, and the
        /// board jumps in the middle of a pinch.
        /// </summary>
        private float ClampAxis(float offset, float boardSize, float scale, float field)
        {
            float board = boardSize * scale;
            float zoomedIn = Mathf.InverseLerp(boardSize * FitScale, field + _feel.EdgeMargin, board);
            float freedom = Mathf.Max(0f, board - field) * .5f + _feel.EdgeMargin * Mathf.SmoothStep(0f, 1f, zoomedIn);
            float middle = (field - board) * .5f;
            return Mathf.Clamp(offset, middle - freedom, middle + freedom);
        }
    }
}
