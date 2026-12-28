using Inkleap.Core;
using UnityEngine;

namespace Inkleap.Game
{
    public sealed class RunRig : MonoBehaviour
    {
        public RunController Controller { get; private set; }
        public TapInput Input { get; private set; }
        public IAudioClock Clock { get; set; }
        public bool AutoTick { get; set; } = true;

        public static RunRig Build(GameConfig config, SpriteLibrary sprites, Camera camera)
        {
            var rig = new GameObject("RunRig").AddComponent<RunRig>();
            rig.Input = rig.gameObject.AddComponent<TapInput>();
            rig.Controller = new RunController(config, rig.Input, new UnityAudioClock());
            return rig;
        }

        public void Begin(LevelData level, AudioClip clip, int priorTries)
        {
        }

        public void Tick(double dspNow, double realtimeNow, float deltaSeconds)
        {
        }
    }
}
