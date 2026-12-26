using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Inkleap.Tests.PlayMode
{
    public class SceneSmokeTests
    {
        // Keeps the CI PlayMode run non-empty (the summary fails on zero tests) until the game scene has real ones.
        [UnityTest]
        public IEnumerator PlayerLoop_RunsAFrame()
        {
            int frame = Time.frameCount;
            yield return null;
            Assert.Greater(Time.frameCount, frame);
        }
    }
}
