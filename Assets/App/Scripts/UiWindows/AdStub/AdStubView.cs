using System.Threading;
using Cysharp.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace App.UI.AdStub
{
    /// <summary>
    /// Plays the part of a full-screen ad and of a banner. It is not a window of the game: a real ad comes from an SDK and
    /// covers the windows too.
    /// </summary>
    public class AdStubView : MonoBehaviour
    {
        [SerializeField] private GameObject _screen;
        [SerializeField] private TMP_Text _format;
        [SerializeField] private TMP_Text _placement;
        [SerializeField] private TMP_Text _message;
        [SerializeField] private RectTransform _progress;
        [SerializeField] private Button _closeButton;
        [SerializeField] private TMP_Text _closeLabel;
        [SerializeField] private GameObject _banner;

        public void SetBannerVisible(bool isVisible) => _banner.SetActive(isVisible);

        /// <returns>Whether the ad was watched to the end.</returns>
        public async UniTask<bool> ShowAsync(string format, string placement, int seconds, bool canSkip, CancellationToken token)
        {
            _format.text = format;
            _placement.text = placement;
            _message.text = canSkip ? "Watch to get your reward…" : "Ad is playing…";
            _closeButton.interactable = canSkip;
            _screen.SetActive(true);

            bool isClosed = false;
            void Close() => isClosed = true;
            _closeButton.onClick.AddListener(Close);
            try
            {
                float watched = 0f;
                int shownLeft = -1;
                while (!isClosed)
                {
                    int left = Mathf.CeilToInt(seconds - watched);
                    _progress.anchorMax = new Vector2(watched / seconds, 1f);
                    if (left != shownLeft)
                    {
                        shownLeft = left;
                        _closeLabel.text = left <= 0 ? "Close" : canSkip ? $"Skip, no reward · {left}" : $"Close · {left}";
                        _closeButton.interactable = canSkip || left <= 0;
                    }

                    await UniTask.NextFrame(token);
                    watched = Mathf.Min(watched + Time.unscaledDeltaTime, seconds);
                }

                return watched >= seconds;
            }
            finally
            {
                _closeButton.onClick.RemoveListener(Close);
                if (_screen != null)
                    _screen.SetActive(false);
            }
        }
    }
}
