using System;
using Inkleap.Core;
using UnityEngine;

namespace Inkleap.Game
{
    // One screen at a time; Pause and Results sit over the HUD, and the run world shows only behind those three.
    public sealed class ScreenRouter : MonoBehaviour
    {
        [SerializeField] GameObject menu;
        [SerializeField] GameObject levelSelect;
        [SerializeField] GameObject hud;
        [SerializeField] GameObject pause;
        [SerializeField] GameObject results;
        [SerializeField] GameObject trails;
        [SerializeField] GameObject settings;

        GameObject _world;

        public event Action<ScreenId> Changed;

        public ScreenId Current { get; private set; } = ScreenId.Menu;

        public static bool ShowsWorld(ScreenId id) => id == ScreenId.Game || id == ScreenId.Pause || id == ScreenId.Results;

        public void SetWorld(GameObject world) => _world = world;

        public void Show(ScreenId id)
        {
            Current = id;
            menu.SetActive(id == ScreenId.Menu);
            levelSelect.SetActive(id == ScreenId.LevelSelect);
            hud.SetActive(ShowsWorld(id));
            pause.SetActive(id == ScreenId.Pause);
            results.SetActive(id == ScreenId.Results);
            trails.SetActive(id == ScreenId.Trails);
            settings.SetActive(id == ScreenId.Settings);
            if (_world != null) _world.SetActive(ShowsWorld(id));
            Changed?.Invoke(id);
        }
    }
}
