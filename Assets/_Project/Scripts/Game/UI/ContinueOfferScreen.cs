using System;
using UnityEngine;
using UnityEngine.UI;

namespace Inkleap.Game
{
    // The rewarded "continue from this bar" button over the death fade; only the button accepts, so a late run tap cannot.
    public sealed class ContinueOfferScreen : MonoBehaviour
    {
        [SerializeField] Button acceptButton;

        public event Action AcceptPressed;

        public Button AcceptButton => acceptButton;
        public bool IsShown => gameObject.activeSelf;

        public void Init() => acceptButton.onClick.AddListener(() => AcceptPressed?.Invoke());

        public void SetShown(bool shown)
        {
            if (gameObject.activeSelf != shown) gameObject.SetActive(shown);
        }
    }
}
