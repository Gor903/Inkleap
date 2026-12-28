using System;
using UnityEngine;
using UnityEngine.UI;

namespace Inkleap.Game
{
    public sealed class MenuScreen : MonoBehaviour
    {
        [SerializeField] Text title;
        [SerializeField] Text tagline;
        [SerializeField] Button playButton;
        [SerializeField] Text playLabel;
        [SerializeField] Button levelsButton;
        [SerializeField] Button trailsButton;
        [SerializeField] Button settingsButton;
        [SerializeField] Text blossomTotal;
        [SerializeField] StoreButton removeAds;
        [SerializeField] Image[] trailDots;
        [SerializeField] float[] trailAges;

        public event Action PlayPressed;
        public event Action LevelsPressed;
        public event Action TrailsPressed;
        public event Action SettingsPressed;

        public Text Title => title;
        public Text Tagline => tagline;
        public Button PlayButton => playButton;
        public Text PlayLabel => playLabel;
        public Button LevelsButton => levelsButton;
        public Button TrailsButton => trailsButton;
        public Button SettingsButton => settingsButton;
        public Text BlossomTotal => blossomTotal;
        public StoreButton RemoveAds => removeAds;
        public Image[] TrailDots => trailDots;
        public float[] TrailAges => trailAges;

        public void Init()
        {
            playButton.onClick.AddListener(() => PlayPressed?.Invoke());
            levelsButton.onClick.AddListener(() => LevelsPressed?.Invoke());
            trailsButton.onClick.AddListener(() => TrailsPressed?.Invoke());
            settingsButton.onClick.AddListener(() => SettingsPressed?.Invoke());
            removeAds.Init();
        }

        public void Show(string play, string total)
        {
            playLabel.text = play;
            blossomTotal.text = total;
        }

        // Pip's leap on the menu is inked like the run's trail, so a newly chosen trail shows here too.
        public void TintTrail(Color tint)
        {
            for (int i = 0; i < trailDots.Length; i++) trailDots[i].color = ViewMath.TrailColour(tint, trailAges[i]);
        }
    }
}
