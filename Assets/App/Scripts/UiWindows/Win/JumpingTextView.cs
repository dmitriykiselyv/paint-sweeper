using App.Utils;
using TMPro;
using UnityEngine;

namespace App.UI.Win
{
    /// <summary>Letters of a title jump up one after another. They are moved inside the mesh of the text, so it stays one object.</summary>
    public class JumpingTextView : MonoBehaviour
    {
        private const float LetterTime = .5f;
        private const float LetterStep = .05f;
        private const float FromScale = .4f;
        private const float FromHeight = -30f;
        private const int CornersOfLetter = 4;

        private static readonly CubicBezier JumpEase = new CubicBezier(.34f, 1.9f, .5f, 1f);

        [SerializeField] private TMP_Text _text;

        private TMP_MeshInfo[] _rest;
        private float _time;

        private void LateUpdate()
        {
            if (_rest == null)
                return;

            _time += Time.deltaTime;
            Pose();
            if (_time >= LetterTime + LetterStep * _text.textInfo.characterCount)
                _rest = null;
        }

        public void Play(float delay)
        {
            _text.ForceMeshUpdate();
            _rest = _text.textInfo.CopyMeshInfoVertexData();
            _time = -delay;
            Pose();
        }

        private void Pose()
        {
            TMP_TextInfo info = _text.textInfo;
            for (int i = 0; i < info.characterCount; i++)
            {
                TMP_CharacterInfo letter = info.characterInfo[i];
                if (letter.isVisible)
                    PoseLetter(info, letter, Mathf.Clamp01((_time - i * LetterStep) / LetterTime));
            }

            _text.UpdateVertexData(TMP_VertexDataUpdateFlags.Vertices | TMP_VertexDataUpdateFlags.Colors32);
        }

        private void PoseLetter(TMP_TextInfo info, TMP_CharacterInfo letter, float progress)
        {
            float jump = JumpEase.Evaluate(progress);
            float scale = Mathf.LerpUnclamped(FromScale, 1f, jump);
            var offset = new Vector3(0f, Mathf.LerpUnclamped(FromHeight, 0f, jump));

            Vector3[] rest = _rest[letter.materialReferenceIndex].vertices;
            Vector3[] vertices = info.meshInfo[letter.materialReferenceIndex].vertices;
            Color32[] colors = info.meshInfo[letter.materialReferenceIndex].colors32;
            int first = letter.vertexIndex;
            Vector3 center = (rest[first] + rest[first + 2]) * .5f;
            for (int i = first; i < first + CornersOfLetter; i++)
            {
                vertices[i] = center + (rest[i] - center) * scale + offset;
                colors[i].a = (byte)Mathf.RoundToInt(255f * progress);
            }
        }
    }
}
