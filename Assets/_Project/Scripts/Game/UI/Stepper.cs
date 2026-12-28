using System;
using UnityEngine;
using UnityEngine.UI;

namespace Inkleap.Game
{
    // A minus button, a value and a plus button; the owner decides the step and the range.
    public sealed class Stepper : MonoBehaviour
    {
        [SerializeField] Button minus;
        [SerializeField] Button plus;
        [SerializeField] Text value;

        public event Action<int> Stepped;

        public Button Minus => minus;
        public Button Plus => plus;
        public Text Value => value;

        public void Init()
        {
            minus.onClick.AddListener(() => Stepped?.Invoke(-1));
            plus.onClick.AddListener(() => Stepped?.Invoke(1));
        }
    }
}
