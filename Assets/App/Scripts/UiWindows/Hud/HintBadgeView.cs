using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace App.UI.Hud
{
    /// <summary>How many hints are left, or that the next one is for an ad.</summary>
    public class HintBadgeView : MonoBehaviour
    {
        private const float CountSize = 13f;
        private const float AdSize = 10f;

        [SerializeField] private Image _border;
        [SerializeField] private Image _face;
        [SerializeField] private TMP_Text _label;

        private Color _accent;
        private int _count;

        public void SetAccent(Color accent)
        {
            _accent = accent;
            Refresh();
        }

        public void Show(int count)
        {
            _count = count;
            Refresh();
        }

        private void Refresh()
        {
            bool isForAd = _count <= 0;
            _border.color = _accent;
            _face.color = isForAd ? _accent : Color.white;
            _label.color = isForAd ? Color.white : _accent;
            _label.fontSize = isForAd ? AdSize : CountSize;
            if (isForAd)
                _label.text = "AD";
            else
                _label.SetText("{0}", _count);
        }
    }
}
