using UnityEngine;

namespace Inkleap.Game
{
    // An orthographic camera that keeps Pip pipBeats from the left edge, viewBeats wide, lifting when Pip flies high.
    [RequireComponent(typeof(Camera))]
    public sealed class CameraRig : MonoBehaviour
    {
        const float Depth = -10f;

        Camera _camera;
        ViewTuning _view;

        public Camera Camera => _camera;
        public double CameraX { get; private set; }
        public double Lift { get; private set; }
        public float Aspect => _camera.aspect > 0f ? _camera.aspect : 1f;

        public void Setup(ViewTuning view)
        {
            _view = view;
            _camera = GetComponent<Camera>();
            _camera.orthographic = true;
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = Palette.Paper;
        }

        public void Sync(double renderX, double renderY, Vector2 shake)
        {
            float aspect = Aspect;
            CameraX = ViewMath.CameraX(renderX, _view);
            Lift = ViewMath.Lift(renderY, _view);
            _camera.orthographicSize = ViewMath.OrthoSize(_view, aspect);
            float x = (float)CameraX + _view.viewBeats / 2f + shake.x;
            float y = ViewMath.CentreY(_view, aspect, Lift) + shake.y;
            transform.position = new Vector3(x, y, Depth);
        }
    }
}
