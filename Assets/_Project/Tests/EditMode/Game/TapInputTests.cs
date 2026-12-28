using Inkleap.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Inkleap.Tests.Game
{
    public class TapInputTests : InputTestFixture
    {
        static readonly Vector2 Centre = new Vector2(500f, 500f);
        static readonly Vector2 Far = new Vector2(100f, 100f);
        const float PauseSize = 200f;

        GameObject host;
        GameObject pause;
        TapInput input;
        Mouse mouse;
        Keyboard keyboard;

        public override void Setup()
        {
            base.Setup();
            mouse = InputSystem.AddDevice<Mouse>();
            keyboard = InputSystem.AddDevice<Keyboard>();
            host = new GameObject("TapInput");
            input = host.AddComponent<TapInput>();
            pause = new GameObject("Pause", typeof(RectTransform));
            var rect = (RectTransform)pause.transform;
            rect.sizeDelta = new Vector2(PauseSize, PauseSize);
            rect.position = Centre;
        }

        public override void TearDown()
        {
            Object.DestroyImmediate(pause);
            Object.DestroyImmediate(host);
            base.TearDown();
        }

        void Click(Vector2 at)
        {
            Set(mouse.position, at);
            Press(mouse.leftButton);
            Release(mouse.leftButton);
        }

        [Test]
        public void MousePress_QueuesATapWithItsPosition()
        {
            Click(Far);

            Assert.IsTrue(input.TryDequeue(out TapEvent tap));
            Assert.AreEqual(Far.x, tap.ScreenPosition.x, 1e-3f);
            Assert.AreEqual(Far.y, tap.ScreenPosition.y, 1e-3f);
            Assert.IsFalse(input.TryDequeue(out _));
        }

        [Test]
        public void SpaceKey_QueuesATap()
        {
            Press(keyboard.spaceKey);
            Release(keyboard.spaceKey);

            Assert.IsTrue(input.TryDequeue(out _));
        }

        [Test]
        public void PressInsideARegisteredRect_IsIgnored()
        {
            input.RegisterBlocker((RectTransform)pause.transform);
            Click(Centre);

            Assert.IsFalse(input.TryDequeue(out _));
        }

        [Test]
        public void PressOutsideTheRegisteredRect_StillCounts()
        {
            input.RegisterBlocker((RectTransform)pause.transform);
            Click(Far);

            Assert.IsTrue(input.TryDequeue(out _));
        }

        [Test]
        public void UnregisteredRect_NoLongerBlocks()
        {
            var rect = (RectTransform)pause.transform;
            input.RegisterBlocker(rect);
            input.UnregisterBlocker(rect);
            Click(Centre);

            Assert.IsTrue(input.TryDequeue(out _));
        }

        [Test]
        public void SecondFinger_WhileTheFirstIsHeld_QueuesItsOwnTap()
        {
            InputSystem.AddDevice<Touchscreen>();
            BeginTouch(1, Far);
            Assert.IsTrue(input.TryDequeue(out _), "the first finger's tap");

            BeginTouch(2, Centre);

            Assert.IsTrue(input.TryDequeue(out TapEvent tap), "a second finger down while the first is held is a tap too");
            Assert.AreEqual(Centre.x, tap.ScreenPosition.x, 1e-3f);
            Assert.AreEqual(Centre.y, tap.ScreenPosition.y, 1e-3f);
            Assert.IsFalse(input.TryDequeue(out _), "one press, one tap");
        }

        [Test]
        public void TouchLift_QueuesNothing()
        {
            InputSystem.AddDevice<Touchscreen>();
            BeginTouch(1, Far);
            input.Clear();

            EndTouch(1, Far);

            Assert.IsFalse(input.TryDequeue(out _));
        }

        [Test]
        public void SecondFinger_OnABlocker_IsIgnored_WhileTheFirstStillCounts()
        {
            InputSystem.AddDevice<Touchscreen>();
            input.RegisterBlocker((RectTransform)pause.transform);
            BeginTouch(1, Far);
            BeginTouch(2, Centre);

            Assert.IsTrue(input.TryDequeue(out TapEvent tap));
            Assert.AreEqual(Far.x, tap.ScreenPosition.x, 1e-3f);
            Assert.IsFalse(input.TryDequeue(out _), "the finger on the pause button is not a leap");
        }

        [Test]
        public void MouseRelease_QueuesNothing()
        {
            Set(mouse.position, Far);
            Press(mouse.leftButton);
            input.Clear();
            Release(mouse.leftButton);

            Assert.IsFalse(input.TryDequeue(out _));
        }

        [Test]
        public void Taps_ComeOutInOrder_WithTheirTimestamps()
        {
            input.Inject(1.5, Far);
            input.Inject(2.5, Centre);

            Assert.IsTrue(input.TryDequeue(out TapEvent a));
            Assert.IsTrue(input.TryDequeue(out TapEvent b));
            Assert.AreEqual(1.5, a.Timestamp, 1e-9);
            Assert.AreEqual(2.5, b.Timestamp, 1e-9);
        }

        [Test]
        public void Inject_InsideARegisteredRect_IsIgnoredToo()
        {
            input.RegisterBlocker((RectTransform)pause.transform);
            input.Inject(1.0, Centre);

            Assert.IsFalse(input.TryDequeue(out _));
        }

        [Test]
        public void FullQueue_DropsTheNewTap_AndKeepsTheOldOnes()
        {
            for (int i = 0; i < input.Capacity + 3; i++) input.Inject(i, Far);

            for (int i = 0; i < input.Capacity; i++)
            {
                Assert.IsTrue(input.TryDequeue(out TapEvent tap));
                Assert.AreEqual(i, tap.Timestamp, 1e-9);
            }
            Assert.IsFalse(input.TryDequeue(out _));
        }

        [Test]
        public void Clear_DropsPendingTaps()
        {
            input.Inject(1.0, Far);
            input.Clear();

            Assert.IsFalse(input.TryDequeue(out _));
        }
    }
}
