using System;
using UnityEngine;
using UnityEngine.UI;

namespace Inkleap.Game
{
    public sealed class SettingsScreen : MonoBehaviour
    {
        [SerializeField] Button backButton;
        [SerializeField] Slider musicSlider;
        [SerializeField] Slider sfxSlider;
        [SerializeField] Button hapticsButton;
        [SerializeField] Text hapticsLabel;
        [SerializeField] Stepper calibration;
        [SerializeField] Button restoreButton;
        [SerializeField] Button privacyButton;

        public event Action BackPressed;
        public event Action<float> MusicChanged;
        public event Action<float> SfxChanged;
        public event Action HapticsPressed;
        public event Action RestorePressed;
        public event Action PrivacyPressed;

        public Button BackButton => backButton;
        public Slider MusicSlider => musicSlider;
        public Slider SfxSlider => sfxSlider;
        public Button HapticsButton => hapticsButton;
        public Text HapticsLabel => hapticsLabel;
        public Stepper Calibration => calibration;
        public Button RestoreButton => restoreButton;
        public Button PrivacyButton => privacyButton;

        public void Init()
        {
            backButton.onClick.AddListener(() => BackPressed?.Invoke());
            musicSlider.onValueChanged.AddListener(v => MusicChanged?.Invoke(v));
            sfxSlider.onValueChanged.AddListener(v => SfxChanged?.Invoke(v));
            hapticsButton.onClick.AddListener(() => HapticsPressed?.Invoke());
            restoreButton.onClick.AddListener(() => RestorePressed?.Invoke());
            privacyButton.onClick.AddListener(() => PrivacyPressed?.Invoke());
            calibration.Init();
        }

        // Moves the sliders without raising their change events, so showing the saved values never writes them back.
        public void Show(float music, float sfx, bool haptics, string hapticsText)
        {
            musicSlider.SetValueWithoutNotify(music);
            sfxSlider.SetValueWithoutNotify(sfx);
            hapticsLabel.text = hapticsText;
        }
    }
}
