using System;
using UnityEngine;
using UnityEngine.UI;

namespace Inkleap.Game
{
    // The level-complete card; its CLEAR seal slams down from large when the card opens.
    public sealed class ResultsScreen : MonoBehaviour
    {
        [SerializeField] Text nameLabel;
        [SerializeField] Text lineLabel;
        [SerializeField] Text assistedLabel;
        [SerializeField] GameObject seal;
        [SerializeField] Image[] blossoms;
        [SerializeField] Button retryButton;
        [SerializeField] Button nextButton;
        [SerializeField] Button menuButton;
        [SerializeField] UiArt art;

        float _sealAge;
        float _slamSeconds;
        float _slamScale = 1f;

        public event Action RetryPressed;
        public event Action NextPressed;
        public event Action MenuPressed;

        public Text NameLabel => nameLabel;
        public Text LineLabel => lineLabel;
        public Text AssistedLabel => assistedLabel;
        public GameObject Seal => seal;
        public Image[] Blossoms => blossoms;
        public Button RetryButton => retryButton;
        public Button NextButton => nextButton;
        public Button MenuButton => menuButton;

        public void Init()
        {
            retryButton.onClick.AddListener(() => RetryPressed?.Invoke());
            nextButton.onClick.AddListener(() => NextPressed?.Invoke());
            menuButton.onClick.AddListener(() => MenuPressed?.Invoke());
        }

        public void Show(string levelName, string line, int mask, bool assisted, bool hasNext, UiTuning ui)
        {
            nameLabel.text = levelName;
            lineLabel.text = line;
            assistedLabel.gameObject.SetActive(assisted);
            for (int i = 0; i < blossoms.Length; i++) blossoms[i].sprite = art.Blossom((mask & (1 << i)) != 0);
            nextButton.gameObject.SetActive(hasNext);
            seal.SetActive(true);
            _sealAge = 0f;
            _slamSeconds = ui.sealSlamSeconds;
            _slamScale = ui.sealSlamScale;
            Animate(0f);
        }

        public void Animate(float deltaSeconds)
        {
            _sealAge += deltaSeconds;
            float t = _slamSeconds > 0f ? Mathf.Clamp01(_sealAge / _slamSeconds) : 1f;
            seal.transform.localScale = Vector3.one * Mathf.Lerp(_slamScale, 1f, t * t);
        }
    }
}
