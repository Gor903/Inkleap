using System.Collections;
using Inkleap.Core;
using Inkleap.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Inkleap.Tests.PlayMode
{
    // Needs a real audio device: CI containers have none, so the DSP clock never moves there.
    [Category("Device")]
    public class MusicDeviceTests : AppTestFixture
    {
        const float ListenSeconds = 2f;

        [UnityTest]
        public IEnumerator Level1_PlaysItsSong_AndTheRunFollowsTheAudio()
        {
            yield return Boot(fakeClock: false);
            yield return Click(app.Menu.PlayButton);
            double dspStart = AudioSettings.dspTime;
            yield return new WaitForSecondsRealtime(ListenSeconds);

            Assert.IsTrue(app.Rig.Music.IsPlaying, "the song is not playing");
            Assert.Greater(app.Rig.Music.TimeSamples, 0);
            Assert.Greater(AudioSettings.dspTime - dspStart, ListenSeconds / 2, "the DSP clock did not move");
            double expectedBeats = (ListenSeconds - app.Config.timing.leadSeconds) * app.Levels[0].Bpm / 60.0;
            Assert.AreEqual(expectedBeats, Run.SongBeat, expectedBeats * 0.25);
            Assert.AreNotEqual(RunState.Countdown, Run.State);
        }
    }
}
