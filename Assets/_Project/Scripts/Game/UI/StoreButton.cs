using System;
using UnityEngine;
using UnityEngine.UI;

namespace Inkleap.Game
{
    // The Remove ads offer: greyed while the store cannot sell it, gone once it is owned.
    public sealed class StoreButton : MonoBehaviour
    {
        [SerializeField] Button button;
        [SerializeField] Text label;

        Color _readyColor;

        public event Action Pressed;

        public Button Button => button;
        public Text Label => label;

        public void Init()
        {
            _readyColor = label.color;
            button.onClick.AddListener(() => Pressed?.Invoke());
        }

        public void Show(bool owned, bool canBuy, string text)
        {
            gameObject.SetActive(!owned);
            button.interactable = canBuy;
            label.color = canBuy ? _readyColor : Palette.Ink3;
            label.text = text;
        }
    }
}
