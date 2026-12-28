using System;
using UnityEngine;
using UnityEngine.UI;

namespace Inkleap.Game
{
    public sealed class PauseScreen : MonoBehaviour
    {
        [SerializeField] Button resumeButton;
        [SerializeField] Button restartButton;
        [SerializeField] Button levelsButton;
        [SerializeField] Stepper calibration;

        public event Action ResumePressed;
        public event Action RestartPressed;
        public event Action LevelsPressed;

        public Button ResumeButton => resumeButton;
        public Button RestartButton => restartButton;
        public Button LevelsButton => levelsButton;
        public Stepper Calibration => calibration;

        public void Init()
        {
            resumeButton.onClick.AddListener(() => ResumePressed?.Invoke());
            restartButton.onClick.AddListener(() => RestartPressed?.Invoke());
            levelsButton.onClick.AddListener(() => LevelsPressed?.Invoke());
            calibration.Init();
        }
    }
}
