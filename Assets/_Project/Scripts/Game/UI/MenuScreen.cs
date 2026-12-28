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
    }
}
