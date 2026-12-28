using UnityEngine;
using UnityEngine.UI;

namespace Inkleap.Game
{
    public sealed class TrailCard : MonoBehaviour
    {
        [SerializeField] Button button;
        [SerializeField] Image swatch;
        [SerializeField] Text nameLabel;
        [SerializeField] Text status;
        [SerializeField] GameObject selectedMark;
        [SerializeField] GameObject lockIcon;

        public Button Button => button;
        public Image Swatch => swatch;
        public Text NameLabel => nameLabel;
        public Text Status => status;
        public GameObject SelectedMark => selectedMark;
        public GameObject LockIcon => lockIcon;

        public void Show(string trailName, string statusText, Color tint, bool unlocked, bool selected)
        {
            nameLabel.text = trailName;
            status.text = statusText;
            swatch.color = tint;
            button.interactable = unlocked;
            nameLabel.color = unlocked ? Palette.Ink : Palette.Ink3;
            lockIcon.SetActive(!unlocked);
            selectedMark.SetActive(selected);
        }
    }
}
