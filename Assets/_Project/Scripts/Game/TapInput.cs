using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace Inkleap.Game
{
    public readonly struct TapEvent
    {
        public readonly double Timestamp;
        public readonly Vector2 ScreenPosition;

        public TapEvent(double timestamp, Vector2 screenPosition)
        {
            Timestamp = timestamp;
            ScreenPosition = screenPosition;
        }
    }

    // One tap source for every finger, the mouse, a pen and space; each tap keeps the input system's own timestamp so latency calibration sees the real press time.
    [ExecuteAlways]
    public sealed class TapInput : MonoBehaviour
    {
        const string FingerPress = "<Touchscreen>/touch*/press";
        const string MousePress = "<Mouse>/leftButton";
        const string PenPress = "<Pen>/tip";
        const string SpaceKey = "<Keyboard>/space";

        [SerializeField] int capacity = 16;

        readonly List<RectTransform> _blockers = new List<RectTransform>();
        TapEvent[] _queue;
        int _head;
        int _count;
        InputAction _action;

        public int Capacity => capacity;

        void OnEnable()
        {
            if (_queue == null || _queue.Length != capacity) _queue = new TapEvent[capacity];
            _head = 0;
            _count = 0;
            // Pass-through reports every control on its own, so a finger going down while another is held still fires.
            _action = new InputAction("Tap", InputActionType.PassThrough);
            _action.AddBinding(FingerPress);
            _action.AddBinding(MousePress);
            _action.AddBinding(PenPress);
            _action.AddBinding(SpaceKey);
            _action.performed += OnPerformed;
            _action.Enable();
        }

        void OnDisable()
        {
            _action.performed -= OnPerformed;
            _action.Disable();
            _action.Dispose();
            _action = null;
        }

        public void RegisterBlocker(RectTransform rect)
        {
            if (!_blockers.Contains(rect)) _blockers.Add(rect);
        }

        public void UnregisterBlocker(RectTransform rect) => _blockers.Remove(rect);

        // Test and tool hook; takes the same path as a real press, blockers included.
        public void Inject(double timestamp, Vector2 screenPosition) => Enqueue(timestamp, screenPosition);

        public bool TryDequeue(out TapEvent tap)
        {
            if (_count == 0)
            {
                tap = default;
                return false;
            }
            tap = _queue[_head];
            _head = (_head + 1) % _queue.Length;
            _count--;
            return true;
        }

        public void Clear()
        {
            _head = 0;
            _count = 0;
        }

        void OnPerformed(InputAction.CallbackContext ctx)
        {
            // Pass-through also reports the release; only the press is a tap.
            if (!ctx.ReadValueAsButton()) return;
            if (ctx.control.parent is TouchControl finger) Enqueue(ctx.time, finger.position.ReadValue());
            else if (ctx.control.device is Pointer pointer) Enqueue(ctx.time, pointer.position.ReadValue());
            // A key has no position, so it can never land on a button.
            else EnqueueUnblocked(ctx.time);
        }

        void Enqueue(double timestamp, Vector2 screenPosition)
        {
            if (IsBlocked(screenPosition)) return;
            EnqueueUnblocked(timestamp, screenPosition);
        }

        void EnqueueUnblocked(double timestamp, Vector2 screenPosition = default)
        {
            // Dropping the newest keeps the earliest taps, which are the ones the run is still judging.
            if (_count == _queue.Length) return;
            _queue[(_head + _count) % _queue.Length] = new TapEvent(timestamp, screenPosition);
            _count++;
        }

        bool IsBlocked(Vector2 screenPosition)
        {
            for (int i = 0; i < _blockers.Count; i++)
            {
                var rect = _blockers[i];
                // A null camera is right for the overlay canvas the UI uses.
                if (rect != null && rect.gameObject.activeInHierarchy &&
                    RectTransformUtility.RectangleContainsScreenPoint(rect, screenPosition, null))
                    return true;
            }
            return false;
        }
    }
}
