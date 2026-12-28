using Inkleap.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Inkleap.Game
{
    // Pause, progress with the best mark, the try counter and this try's blossoms; text is rewritten only when its number changes.
    public sealed class Hud : MonoBehaviour
    {
        [SerializeField] Button pauseButton;
        [SerializeField] Image fill;
        [SerializeField] RectTransform bestMarker;
        [SerializeField] Text percentLabel;
        [SerializeField] Text tryLabel;
        [SerializeField] Text tryBanner;
        [SerializeField] Text caption;
        [SerializeField] GameObject captionBox;
        [SerializeField] Image[] blossoms;
        [SerializeField] ContinueOfferScreen continueOffer;
        [SerializeField] UiArt art;

        int _percent = -1, _best = -1, _mask = -1, _try = -1;

        public Button PauseButton => pauseButton;
        public Image Fill => fill;
        public RectTransform BestMarker => bestMarker;
        public Text PercentLabel => percentLabel;
        public Text TryLabel => tryLabel;
        public Text TryBanner => tryBanner;
        public Text Caption => caption;
        public Image[] Blossoms => blossoms;
        public ContinueOfferScreen ContinueOffer => continueOffer;

        public void Begin(string captionText)
        {
            caption.text = captionText;
            _percent = _best = _mask = _try = -1;
        }

        public void Sync(int percent, int best, int mask, int tryNumber, bool bannerOn, bool captionOn)
        {
            if (percent != _percent)
            {
                _percent = percent;
                fill.fillAmount = percent / 100f;
                percentLabel.text = Strings.Percent(percent);
            }
            if (best != _best)
            {
                _best = best;
                bestMarker.gameObject.SetActive(best > 0);
                bestMarker.anchorMin = new Vector2(best / 100f, bestMarker.anchorMin.y);
                bestMarker.anchorMax = new Vector2(best / 100f, bestMarker.anchorMax.y);
            }
            if (mask != _mask)
            {
                _mask = mask;
                for (int i = 0; i < blossoms.Length; i++) blossoms[i].sprite = art.Blossom((mask & (1 << i)) != 0);
            }
            if (tryNumber != _try)
            {
                _try = tryNumber;
                tryLabel.text = Strings.Try(tryNumber);
                tryBanner.text = tryLabel.text;
            }
            if (tryBanner.gameObject.activeSelf != bannerOn) tryBanner.gameObject.SetActive(bannerOn);
            if (captionBox.activeSelf != captionOn) captionBox.SetActive(captionOn);
        }
    }
}
