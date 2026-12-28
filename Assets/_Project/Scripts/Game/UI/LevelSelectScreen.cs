using System;
using UnityEngine;
using UnityEngine.UI;

namespace Inkleap.Game
{
    public sealed class LevelSelectScreen : MonoBehaviour
    {
        [SerializeField] Button backButton;
        [SerializeField] Text totalLabel;
        [SerializeField] LevelNode[] nodes;
        [SerializeField] RectTransform pipMarker;
        [SerializeField] UiArt art;

        public event Action<int> LevelPressed;
        public event Action BackPressed;

        public Button BackButton => backButton;
        public Text TotalLabel => totalLabel;
        public LevelNode[] Nodes => nodes;
        public RectTransform PipMarker => pipMarker;
        public UiArt Art => art;

        public void Init()
        {
            backButton.onClick.AddListener(() => BackPressed?.Invoke());
            for (int i = 0; i < nodes.Length; i++)
            {
                int index = i;
                nodes[i].Button.onClick.AddListener(() => LevelPressed?.Invoke(index));
            }
        }

        // Pip stands on the node the Play button would open.
        public void ShowPipAt(int index)
        {
            var node = (RectTransform)nodes[index].transform;
            pipMarker.anchorMin = node.anchorMin;
            pipMarker.anchorMax = node.anchorMax;
        }
    }
}
