using UnityEngine;

namespace Inkleap.Game
{
    // Keeps its rect inside the device safe area so nothing interactive sits under a cutout or the gesture bar.
    [RequireComponent(typeof(RectTransform))]
    public sealed class SafeAreaFitter : MonoBehaviour
    {
        Rect _applied;

        void Awake() => Apply();

        void Update()
        {
            if (_applied != Screen.safeArea) Apply();
        }

        void Apply()
        {
            Rect area = Screen.safeArea;
            _applied = area;
            if (Screen.width <= 0 || Screen.height <= 0) return;
            var rt = (RectTransform)transform;
            rt.anchorMin = new Vector2(area.xMin / Screen.width, area.yMin / Screen.height);
            rt.anchorMax = new Vector2(area.xMax / Screen.width, area.yMax / Screen.height);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }
}
