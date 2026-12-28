using Inkleap.Core;
using Inkleap.Game;
using Inkleap.Tests.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace Inkleap.Tests.Game
{
    public class WorldViewTests
    {
        const double SweepStep = 0.25;
        static readonly ElementKind[] Kinds = (ElementKind[])System.Enum.GetValues(typeof(ElementKind));

        GameObject host;
        WorldView view;
        GameConfig config;
        SpriteLibrary sprites;

        [SetUp]
        public void SetUp()
        {
            config = ScriptableObject.CreateInstance<GameConfig>();
            sprites = ScriptableObject.CreateInstance<SpriteLibrary>();
            host = new GameObject("World");
            view = host.AddComponent<WorldView>();
            view.Setup(sprites, null, config);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(host);
            Object.DestroyImmediate(sprites);
            Object.DestroyImmediate(config);
        }

        int Expected(LevelData level, ElementKind kind, double cameraX)
        {
            var window = ViewMath.Window(cameraX, config.view);
            int n = 0;
            foreach (var e in level.Elements)
                if (e.Kind == kind && ViewMath.Visible(ViewMath.Extent(e), window)) n++;
            return n;
        }

        [Test]
        public void Sync_SpawnsExactlyTheElementsInsideTheWindow()
        {
            var level = TestLevels.Load(1);
            view.Load(level);
            double cameraX = ViewMath.CameraX(10, config.view);
            view.Sync(cameraX, 10, 0);
            Assert.AreEqual(1, view.ActiveCount(ElementKind.Thorn));
            Assert.AreEqual(1, view.ActiveCount(ElementKind.Blossom));
            Assert.AreEqual(1, view.ActiveGround);
        }

        [Test]
        public void SweepingEveryLevel_MatchesTheWindowAndNeverGrowsAPool([NUnit.Framework.Range(1, TestLevels.Count)] int num)
        {
            var level = TestLevels.Load(num);
            view.Load(level);
            var pools = new int[Kinds.Length];
            for (int k = 0; k < Kinds.Length; k++) pools[k] = view.PoolSize(Kinds[k]);
            for (double beat = -4; beat < level.Beats + 4; beat += SweepStep)
            {
                double cameraX = ViewMath.CameraX(beat, config.view);
                view.Sync(cameraX, beat, 0);
                for (int k = 0; k < Kinds.Length; k++)
                    Assert.AreEqual(Expected(level, Kinds[k], cameraX), view.ActiveCount(Kinds[k]), $"{Kinds[k]} at beat {beat}");
                Assert.GreaterOrEqual(view.ActiveGround, 1, $"ground at beat {beat}");
            }
            for (int k = 0; k < Kinds.Length; k++)
                Assert.AreEqual(pools[k], view.PoolSize(Kinds[k]), $"{Kinds[k]} pool grew");
        }

        [Test]
        public void Fog_HidesTheElementsButNotPipItsTrailOrTheSplat_AsTheConceptDrawsPipLast()
        {
            Assert.Greater(ViewLayout.OrderFog, ViewLayout.OrderElement + 2, "blossoms and stamps show through");
            Assert.Less(ViewLayout.OrderFog + 1, ViewLayout.OrderBlot, "ripples over the splat");
            Assert.Less(ViewLayout.OrderFog, ViewLayout.OrderTrail);
            Assert.Less(ViewLayout.OrderFog, ViewLayout.OrderPip);
        }

        [Test]
        public void SweepAfterWarmUp_AllocatesNothing()
        {
            var level = TestLevels.Load(10);
            view.Load(level);
            void Sweep()
            {
                for (double beat = -4; beat < level.Beats + 4; beat += SweepStep)
                    view.Sync(ViewMath.CameraX(beat, config.view), beat, 0);
            }
            Sweep();
            Assert.Greater(view.PoolSize(ElementKind.Thorn), 0);
            Assert.That(Sweep, Is.Not.AllocatingGCMemory());
        }
    }
}
