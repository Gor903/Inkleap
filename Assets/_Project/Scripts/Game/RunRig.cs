using Inkleap.Core;
using UnityEngine;

namespace Inkleap.Game
{
    // The run assembled at runtime: input, music, controller and every view, ticked in one fixed order each frame.
    public sealed class RunRig : MonoBehaviour
    {
        const string UnlitSpriteShader = "Universal Render Pipeline/2D/Sprite-Unlit-Default";

        IAudioClock _clock;

        public RunController Controller { get; private set; }
        public TapInput Input { get; private set; }
        public MusicPlayer Music { get; private set; }
        public WorldView World { get; private set; }
        public PipView Pip { get; private set; }
        public TrailView Trail { get; private set; }
        public FxPool Fx { get; private set; }
        public CameraRig CameraRig { get; private set; }
        public ParallaxBackdrop Backdrop { get; private set; }
        public EndGate Gate { get; private set; }
        public DeathFade Fade { get; private set; }
        public bool AutoTick { get; set; } = true;

        public IAudioClock Clock
        {
            get => _clock;
            set
            {
                _clock = value;
                if (Controller != null) Controller.Clock = value;
                if (Music != null) Music.Clock = value;
            }
        }

        public static RunRig Build(GameConfig config, SpriteLibrary sprites, Camera camera)
        {
            var rig = new GameObject("RunRig").AddComponent<RunRig>();
            rig.Assemble(config, sprites, camera);
            return rig;
        }

        void Assemble(GameConfig config, SpriteLibrary sprites, Camera camera)
        {
            Material material = sprites != null ? sprites.Material : null;
            if (material == null)
            {
                var shader = Shader.Find(UnlitSpriteShader);
                if (shader != null) material = new Material(shader) { name = "InkleapSpriteUnlit" };
            }

            Input = gameObject.AddComponent<TapInput>();
            Music = gameObject.AddComponent<MusicPlayer>();
            _clock = new UnityAudioClock();
            Music.Clock = _clock;
            Controller = new RunController(config, Input, _clock, Music);

            Backdrop = Child<ParallaxBackdrop>("Backdrop");
            World = Child<WorldView>("World");
            Gate = Child<EndGate>("Gate");
            Trail = Child<TrailView>("Trail");
            Pip = Child<PipView>("Pip");
            Fx = Child<FxPool>("Fx");
            Fade = Child<DeathFade>("Fade");

            Backdrop.Setup(new ViewContext(sprites, material, config, Backdrop.transform));
            World.Setup(sprites, material, config);
            Gate.Setup(new ViewContext(sprites, material, config, Gate.transform));
            Trail.Setup(new ViewContext(sprites, material, config, Trail.transform));
            Pip.Setup(new ViewContext(sprites, material, config, Pip.transform));
            Fx.Setup(new ViewContext(sprites, material, config, Fx.transform));
            Fade.Setup(new ViewContext(sprites, material, config, Fade.transform));

            CameraRig = camera.GetComponent<CameraRig>();
            if (CameraRig == null) CameraRig = camera.gameObject.AddComponent<CameraRig>();
            CameraRig.Setup(config.view);

            Controller.TryStarted += OnTryStarted;
            Controller.Leapt += OnLeapt;
            Controller.Bounced += OnBounced;
            Controller.Landed += OnLanded;
            Controller.Died += OnDied;
        }

        T Child<T>(string name) where T : Component
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            return go.AddComponent<T>();
        }

        public void Begin(LevelData level, AudioClip clip, int priorTries)
        {
            World.Load(level);
            Gate.Load(level);
            Fx.ClearAll();
            Controller.Begin(level, clip, priorTries);
            Tick(Clock.DspNow, Clock.RealtimeNow, 0f);
        }

        void Update()
        {
            if (AutoTick && Controller.State != RunState.Idle)
                Tick(Clock.DspNow, Clock.RealtimeNow, Time.unscaledDeltaTime);
        }

        public void Tick(double dspNow, double realtimeNow, float deltaSeconds)
        {
            var run = Controller;
            run.Tick(dspNow, realtimeNow);
            if (run.State == RunState.Idle) return;

            Fx.Sync(deltaSeconds);
            Pip.Sync(run, deltaSeconds);
            Trail.Sync(run);
            CameraRig.Sync(run.RenderX, run.RenderY, Fx.ShakeOffset);
            double cameraX = CameraRig.CameraX;
            Backdrop.Sync(cameraX, CameraRig.Lift, CameraRig.Aspect);
            World.Sync(cameraX, run.RenderX, run.Sim.Mask);
            Gate.Sync(cameraX);
            Fade.Sync(run, cameraX, CameraRig.Lift, CameraRig.Aspect);
        }

        Vector2 Feet => new Vector2((float)Controller.Sim.X, (float)Controller.Sim.Y);

        void OnTryStarted()
        {
            Trail.Clear();
            Pip.ResetPose();
            Fade.Clear();
        }

        void OnLeapt()
        {
            Pip.Stretch();
            Fx.Flick(Feet);
        }

        void OnBounced() => Pip.Stretch();

        void OnLanded()
        {
            Pip.Squash();
            Fx.Ripple(Feet);
        }

        void OnDied()
        {
            var at = Feet + new Vector2(0f, ViewLayout.PipSize / 2f);
            Fx.Burst(at);
            Fx.Blot(at);
            Fx.Shake();
        }
    }
}
