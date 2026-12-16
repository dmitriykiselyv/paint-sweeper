using UnityEngine;
using UnityEngine.UI;

namespace App.UI.Win
{
    /// <summary>
    /// Two poppers in the lower corners throw paper up and inwards; it slows down in the air, tumbles and falls slowly.
    /// All pieces are one mesh: particle systems are not drawn on an overlay canvas.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class ConfettiView : MaskableGraphic
    {
        private const int PiecesPerSide = 75;
        private const int Shapes = 3;
        private const float Gravity = 900f;

        /// <summary>Paper glides down, so only a part of the weight counts on the way back.</summary>
        private const float FallingShare = .35f;

        private const float Drag = .975f;
        private const float SwayDistance = 28f;
        private const float FadeTime = .6f;
        private const float LongestFrame = .033f;

        private struct Piece
        {
            public Vector2 Position;
            public Vector2 Velocity;
            public Vector2 Size;
            public Color32 Color;
            public int Shape;
            public float Rotation;
            public float RotationSpeed;
            public float Tilt;
            public float TiltSpeed;
            public float Sway;
            public float SwaySpeed;

            /// <summary>Below zero it has not left the popper yet.</summary>
            public float Age;

            public float Lifetime;
        }

        [Tooltip("Side by side: a square, a circle and a star.")]
        [SerializeField] private Texture2D _shapes;

        [SerializeField] private Color[] _colors;

        private readonly Piece[] _pieces = new Piece[PiecesPerSide * 2];

        private float _delay;
        private bool _isPlaying;

        public override Texture mainTexture => _shapes != null ? _shapes : base.mainTexture;

        public void Play(float delay)
        {
            _delay = Mathf.Max(delay, float.Epsilon);
            _isPlaying = true;
            SetVerticesDirty();
        }

        public void Stop()
        {
            _isPlaying = false;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (!_isPlaying || _delay > 0f)
                return;

            float bottom = rectTransform.rect.yMin;
            for (int i = 0; i < _pieces.Length; i++)
            {
                if (IsSeen(_pieces[i], bottom))
                    AddPiece(mesh, _pieces[i]);
            }
        }

        private void Update()
        {
            if (!_isPlaying)
                return;

            float time = Mathf.Min(Time.deltaTime, LongestFrame);
            if (_delay > 0f)
            {
                _delay -= time;
                if (_delay <= 0f)
                    Burst();
                return;
            }

            bool isAnySeen = false;
            float bottom = rectTransform.rect.yMin;
            float drag = Mathf.Pow(Drag, time * 60f);
            for (int i = 0; i < _pieces.Length; i++)
            {
                Move(ref _pieces[i], time, drag);
                isAnySeen |= _pieces[i].Age < 0f || IsSeen(_pieces[i], bottom);
            }

            _isPlaying = isAnySeen;
            SetVerticesDirty();
        }

        /// <summary>Not earlier: a window that has just been created does not know its size yet.</summary>
        private void Burst()
        {
            Rect area = rectTransform.rect;
            for (int i = 0; i < _pieces.Length; i++)
                _pieces[i] = CreatePiece(area, isRight: i % 2 == 1);
        }

        private Piece CreatePiece(Rect area, bool isRight)
        {
            float angle = Mathf.PI * (isRight ? .57f : .43f) + Random.Range(-.2f, .2f);
            float speed = Mathf.Sqrt(area.height) * 72f * Random.Range(.62f, .95f);
            bool isRibbon = Random.value < .17f;
            var size = new Vector2(Random.Range(7f, 12f), Random.Range(10f, 16f));
            int shape = isRibbon ? 0 : Mathf.Max(0, Random.Range(-2, Shapes));
            if (shape > 0)
                size = Vector2.one * (size.x * 1.15f);

            return new Piece
            {
                Position = new Vector2(isRight ? area.xMax + 6f : area.xMin - 6f, area.yMin + area.height * .08f),
                Velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed,
                Size = isRibbon ? new Vector2(4f, size.y * 2f) : size,
                Color = _colors[Random.Range(0, _colors.Length)],
                Shape = shape,
                Rotation = Random.Range(0f, Mathf.PI * 2f),
                RotationSpeed = Random.Range(-7f, 7f),
                Tilt = Random.Range(0f, Mathf.PI * 2f),
                TiltSpeed = Random.Range(5f, 11f),
                Sway = Random.Range(0f, Mathf.PI * 2f),
                SwaySpeed = Random.Range(2f, 5f),
                Age = -Random.Range(0f, .1f) - (isRight ? .05f : 0f),
                Lifetime = Random.Range(3.6f, 4.8f),
            };
        }

        private static void Move(ref Piece piece, float time, float drag)
        {
            piece.Age += time;
            if (piece.Age < 0f)
                return;

            piece.Velocity *= drag;
            piece.Velocity.y -= Gravity * time * (piece.Velocity.y < 0f ? FallingShare : 1f);
            piece.Sway += piece.SwaySpeed * time;
            piece.Position += new Vector2(piece.Velocity.x + Mathf.Sin(piece.Sway) * SwayDistance, piece.Velocity.y) * time;
            piece.Rotation += piece.RotationSpeed * time;
            piece.Tilt += piece.TiltSpeed * time;
        }

        private static bool IsSeen(in Piece piece, float bottom) =>
            piece.Age >= 0f && piece.Age < piece.Lifetime && piece.Position.y > bottom - 40f;

        /// <summary>The tilt squeezes the piece: it shows now its face, now its edge.</summary>
        private static void AddPiece(VertexHelper mesh, in Piece piece)
        {
            var right = new Vector2(Mathf.Cos(piece.Rotation), Mathf.Sin(piece.Rotation));
            Vector2 up = new Vector2(-right.y, right.x) * (Mathf.Cos(piece.Tilt) * piece.Size.y * .5f);
            right *= piece.Size.x * .5f;

            Color32 color = piece.Color;
            color.a = (byte)(255f * Mathf.Clamp01((piece.Lifetime - piece.Age) / FadeTime));
            float left = (float)piece.Shape / Shapes;
            const float width = 1f / Shapes;

            int first = mesh.currentVertCount;
            mesh.AddVert(piece.Position - right - up, color, new Vector2(left, 0f));
            mesh.AddVert(piece.Position - right + up, color, new Vector2(left, 1f));
            mesh.AddVert(piece.Position + right + up, color, new Vector2(left + width, 1f));
            mesh.AddVert(piece.Position + right - up, color, new Vector2(left + width, 0f));
            mesh.AddTriangle(first, first + 1, first + 2);
            mesh.AddTriangle(first, first + 2, first + 3);
        }
    }
}
