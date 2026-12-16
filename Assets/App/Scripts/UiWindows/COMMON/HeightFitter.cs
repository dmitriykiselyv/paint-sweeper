using UnityEngine;

namespace App.UI.Common
{
    /// <summary>Makes the content of a full-screen window smaller on screens that are too low for it.</summary>
    public class HeightFitter : MonoBehaviour
    {
        [SerializeField] private RectTransform _content;

        [Tooltip("The content needs this much, margins included.")]
        [SerializeField] private float _height = 820f;

        private void OnEnable() => Fit();
        private void OnRectTransformDimensionsChange() => Fit();

        private void Fit()
        {
            float height = ((RectTransform)transform).rect.height;
            if (height > 0f)
                _content.localScale = Vector3.one * Mathf.Min(1f, height / _height);
        }
    }
}
