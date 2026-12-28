using System;
using UnityEngine;
using UnityEngine.UI;

namespace Inkleap.Game
{
    public sealed class TrailsScreen : MonoBehaviour
    {
        [SerializeField] Button backButton;
        [SerializeField] Text totalLabel;
        [SerializeField] TrailCard[] cards;

        public event Action<int> TrailPressed;
        public event Action BackPressed;

        public Button BackButton => backButton;
        public Text TotalLabel => totalLabel;
        public TrailCard[] Cards => cards;

        public void Init()
        {
            backButton.onClick.AddListener(() => BackPressed?.Invoke());
            for (int i = 0; i < cards.Length; i++)
            {
                int index = i;
                cards[i].Button.onClick.AddListener(() => TrailPressed?.Invoke(index));
            }
        }
    }
}
