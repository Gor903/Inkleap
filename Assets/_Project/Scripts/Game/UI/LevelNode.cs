using UnityEngine;
using UnityEngine.UI;

namespace Inkleap.Game
{
    // One enso on the level path: number, name, a status line, three blossoms and the CLEAR seal once cleared.
    public sealed class LevelNode : MonoBehaviour
    {
        [SerializeField] Button button;
        [SerializeField] Image ring;
        [SerializeField] Text number;
        [SerializeField] Text nameLabel;
        [SerializeField] Text status;
        [SerializeField] Image[] blossoms;
        [SerializeField] GameObject seal;

        public Button Button => button;
        public Text Number => number;
        public Text NameLabel => nameLabel;
        public Text Status => status;
        public Image[] Blossoms => blossoms;
        public GameObject Seal => seal;

        public void Show(LevelNodeView v)
        {
            button.interactable = v.Unlocked;
            ring.sprite = v.Unlocked ? v.Art.NodeOpen : v.Art.NodeLocked;
            Color ink = v.Unlocked ? Palette.Ink : Palette.Ink3;
            number.color = ink;
            nameLabel.color = ink;
            status.color = ink;
            nameLabel.text = v.Name;
            status.text = v.Status;
            for (int i = 0; i < blossoms.Length; i++)
                blossoms[i].sprite = i < v.Blossoms ? v.Art.BlossomOn : v.Art.BlossomOff;
            seal.SetActive(v.Cleared);
        }
    }

    public readonly struct LevelNodeView
    {
        public readonly string Name;
        public readonly string Status;
        public readonly bool Unlocked;
        public readonly bool Cleared;
        public readonly int Blossoms;
        public readonly UiArt Art;

        public LevelNodeView(string name, string status, bool unlocked, bool cleared, int blossoms, UiArt art)
        {
            Name = name;
            Status = status;
            Unlocked = unlocked;
            Cleared = cleared;
            Blossoms = blossoms;
            Art = art;
        }
    }
}
