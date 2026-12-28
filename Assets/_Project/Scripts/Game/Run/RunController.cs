using System;
using Inkleap.Core;
using UnityEngine;

namespace Inkleap.Game
{
    public enum RunState { Idle, Countdown, Running, Dead, Paused, Cleared }

    public sealed class RunController
    {
        public event Action TryStarted;
        public event Action Leapt;
        public event Action Bounced;
        public event Action Landed;
        public event Action Died;
        public event Action Cleared;

        public RunController(GameConfig config, TapInput input, IAudioClock clock, MusicPlayer music = null)
        {
        }

        public IAudioClock Clock { get; set; }
        public int CalibrationMs { get; set; }
        public RunState State { get; private set; }
        public LevelData Level { get; private set; }
        public Simulation Sim { get; private set; }
        public RunSession Session { get; private set; }
        public int Try => 0;
        public double SongBeat => 0;
        public double RenderX => 0;
        public double RenderY => 0;
        public double DeathBeat { get; private set; }
        public bool HasDeath { get; private set; }
        public double LastDeathX { get; private set; }
        public double LastDeathY { get; private set; }
        public bool ContinueOffered => false;

        public void Begin(LevelData level, AudioClip clip, int priorTries)
        {
        }

        public void Tick(double dspNow, double realtimeNow)
        {
        }

        public void Pause()
        {
        }

        public void Resume()
        {
        }

        public bool AcceptContinue() => false;

        public void Restart()
        {
        }

        public double RealtimeAtBeat(double beat) => 0;
    }
}
