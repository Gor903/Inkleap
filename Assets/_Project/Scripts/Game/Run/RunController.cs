using System;
using Inkleap.Core;
using UnityEngine;

namespace Inkleap.Game
{
    public enum RunState { Idle, Countdown, Running, Dead, Paused, Cleared }

    // One level's run: taps through the song clock into the beat-locked simulation, death, restart and the continue.
    public sealed class RunController
    {
        public event Action TryStarted;
        public event Action Leapt;
        public event Action Bounced;
        public event Action Landed;
        public event Action Died;
        public event Action Cleared;

        readonly GameConfig _config;
        readonly TapInput _input;
        readonly MusicPlayer _music;

        SongClock _song;
        AudioClip _clip;
        SimSnapshot[] _bars;
        int _stepsPerBar;
        int _priorTries;
        double _segmentBeat;
        double _songBeat;
        double _frac;
        double _prevY;
        double _renderX;
        double _deathAt;
        double _pausedAt;
        double _lastRealtime;
        RunState _pausedFrom;

        public RunController(GameConfig config, TapInput input, IAudioClock clock, MusicPlayer music = null)
        {
            _config = config ? config : throw new ArgumentNullException(nameof(config));
            _input = input ? input : throw new ArgumentNullException(nameof(input));
            Clock = clock ?? throw new ArgumentNullException(nameof(clock));
            _music = music;
        }

        public IAudioClock Clock { get; set; }
        public int CalibrationMs { get; set; }
        public RunState State { get; private set; } = RunState.Idle;
        public LevelData Level { get; private set; }
        public World World { get; private set; }
        public Simulation Sim { get; private set; }
        public RunSession Session { get; private set; }
        public int Try => _priorTries + (Session?.Try ?? 0);
        public double SongBeat => _songBeat;
        // Pip moves one unit per beat, so the song beat is where it is drawn; only the height needs the step in between.
        public double RenderX => _renderX;
        public double RenderY => _prevY + (Sim.Y - _prevY) * _frac;
        public double DeathBeat { get; private set; }
        public bool HasDeath { get; private set; }
        public double LastDeathX { get; private set; }
        public double LastDeathY { get; private set; }
        public double SecondsDead => State == RunState.Dead ? _lastRealtime - _deathAt : 0;

        public bool ContinueOffered =>
            State == RunState.Dead && SecondsDead >= _config.timing.offerDelaySeconds && Session.CanContinue(DeathBeat);

        public void Begin(LevelData level, AudioClip clip, int priorTries)
        {
            Level = level ?? throw new ArgumentNullException(nameof(level));
            _clip = clip;
            _priorTries = Math.Max(0, priorTries);
            World = new World(level, _config.physics);
            Sim = new Simulation(World);
            Session = new RunSession(_config.run);
            double step = _config.physics.Step;
            _stepsPerBar = (int)Math.Round(_config.run.BeatsPerBar / step);
            _bars = new SimSnapshot[World.EndStep / _stepsPerBar + 2];
            HasDeath = false;
            _lastRealtime = Clock.RealtimeNow;
            StartTry();
        }

        public void Tick(double dspNow, double realtimeNow)
        {
            _lastRealtime = realtimeNow;
            switch (State)
            {
                case RunState.Countdown:
                case RunState.Running:
                    Advance(dspNow, realtimeNow);
                    break;
                case RunState.Dead:
                    DropTaps();
                    if (realtimeNow - _deathAt >= _config.timing.restartSeconds) NextTry();
                    break;
                default:
                    DropTaps();
                    break;
            }
        }

        // Pausing a death holds its restart, so a continue ad can play without the run moving on underneath it.
        public void Pause()
        {
            if (State != RunState.Countdown && State != RunState.Running && State != RunState.Dead) return;
            _pausedFrom = State;
            _pausedAt = Clock.RealtimeNow;
            State = RunState.Paused;
            if (_pausedFrom != RunState.Dead && _music != null) _music.Pause();
        }

        public void Resume()
        {
            if (State != RunState.Paused) return;
            _input.Clear();
            if (_pausedFrom == RunState.Dead)
            {
                _deathAt += Clock.RealtimeNow - _pausedAt;
                State = RunState.Dead;
                return;
            }
            StartSegment(Sim.Time);
        }

        public bool AcceptContinue()
        {
            bool dead = State == RunState.Dead || (State == RunState.Paused && _pausedFrom == RunState.Dead);
            if (!dead || !Session.CanContinue(DeathBeat)) return false;
            double resume = Session.UseContinue(DeathBeat);
            int bar = (int)Math.Round(resume / _config.physics.Step) / _stepsPerBar;
            Sim.Restore(_bars[bar]);
            _renderX = Sim.X;
            _prevY = Sim.Y;
            _input.Clear();
            StartSegment(Sim.Time);
            return true;
        }

        // Leaving the level: the song stops and nothing moves until the next Begin.
        public void Stop()
        {
            if (_music != null) _music.Stop();
            _input.Clear();
            State = RunState.Idle;
        }

        public void Restart()
        {
            if (State == RunState.Idle) return;
            NextTry();
        }

        // The realtime at which a press lands on this beat, for bots and tests driving the run through TapInput.
        public double RealtimeAtBeat(double beat)
        {
            double r = _lastRealtime;
            return r + Level.Tempo.Seconds(beat) + CalibrationMs / 1000.0 - _song.ToSongSeconds(r);
        }

        void NextTry()
        {
            Session.NextTry();
            StartTry();
        }

        void StartTry()
        {
            Sim.Reset();
            _renderX = _prevY = 0;
            _frac = 0;
            _input.Clear();
            StartSegment(0);
            TryStarted?.Invoke();
        }

        // The song restarts at this beat after the lead, and the simulation waits in Countdown until it gets there.
        void StartSegment(double beat)
        {
            _segmentBeat = beat;
            double seconds = Level.Tempo.Seconds(beat);
            double lead = _config.timing.leadSeconds;
            // The music's own scheduled start is the anchor; a second clock read would sit a little after it.
            bool playing = _music != null && _clip != null;
            double dsp = playing ? _music.PlayScheduled(_clip, lead, seconds) - lead : Clock.DspNow;
            double rt = Clock.RealtimeNow;
            if (_song == null) _song = SongClock.Begin(_config.songClock, rt, dsp, lead - seconds);
            else _song.Restart(rt, dsp, lead - seconds);
            _lastRealtime = rt;
            _songBeat = Level.Tempo.Beat(_song.GameSeconds(CalibrationMs));
            State = RunState.Countdown;
        }

        void Advance(double dspNow, double realtimeNow)
        {
            _song.Tick(realtimeNow, dspNow);
            var tempo = Level.Tempo;
            while (_input.TryDequeue(out TapEvent tap))
                Sim.Tap(tempo.Beat(_song.GameSeconds(tap.Timestamp, CalibrationMs)));

            _songBeat = tempo.Beat(_song.GameSeconds(CalibrationMs));
            if (State == RunState.Countdown && _songBeat >= _segmentBeat) State = RunState.Running;
            if (State != RunState.Running) return;

            var c = _config.physics;
            double step = c.Step;
            // One step at a time, so every leap and landing in a long frame still raises its event.
            while (!Sim.IsOver && (Sim.StepIndex + 1) * step <= _songBeat + c.TimeEpsilon)
            {
                int bar = Sim.StepIndex / _stepsPerBar;
                if (Sim.StepIndex % _stepsPerBar == 0 && bar < _bars.Length) _bars[bar] = Sim.Snapshot();
                _prevY = Sim.Y;
                Sim.Step();
                if (Sim.JustLeapt) Leapt?.Invoke();
                if (Sim.JustBounced) Bounced?.Invoke();
                if (Sim.JustLanded) Landed?.Invoke();
            }
            _frac = Math.Max(0, Math.Min(1, (_songBeat - Sim.Time) / step));
            _renderX = Sim.IsOver ? Sim.X : Math.Min(_songBeat, World.EndStep * step);

            if (Sim.IsDead) Die(realtimeNow);
            else if (Sim.IsFinished)
            {
                _frac = 1;
                State = RunState.Cleared;
                Cleared?.Invoke();
            }
        }

        void Die(double realtimeNow)
        {
            _frac = 1;
            State = RunState.Dead;
            _deathAt = realtimeNow;
            DeathBeat = Sim.X;
            LastDeathX = Sim.X;
            LastDeathY = Sim.Y;
            HasDeath = true;
            if (_music != null) _music.Stop();
            Died?.Invoke();
        }

        void DropTaps()
        {
            while (_input.TryDequeue(out _)) { }
        }
    }
}
